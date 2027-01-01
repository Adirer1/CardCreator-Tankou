using Tankou.Core.Services;
using Tankou.Services;

namespace Tankou
{
    // Says where cards go and which part of a Tankou card goes into which
    // field of the note type there.
    //
    // It exists because Anki attaches no meaning to field names: a note type
    // is a list of labels someone typed. Tankou guesses from the names people
    // actually use, and this is where the guess is confirmed or corrected.
    public partial class MappingPage : ContentPage
    {
        const string FollowAnki = "Follow AnkiDroid";

        readonly IAnkiService ankiService = new AnkiDroidService();

        readonly List<Picker> choices = new();

        IReadOnlyList<AnkiNoteType> noteTypes = Array.Empty<AnkiNoteType>();
        IReadOnlyList<AnkiDeck> decks = Array.Empty<AnkiDeck>();

        AnkiNoteType? noteType;

        // Set while the pickers are being filled, so wiring them up does not
        // read as the user choosing something.
        bool loading;

        public MappingPage()
        {
            InitializeComponent();
        }

        void OnBackTapped(object? sender, TappedEventArgs e)
        {
            AppShell.CloseSidebarPage();
        }

        // The modal is created with Cancelable off, so the phone's back button
        // does not dismiss it by itself. Handled here so it and the arrow are
        // the same thing, and returning true stops it unwinding any further.
        protected override bool OnBackButtonPressed()
        {
            AppShell.CloseSidebarPage();

            return true;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Rebuilt each time rather than once, because note types and decks
            // can be added or renamed in Anki between visits.
            await LoadAsync();
        }

        async Task LoadAsync()
        {
            loading = true;

            try
            {
                ResetAsEmpty();

                AnkiAvailability availability = ankiService.CheckAvailability();

                if (availability == AnkiAvailability.NotInstalled)
                {
                    ShowStatus(
                        "Tankou could not reach AnkiDroid, so there are no "
                            + "fields to map yet. Install it and come back.");

                    // Counts as introduced even though nothing was saved.
                    // There is no Save button on this path, so without this
                    // the first launch check would send anyone who has not
                    // installed AnkiDroid straight back here on every single
                    // launch, with no way out of it.
                    MappingStore.HasBeenIntroduced = true;
                    return;
                }

                if (availability == AnkiAvailability.PermissionNeeded)
                {
                    ShowStatus(
                        "Tankou needs access to your AnkiDroid collection to "
                            + "read your note types and decks.");

                    permissionButton.IsVisible = true;
                    return;
                }

                noteTypes = await ankiService.ReadNoteTypesAsync();
                decks = await ankiService.ReadDecksAsync();

                FillTargetPickers();

                noteType = await ankiService.ReadNoteTypeAsync();

                if (noteType == null || noteType.Fields.Count == 0)
                {
                    ShowStatus(
                        "That note type has no fields, so there is nothing to "
                            + "map.");

                    // Same dead end as a missing AnkiDroid: nothing to decide
                    // and no Save button to decide it with.
                    MappingStore.HasBeenIntroduced = true;
                    return;
                }

                ShowFields(noteType);
            }
            finally
            {
                loading = false;
            }
        }

        void ResetAsEmpty()
        {
            fieldRows.Clear();
            choices.Clear();

            saveButton.IsVisible = false;
            permissionButton.IsVisible = false;
            statusLabel.IsVisible = false;
            targetBlock.IsVisible = false;
            noteTypeLabel.Text = string.Empty;

            introLabel.IsVisible = !MappingStore.HasBeenIntroduced;
            introLabel.Text =
                "This is how Tankou will fill your Anki note. It has guessed "
                    + "from your field names. Change anything that looks wrong, "
                    + "then save. You can come back to this any time from "
                    + "Mapping in the sidebar.";
        }

        void FillTargetPickers()
        {
            noteTypePicker.Items.Clear();
            noteTypePicker.Items.Add(FollowAnki);

            foreach (AnkiNoteType type in noteTypes)
            {
                noteTypePicker.Items.Add(type.Name);
            }

            noteTypePicker.SelectedIndex = IndexOf(
                noteTypes.Select(type => type.Id).ToList(),
                TargetStore.NoteTypeId);

            deckPicker.Items.Clear();
            deckPicker.Items.Add(FollowAnki);

            foreach (AnkiDeck deck in decks)
            {
                deckPicker.Items.Add(deck.Name);
            }

            deckPicker.SelectedIndex = IndexOf(
                decks.Select(deck => deck.Id).ToList(),
                TargetStore.DeckId);

            targetBlock.IsVisible = true;
        }

        // Follow AnkiDroid takes slot zero, so everything else is shifted by
        // one. A saved id that is no longer in the list falls back to follow
        // rather than to whatever happens to sit in its old place.
        static int IndexOf(IReadOnlyList<long> ids, long chosen)
        {
            if (chosen == TargetStore.FollowAnki)
            {
                return 0;
            }

            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == chosen)
                {
                    return i + 1;
                }
            }

            return 0;
        }

        void ShowFields(AnkiNoteType type)
        {
            fieldRows.Clear();
            choices.Clear();

            noteTypeLabel.Text = $"Fields of {type.Name}";

            // Saved if there is one, guessed from the field names if not. The
            // page cannot tell which, which is deliberate: a first visit
            // arrives already filled in rather than empty.
            CardPart[] mapping = MappingStore.For(type);

            for (int i = 0; i < type.Fields.Count; i++)
            {
                fieldRows.Add(BuildRow(type.Fields[i], mapping[i]));
            }

            saveButton.IsVisible = true;
        }

        View BuildRow(string fieldName, CardPart chosen)
        {
            Label name = new()
            {
                Text = fieldName,
                FontSize = 14,
                TextColor = Color.FromArgb("#C8C8C8"),
            };

            Picker choice = new()
            {
                // Becomes the heading of the dialog that opens on a tap. The
                // label above is gone from view by then, so without this the
                // list of parts appears with nothing saying which field is
                // being set.
                Title = fieldName,

                FontSize = 16,
                TextColor = Colors.White,
                BackgroundColor = Color.FromArgb("#16161C"),
            };

            foreach (CardPart part in CardParts.All)
            {
                choice.Items.Add(CardParts.Describe(part));
            }

            // Index into CardParts.All rather than the enum's own value, so
            // reordering that list cannot silently shift what is selected.
            choice.SelectedIndex =
                Math.Max(0, CardParts.All.ToList().IndexOf(chosen));

            choices.Add(choice);

            return new VerticalStackLayout
            {
                Spacing = 2,
                Children = { name, choice },
            };
        }

        void ShowStatus(string message)
        {
            statusLabel.Text = message;
            statusLabel.IsVisible = true;
        }

        // Changing the note type changes the fields underneath, so they are
        // rebuilt at once. Saved straight away rather than on Save, because
        // the mapping shown below is the mapping *for this note type* and it
        // would otherwise be ambiguous which one Save applied to.
        async void OnNoteTypeChanged(object? sender, EventArgs e)
        {
            if (loading)
            {
                return;
            }

            int index = noteTypePicker.SelectedIndex;

            TargetStore.NoteTypeId = index <= 0
                ? TargetStore.FollowAnki
                : noteTypes[index - 1].Id;

            noteType = await ankiService.ReadNoteTypeAsync();

            if (noteType == null || noteType.Fields.Count == 0)
            {
                fieldRows.Clear();
                choices.Clear();
                saveButton.IsVisible = false;

                ShowStatus("That note type has no fields, so there is nothing "
                    + "to map.");
                return;
            }

            statusLabel.IsVisible = false;
            ShowFields(noteType);
        }

        async void OnPermissionClicked(object? sender, EventArgs e)
        {
            await ankiService.RequestPermissionAsync();

            // Reloaded either way. If it was refused the page simply says the
            // same thing again, which is honest, and the button stays for a
            // second go.
            await LoadAsync();
        }

        async void OnSaveClicked(object? sender, EventArgs e)
        {
            if (noteType == null)
            {
                return;
            }

            int deckIndex = deckPicker.SelectedIndex;

            TargetStore.DeckId = deckIndex <= 0
                ? TargetStore.FollowAnki
                : decks[deckIndex - 1].Id;

            List<CardPart> mapping = new(choices.Count);

            foreach (Picker choice in choices)
            {
                mapping.Add(CardParts.All[Math.Max(0, choice.SelectedIndex)]);
            }

            MappingStore.Save(noteType, mapping);

            // Only now, so a user who backs out of the first visit without
            // saving is asked again next launch rather than silently left on
            // a guess they never looked at.
            MappingStore.HasBeenIntroduced = true;

            introLabel.IsVisible = false;

            string where = deckIndex <= 0
                ? "whichever deck you have open in AnkiDroid"
                : deckPicker.Items[deckIndex];

            await DisplayAlertAsync(
                "Saved",
                $"Cards will fill {noteType.Name} this way and go into {where}.",
                "OK");
        }
    }
}

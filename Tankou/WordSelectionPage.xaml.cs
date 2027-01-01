using Microsoft.Maui.Controls.Shapes;
using Tankou.Core.Models;
using Tankou.Core.Services;
using Tankou.Services;

namespace Tankou
{
    // Shows the captured sentence broken into words, each in its own box, with
    // its reading over the kanji and its dictionary form above it.
    //
    // The translation will go **above the box**, outside it, once there is a
    // dictionary to ask. Each word is added to the flow as its box today, so
    // that means wrapping the box in a stack with a label over it: deliberately
    // not built yet, since an empty row for something that does not exist would
    // only take up screen.
    //
    // The sentence is finished by the time it gets here. Nothing on this page
    // edits it, which is what lets each word be a real view with its own
    // bounds: there are no character offsets to keep true, so none of the
    // caption's hit testing against the Android text layout is needed. A word
    // is simply tapped.
    public partial class WordSelectionPage : ContentPage
    {
        // Enough colours that no two neighbours share one, and muted enough
        // that white text stays readable on all of them. They say nothing about
        // the words, they only separate them, so they cycle by position and are
        // deliberately not tied to the part of speech: a colour that looked
        // meaningful would be read as meaning something.
        static readonly Color[] WordColours =
        {
            Color.FromArgb("#2B3A55"),
            Color.FromArgb("#4A3356"),
            Color.FromArgb("#55402B"),
            Color.FromArgb("#2B5247"),
            Color.FromArgb("#4A2B3A"),
        };

        static readonly Color Picked = Color.FromArgb("#C9A7FF");

        // Both rows are kept at a fixed height whether or not they have
        // anything in them, so that the words themselves line up along one
        // baseline. Without it a word with no kanji, and so no furigana, would
        // ride higher than the words either side of it.
        const double DictionaryFormHeight = 16;
        const double ReadingHeight = 14;

        // One word on screen: what MeCab said about it, and the box it is drawn
        // in, which is also what a tap outlines.
        sealed class WordCell
        {
            public required JapaneseWord Word { get; init; }
            public required Border Box { get; init; }
        }

        readonly List<WordCell> cells = new();
        readonly string sentence;
        readonly string sentenceTranslation;

        // Kept because the card wants the dictionary form's own reading, which
        // is a second parse: MeCab's reading for 走っ reads the written form,
        // not 走る's.
        JapaneseTokenizer? tokenizer;

        readonly IAnkiService ankiService = new AnkiDroidService();

        int picked = -1;

        public WordSelectionPage(string sentence, string sentenceTranslation)
        {
            InitializeComponent();
            this.sentence = sentence ?? string.Empty;
            this.sentenceTranslation = sentenceTranslation ?? string.Empty;
            sentenceLabel.Text = this.sentence;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Built once. Coming back to this page from somewhere later should
            // not re-tokenize and lose whatever has been chosen on it.
            if (cells.Count == 0)
            {
                ShowWords();
            }
        }

        async void ShowWords()
        {
            if (sentence.Length == 0)
            {
                ShowStatus("Nothing was captured.");
                return;
            }

            IReadOnlyList<JapaneseWord> words;

            try
            {
                // The first call on a fresh install unpacks about 50MB, so it
                // reports what it is doing. Every call after it returns a
                // tokenizer that is already built.
                Progress<string> progress = new(ShowStatus);
                tokenizer = await DictionaryStore.GetTokenizerAsync(progress);
                words = tokenizer.Split(sentence);
            }
            catch (Exception error)
            {
                // Shown rather than swallowed: at this stage a failure here is
                // the dictionary not reaching the phone, and that is worth
                // seeing plainly rather than as an empty page.
                ShowStatus($"Could not load the dictionary.\n{error.Message}");
                return;
            }

            if (words.Count == 0)
            {
                ShowStatus("No words were found in this sentence.");
                return;
            }

            statusLabel.IsVisible = false;

            for (int i = 0; i < words.Count; i++)
            {
                wordFlow.Add(BuildWord(words[i], i));
            }
        }

        void ShowStatus(string message)
        {
            statusLabel.Text = message;
            statusLabel.IsVisible = true;
        }

        // One word: a coloured rectangle holding a row for its detail, its
        // reading, and the word itself, stacked.
        View BuildWord(JapaneseWord word, int position)
        {
            // The reading sits over each block of kanji separately rather than
            // over the whole word, so the kana already written underneath are
            // not spelled out again above it. Furigana works that out from the
            // reading MeCab chose for this word in this sentence.
            HorizontalStackLayout blocks = new()
            {
                Spacing = 0,
                HorizontalOptions = LayoutOptions.Center,
            };

            foreach (FuriganaSegment segment in Furigana.Split(word.Surface, word.Reading))
            {
                blocks.Add(new VerticalStackLayout
                {
                    Spacing = 0,
                    Children =
                    {
                        new Label
                        {
                            Text = segment.Reading,
                            FontSize = 10,
                            HeightRequest = ReadingHeight,
                            TextColor = Color.FromArgb("#B9B9C6"),
                            HorizontalTextAlignment = TextAlignment.Center,
                            HorizontalOptions = LayoutOptions.Center,
                        },
                        new Label
                        {
                            Text = segment.Text,
                            FontSize = 22,
                            TextColor = Colors.White,
                            HorizontalTextAlignment = TextAlignment.Center,
                            HorizontalOptions = LayoutOptions.Center,
                        },
                    },
                });
            }

            // The dictionary form, shown for every word rather than only the
            // picked one, so the form a card would be made from can be read off
            // the sentence at a glance. **Only when it differs from what was
            // written**: nouns and particles are their own dictionary form, so
            // on most words this would simply repeat the word underneath it.
            // Only the inflected ones have anything to say here, 走っ against
            // 走る, and those are the ones worth noticing.
            //
            // No reading on it on purpose. The only furigana on this page is
            // over the big word, where it describes what is actually written;
            // a second reading on the small form would be a second thing to
            // read for the same word.
            //
            // The row keeps its height even while empty. A row that came and
            // went would make the words that have one sit lower than the words
            // beside them, and the sentence would stop reading along one line.
            // Blank space is not noise; a repeated word was.
            Label dictionaryForm = new()
            {
                Text = word.DictionaryForm == word.Surface
                    ? string.Empty
                    : word.DictionaryForm,
                FontSize = 11,
                HeightRequest = DictionaryFormHeight,
                TextColor = Color.FromArgb("#9AD7B0"),
                HorizontalTextAlignment = TextAlignment.Center,
                HorizontalOptions = LayoutOptions.Center,
            };

            // The stroke is there from the start and only transparent, the same
            // trick the caption border uses: turning a colour on costs no
            // layout, while turning a thickness on would reflow the sentence
            // under the finger.
            Border box = new()
            {
                BackgroundColor = WordColours[position % WordColours.Length],
                Stroke = Colors.Transparent,
                StrokeThickness = 2,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                Padding = new Thickness(7, 4),
                Margin = new Thickness(3, 3),
                Content = new VerticalStackLayout
                {
                    Spacing = 1,
                    Children = { dictionaryForm, blocks },
                },
            };

            int index = cells.Count;
            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) => Pick(index);
            box.GestureRecognizers.Add(tap);

            cells.Add(new WordCell { Word = word, Box = box });

            return box;
        }

        // Picking a word outlines its box. Nothing else changes, now that the
        // dictionary form is shown from the start: the outline is the whole
        // answer to the tap, and says which word a card would be made from.
        void Pick(int index)
        {
            if (index < 0 || index >= cells.Count || index == picked)
            {
                return;
            }

            if (picked >= 0)
            {
                cells[picked].Box.Stroke = Colors.Transparent;
            }

            picked = index;
            cells[index].Box.Stroke = Picked;

            // Brought up to full on the first pick and left alone after that.
            ankiButton.Opacity = 1;
            ankiButton.IsEnabled = true;
        }

        // Everything up to the point of sending, which is as far as this goes
        // today: work out whether Anki can be reached at all, and ask for what
        // is missing. The insert itself is the next piece.
        async void OnAddToAnkiClicked(object? sender, EventArgs e)
        {
            FlashCard? card = BuildCard();

            if (card == null)
            {
                return;
            }

            // Asked again on every tap rather than once at startup, since the
            // permission can be taken away in Settings while the app is open.
            AnkiAvailability availability = ankiService.CheckAvailability();

            if (availability == AnkiAvailability.NotInstalled)
            {
                // Worth saying both halves. If the app really is installed then
                // this is our manifest missing its <queries> entry, and from
                // here the two are indistinguishable.
                await DisplayAlertAsync(
                    "AnkiDroid not found",
                    "Tankou could not reach AnkiDroid. Install it, or check it "
                        + "is the AnkiDroid app rather than another Anki client.",
                    "OK");
                return;
            }

            if (availability == AnkiAvailability.PermissionNeeded
                && !await ankiService.RequestPermissionAsync())
            {
                // Refusing is a normal answer, so this explains the cost rather
                // than scolding, and the button stays usable for a second go.
                await DisplayAlertAsync(
                    "Permission needed",
                    "Tankou needs access to your AnkiDroid collection to add "
                        + "cards to it.",
                    "OK");
                return;
            }

            // Held off while the insert runs, so a second tap cannot add the
            // same word twice. The text changes too, since crossing into
            // another app can take a moment on a large collection.
            string was = ankiButton.Text;
            ankiButton.IsEnabled = false;
            ankiButton.Text = "Adding...";

            AnkiAddResult result;

            try
            {
                result = await ankiService.AddNoteAsync(card);
            }
            finally
            {
                ankiButton.Text = was;
                ankiButton.IsEnabled = true;
            }

            // Told apart from a failure on purpose. Nothing went wrong, the
            // word is simply already studied, and AnkiDroid would have taken a
            // second copy without a word of complaint.
            if (result.Duplicate)
            {
                await DisplayAlertAsync(
                    "Already there",
                    $"{card.Word} is already in your {result.NoteType} notes, "
                        + "so nothing was added.",
                    "OK");
                return;
            }

            if (!result.Added)
            {
                await DisplayAlertAsync(
                    "Not added",
                    result.Problem ?? "AnkiDroid did not say what went wrong.",
                    "OK");
                return;
            }

            // Names the deck and note type, because the card went somewhere the
            // user chose in another app and they should not have to go looking
            // to find out where.
            await DisplayAlertAsync(
                "Added",
                $"{card.Word} went into {result.Deck} as {result.NoteType}.",
                "OK");
        }

        // The card for whatever is picked, or null when nothing is. Built on
        // demand rather than on every tap: a card object nobody reads yet would
        // only be somewhere for mistakes to hide.
        //
        // The sentence's three parts cost nothing here. cells is already in
        // sentence order, so the prefix is the surfaces before the picked word
        // and the suffix is the ones after it. No counting of characters, which
        // is the part that would otherwise drift and bold the wrong word.
        public FlashCard? BuildCard()
        {
            if (picked < 0 || picked >= cells.Count)
            {
                return null;
            }

            JapaneseWord word = cells[picked].Word;

            return new FlashCard
            {
                Word = word.DictionaryForm,

                // The reading of the dictionary form, not of what was written.
                // Empty for a word MeCab does not know, which is honest: there
                // is nothing to put there.
                WordReading = tokenizer?.ReadingOf(word.DictionaryForm)
                    ?? string.Empty,

                Sentence = new ExampleSentence
                {
                    Prefix = Join(0, picked),
                    Word = word.Surface,
                    Suffix = Join(picked + 1, cells.Count),

                    // Null rather than empty, so a card with no English says so
                    // instead of carrying a blank field.
                    Translation = sentenceTranslation.Length == 0
                        ? null
                        : sentenceTranslation,

                    // Built here because this is the only place that has a
                    // reading per word, which is what makes the kana line up
                    // with the right kanji.
                    Furigana = AnkiFurigana.RenderSentence(
                        cells.Select(cell =>
                            (cell.Word.Surface, cell.Word.Reading))),
                },
            };
        }

        string Join(int from, int until)
        {
            return string.Concat(cells
                .Skip(from)
                .Take(until - from)
                .Select(cell => cell.Word.Surface));
        }
    }
}

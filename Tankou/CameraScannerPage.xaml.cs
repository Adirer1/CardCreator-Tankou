

using Tankou.Components.Pages.Native;
using Tankou.Core.Services;
using Tankou.Core.Models;
using Tankou.Services;

namespace Tankou
{
    public partial class CameraScannerPage : ContentPage
    {
        private enum ScannerState
        {
            LiveFeed,
            SentenceSelection
        }

        ScannerState state = ScannerState.LiveFeed;
        bool isEditing;

        readonly IOcrService ocrService = new MlKitOcrService();
        readonly ITranslationService translationService = new MlKitTranslationService();

        CapturedSentence? capturedSentence;
        public CameraScannerPage()
        {
            InitializeComponent();
            cameraView.OnError += OnCameraError;
            cameraView.PermissionsResult += OnPermissionsResult;
            cameraView.OCR = ReadAndShowAsync;
            boxOverlay.SelectedTextChanged = ShowCapturedText;

            // The wheel's rows are taller than the window it shows them
            // through, and the stack is only moved rather than cut, so without
            // a clip the rows above and below spill over the script tag and
            // out of the bubble. The clip has to be the size layout settled on,
            // since the column is a star width, which is why it is set here
            // rather than in XAML.
            wheelViewport.SizeChanged += OnWheelViewportSizeChanged;

            // The applied check is placed from the aiming ring, and the ring is
            // placed as a fraction of the frame, so where it lands is only
            // known once the canvas has a size.
            cameraCanvas.SizeChanged += OnCameraCanvasSizeChanged;

            // The caption sits above the capture button, whose height comes
            // from its text and padding and so is only known once it has been
            // measured.
            captureButton.SizeChanged += PlaceCaption;

            // The applied check is placed from that same ring, and the two
            // sizes arrive at different moments: the canvas learns its own
            // above, the label learns its own when its glyph is measured.
            // Whichever is last is what completes the placement.
            appliedCheck.SizeChanged += OnAppliedCheckSizeChanged;
            ////temporary test code to show average color of camera frame
            //var testOcr = new TestOcr((r, g, b) =>
            //MainThread.BeginInvokeOnMainThread(() => colorBox.Color = Color.FromRgb(r, g, b)));
            //cameraView.OCR = testOcr.ReadFrameAsync;

        }


        void OnCameraCanvasSizeChanged(object? sender, EventArgs e)
        {
            if (cameraCanvas.Width <= 0 || cameraCanvas.Height <= 0)
            {
                return;
            }

            // Kept rather than used here, because the check may not have been
            // measured yet and placing it needs its own height.
            ringCentreY = cameraCanvas.Y
                + cameraCanvas.Height * SentenceBoxOverlay.RingCentreFraction;

            PlaceAppliedCheck();
        }

        // Lifts the caption clear of the button underneath it.
        //
        // The button's height is measured rather than assumed, because it comes
        // from its text and padding and so changes with the user's font scale.
        // Capture and Next are the same size and are never on screen together,
        // so either one answers for both, and Capture is the one visible at
        // launch. Guarded on a real measurement, so a button that has been
        // hidden and reports nothing leaves the last good placement alone.
        void PlaceCaption(object? sender, EventArgs e)
        {
            if (captureButton.Height <= 0)
            {
                return;
            }

            // The air above the button is the same as the air below it, so the
            // button sits evenly between the caption and the bottom of the
            // screen instead of being crowded against either. Read off the
            // button's own margin rather than written again here, so the two
            // cannot drift apart.
            double bottom = captureButton.Margin.Bottom * 2
                + captureButton.Height;

            Thickness margin = captionBlock.Margin;
            captionBlock.Margin = new Thickness(margin.Left, 0, margin.Right, bottom);
        }

        // Where the aiming ring's centre sits, in the coordinates the check is
        // placed in. Zero until the canvas has a size.
        double ringCentreY;

        void OnAppliedCheckSizeChanged(object? sender, EventArgs e)
        {
            PlaceAppliedCheck();
        }

        // Puts the check on the ring's centre. Called from both size handlers,
        // since it needs a number from each and neither can say when the other
        // arrives.
        void PlaceAppliedCheck()
        {
            if (ringCentreY <= 0 || appliedCheck.Height <= 0)
            {
                return;
            }

            // Translation is measured from where layout already put the view,
            // and that slot carries the page grid's status bar inset, which is
            // why it is subtracted rather than added. Same rule as the bubble's
            // placement further down.
            appliedCheck.TranslationY = ringCentreY
                - appliedCheck.Y
                - appliedCheck.Height / 2;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Only a fresh arrival goes back to the live feed. This used to
            // reset unconditionally, which was harmless while nothing ever
            // navigated away from this page: now that word selection does,
            // an unconditional reset would throw the captured sentence away
            // every time the user came back to look at it again.
            if (capturedSentence == null)
            {
                state = ScannerState.LiveFeed;
            }

            ApplyState();

            // The sidebar can be opened from here, and the camera stops while
            // it is. Subscribed on arrival rather than in the constructor so
            // the handler is not left attached to a page nobody is looking at.
            if (Shell.Current != null)
            {
                Shell.Current.PropertyChanged += OnShellPropertyChanged;
            }

            // Started and not waited for: the camera and the OCR do not need
            // the model, and a capture taken before it arrives simply shows no
            // English. Here rather than in the constructor because it returns
            // early once ready, so coming back to the page is another try for
            // a phone that had no network at launch. It reports failure by
            // returning false rather than throwing, so there is nothing to
            // catch around it.
            _ = translationService.SetUpAsync();
        }

        
        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            // The camera stops whenever the page is hidden, whatever the state is.
            cameraView.IsOn = false;

            if (Shell.Current != null)
            {
                Shell.Current.PropertyChanged -= OnShellPropertyChanged;
            }
        }

        // The page freezes under the sidebar. Stopping the preview rather than
        // only covering it: a camera still moving behind the white hue would
        // read as the page being live, and it would go on burning battery for
        // a picture nobody can act on.
        void OnShellPropertyChanged(
            object? sender,
            System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != Shell.FlyoutIsPresentedProperty.PropertyName)
            {
                return;
            }

            if (Shell.Current?.FlyoutIsPresented == true)
            {
                cameraView.IsOn = false;
                return;
            }

            // Back through ApplyState rather than straight to IsOn = true, so
            // a sentence that was frozen before the sidebar opened stays frozen
            // after it closes.
            ApplyState();
        }

        // The only place that makes the screen match the state. Handlers set the
        // state and call this instead of reaching for widgets themselves.
        void ApplyState()
        {
            // Cleared first, because the delete button below is decided by
            // whether a character is still selected.
            if (state != ScannerState.SentenceSelection || isEditing)
            {
                ClearSelection();
            }

            cameraView.IsOn = state == ScannerState.LiveFeed;
            captureButton.IsVisible = state == ScannerState.LiveFeed;
            editButton.IsVisible = state == ScannerState.SentenceSelection;

            bool editing = state == ScannerState.SentenceSelection && isEditing;
            confirmEditButton.IsVisible = editing;

            // Next takes over the capture button's place once a sentence is
            // frozen. Away while editing, where the sentence is still being
            // changed and moving on from it would be premature.
            nextButton.IsVisible = state == ScannerState.SentenceSelection && !editing;

            // The pencil means edit while viewing and cancel while editing, so
            // the slash and the red outline only show in the second case.
            editSlash.IsVisible = editing;
            editButton.StrokeThickness = editing ? 2 : 0;

            // The discard button is also a cross, so it stays away while editing
            // to keep one meaning per button on screen.
            discardButton.IsVisible = state == ScannerState.SentenceSelection && !editing;

            // Undo belongs to the captured sentence, so it only appears while
            // one is on screen, and is dim and dead until a correction has been
            // made. Same treatment as the check, for the same reason: a MAUI
            // Button looks normal when disabled unless the page says otherwise.
            undoButton.IsVisible = state == ScannerState.SentenceSelection && !editing;
            bool canUndo = capturedSentence?.CanUndo == true;
            undoButton.IsEnabled = canUndo;
            undoButton.Opacity = canUndo ? 1 : 0.4;

            // Delete belongs to the highlighted character rather than to the
            // sentence, so with nothing highlighted it is absent, not dimmed.
            deleteCharacterButton.IsVisible = state == ScannerState.SentenceSelection
                && !editing
                && selectedOffset >= 0;

            // Tapping away is what commits, so the catcher is awake exactly
            // when there is something to commit. Decided here, after the
            // ClearSelection at the top, for the same reason the delete button
            // is: both are answers to whether a character is still selected.
            commitCatcher.IsVisible = state == ScannerState.SentenceSelection
                && !editing
                && selectedOffset >= 0;

            capturedLabel.IsVisible = !editing;
            capturedEditor.IsVisible = editing;
            captionBorder.Stroke = editing ? Colors.White : Colors.Transparent;

            // The check only has work while the editor holds something the label
            // does not, so that is when it is lit, outlined green and alive.
            bool hasEdits = (capturedEditor.Text ?? string.Empty) != captionText;
            confirmEditButton.BorderWidth = hasEdits ? 2 : 0;
            confirmEditButton.IsEnabled = hasEdits;

            // A MAUI Button keeps its normal look when disabled unless the page
            // declares a Disabled visual state, so the dimming is set by hand.
            confirmEditButton.Opacity = hasEdits ? 1 : 0.4;

            // The ring aims the live feed, so a frozen frame has no use for it.
            boxOverlay.ShowRing = state == ScannerState.LiveFeed;

            // A flash still running when the sentence is discarded would be
            // left hanging over the live feed, so leaving selection takes it
            // away. The bump is what makes a fade already in flight give up
            // instead of finishing over the top of this.
            if (state != ScannerState.SentenceSelection)
            {
                appliedFlash++;
                appliedCheck.CancelAnimations();
                appliedCheck.Opacity = 0;
            }
        }

        void OnCameraError(object? sender, string message)
        {
          ShowStatusLabel(message);
        }

        void OnPermissionsResult(object? sender, bool granted)
        {
            if (!granted)
            {
                ShowStatusLabel("Camera permission denied. Please enable it in settings.");
            }
        }

        void ShowStatusLabel(string message)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                statusLabel.Text = message;
                statusLabel.IsVisible = true;
            });
        }
        async void OnCaptureClicked(object? sender, EventArgs e)
        {
            state = ScannerState.SentenceSelection;

            // Built before ApplyState, which reads CanUndo off it to decide
            // whether the undo button is alive.
            capturedSentence = new CapturedSentence(captionText,
                boxOverlay.RecentSentences());

            ApplyState();
            UpdateTranslation();

            // A shutter flash: full white, then faded away over a moment.
            captureFlash.Opacity = 0.9;
            captureFlash.IsVisible = true;
            await captureFlash.FadeToAsync(0, 220, Easing.CubicOut);
            captureFlash.IsVisible = false;
        }

        // The pencil enters edit mode, and leaves it without keeping whatever
        // has not been confirmed. The check is the only way the edited text
        // reaches the label.
        // Moves on to word selection. The spaces come out for the same reason
        // the translation takes them out: they are the OCR's and the overlay's,
        // not the sentence's, and MeCab reads each one as a word boundary. The
        // caption keeps them, because its offsets are counted against it.
        async void OnNextClicked(object? sender, EventArgs e)
        {
            string finished = (capturedSentence?.CurrentText ?? string.Empty)
                .Replace(" ", string.Empty);

            if (finished.Length == 0)
            {
                return;
            }

            // The English goes along with it, since the card wants it and the
            // word page has no way to ask for it: the translation service lives
            // here. Legitimately empty when the answer has not come back yet,
            // or when the model never became ready, so the word page has to
            // cope with that rather than assume there is one.
            await Navigation.PushAsync(
                new WordSelectionPage(finished, translationLabel.Text ?? string.Empty));
        }

        // The phone's back button unwinds one level at a time rather than
        // jumping straight out, so a press never throws away more than the user
        // was looking at. Without this it would close the app outright, since
        // the scanner is the first page on the stack.
        //
        // Back always undoes and never confirms. That is the whole reason the
        // wheel closes through ClearSelection here instead of CommitChoice:
        // tapping away commits, backing out does not.
        protected override bool OnBackButtonPressed()
        {
            if (state != ScannerState.SentenceSelection)
            {
                return base.OnBackButtonPressed();
            }

            // The wheel is the innermost thing open, so it goes first. This
            // also restores the caption, which may be showing a preview of a
            // suggestion rather than the sentence.
            if (selectedOffset >= 0)
            {
                ClearSelection();
                ApplyState();
                return true;
            }

            if (isEditing)
            {
                // The same thing the pencil does to cancel: leave edit mode
                // without the editor's text reaching the caption. Unfocused
                // for the reason the confirm path gives, that a focused view
                // which then gets hidden can leave the keyboard up. Android
                // usually spends the first press closing that keyboard itself,
                // so this branch is reached less often than it looks.
                capturedEditor.Unfocus();
                isEditing = false;
                ApplyState();
                return true;
            }

            // Nothing open, so the level being left is the captured sentence
            // itself.
            OnDiscardClicked(this, EventArgs.Empty);
            return true;
        }

        void OnEditTapped(object? sender, TappedEventArgs e)
        {
            isEditing = !isEditing;

            if (isEditing)
            {
                capturedEditor.Text = captionText;
            }

            ApplyState();

            if (isEditing)
            {
                capturedEditor.Focus();
            }
        }

        // Confirming keeps the text and leaves edit mode, so the caption turning
        // back into a label is the answer to the tap. The editor is unfocused
        // first: a focused view that is hidden can leave the keyboard up.
        void OnConfirmEditClicked(object? sender, EventArgs e)
        {
            SetCaption(capturedEditor.Text ?? string.Empty);

            // A typed edit changes the sentence as much as a tapped one does, so
            // it goes through the model too. Otherwise the readings stay ranked
            // against the old text and a later tap means a different character
            // to the model than to the label.
            capturedSentence?.ApplyChange(captionText);

            isEditing = false;
            capturedEditor.Unfocus();
            ApplyState();
            UpdateTranslation();
        }

        // Every keystroke moves the text away from what the label holds, which is
        // what the check's outline reports.
        void OnEditorTextChanged(object? sender, TextChangedEventArgs e)
        {
            ApplyState();
        }

        // The caption's plain text. The label itself holds FormattedText so
        // one character can be restyled, and reading Text back off a Label in
        // that state is not reliable, so this is what every caller compares
        // and copies. Written only through SetCaption.
        string captionText = string.Empty;

        static readonly Color CaptionEmphasis = Color.FromArgb("#C9A7FF");

        // The Japanese the English on screen was asked about. Corrections come
        // through here on every tap out of the wheel, most of which change
        // nothing, so this is what keeps a translation from being asked for
        // twice. It is set when the question goes out, not when the answer
        // comes back, because the question is what it guards against repeating.
        string translatedText = string.Empty;

        // Called wherever the sentence itself changes, never for a wheel
        // preview: a preview is not a sentence yet. The English is taken away
        // the moment the Japanese changes, so a stale translation is never
        // sitting under a corrected sentence, and the label stays hidden until
        // there is something in it rather than showing an empty strip.
        //
        // async void is deliberate. Nothing awaits this, and TranslateAsync
        // answers an empty string instead of throwing, so there is no exception
        // to lose.
        async void UpdateTranslation()
        {
            // The spaces are ours, not the sentence's: the OCR puts one between
            // a block's lines and the overlay puts one between sentences. They
            // are left in the caption, where offsets are counted against it,
            // and taken out only here, because Japanese has no spaces and the
            // model reads each one as a word boundary.
            string japanese = (capturedSentence?.CurrentText ?? string.Empty)
                .Replace(" ", string.Empty);

            if (japanese == translatedText)
            {
                return;
            }

            translatedText = japanese;
            translationLabel.Text = string.Empty;
            translationBorder.IsVisible = false;

            if (japanese.Length == 0)
            {
                return;
            }

            string english = await translationService.TranslateAsync(japanese);

            translationLabel.Text = english;
            translationBorder.IsVisible = english.Length > 0;
        }

        void SetCaption(string text)
        {
            SetCaption(text, -1, 0);
        }

        // Writes the caption, optionally with one run of characters bold and
        // purple. That run is the selected character, or the suggestion
        // standing in for it while the wheel is open, which is why its length
        // is a parameter: a two character suggestion is emphasised whole.
        //
        // Spans do not reliably inherit the Label's own colour and size, so
        // every span is given both, the size taken from the label so it stays
        // with the XAML.
        void SetCaption(string text, int emphasisOffset, int emphasisLength)
        {
            captionText = text ?? string.Empty;

            FormattedString formatted = new FormattedString();
            double size = capturedLabel.FontSize;

            int end = emphasisOffset + emphasisLength;
            bool emphasise = emphasisOffset >= 0
                && emphasisLength > 0
                && emphasisOffset < captionText.Length;

            if (!emphasise)
            {
                formatted.Spans.Add(new Span
                {
                    Text = captionText,
                    TextColor = Colors.White,
                    FontSize = size,
                });

                capturedLabel.FormattedText = formatted;
                return;
            }

            end = Math.Min(end, captionText.Length);

            if (emphasisOffset > 0)
            {
                formatted.Spans.Add(new Span
                {
                    Text = captionText.Substring(0, emphasisOffset),
                    TextColor = Colors.White,
                    FontSize = size,
                });
            }

            formatted.Spans.Add(new Span
            {
                Text = captionText.Substring(emphasisOffset, end - emphasisOffset),
                TextColor = CaptionEmphasis,
                FontAttributes = FontAttributes.Bold,
                FontSize = size,
            });

            if (end < captionText.Length)
            {
                formatted.Spans.Add(new Span
                {
                    Text = captionText.Substring(end),
                    TextColor = Colors.White,
                    FontSize = size,
                });
            }

            capturedLabel.FormattedText = formatted;
        }

        // The selected character, as an index into the caption's text, or -1
        // when nothing is selected. A character can be selected without the
        // bubble opening, which is what happens when no reading disagreed
        // there: there is nothing to suggest, but deleting it is still an
        // answer, so the selection has to outlive the bubble.
        int selectedOffset = -1;

        // What the wheel is showing. Position 0 is always the character
        // already in the sentence, then the readings' suggestions closest
        // first, then the confusables table's, which begin at
        // wheelConfusablesStart.
        string[] wheelChoices = Array.Empty<string>();
        int wheelConfusablesStart;

        // One Label per suggestion, in the same order, so a row can be
        // restyled by index without searching the stack.
        readonly List<Label> wheelRows = new List<Label>();

        // Which row is under the marker, and where the stack was when the
        // finger went down. TotalY is measured from the start of the gesture,
        // so the offset it is added to has to be the one from then.
        int wheelPosition;
        double wheelPanStart;

        const double WheelRowHeight = 22;
        const double WheelRuleHeight = 1;
        const double WheelViewportHeight = 66;

        // Where the stack has to sit for row i to be centred in the viewport.
        static double WheelRestFor(int index)
        {
            return (WheelViewportHeight - WheelRowHeight) / 2 - index * WheelRowHeight;
        }

        // The same formula backwards: the row nearest to a given offset.
        static int WheelRowAt(double offset)
        {
            return (int)Math.Round(((WheelViewportHeight - WheelRowHeight) / 2 - offset) / WheelRowHeight);
        }

        void OnCaptionTapped(object? sender, TappedEventArgs e)
        {
            if (state != ScannerState.SentenceSelection || isEditing)
            {
                return;
            }

            Point? where = e.GetPosition(capturedLabel);
            if (where == null)
            {
                return;
            }

            // Read before committing, and that is what makes one tap enough to
            // move to another character. The caption is showing a preview, and
            // a preview is exactly what committing produces, so the character
            // the finger landed on means the same thing before and after. It
            // would not if the tap cancelled instead: the text would change
            // under an offset already taken.
            (int Offset, Rect Bounds)? character = FindCharacter(where.Value);

            // Tapping the caption while the wheel is open is what commits,
            // since the finger comes here anyway to leave it.
            if (selectedOffset >= 0)
            {
                CommitChoice();
            }

            if (character == null)
            {
                ClearSelection();
                ApplyState();
                return;
            }

            // The offset indexes the caption, so it only means the same
            // character to the model while the two hold the same text. After
            // the commit above they do, so this is only catching a genuine
            // divergence.
            if (capturedSentence == null || capturedSentence.CurrentText != captionText)
            {
                ClearSelection();
                ApplyState();
                return;
            }

            selectedOffset = character.Value.Offset;
            SetCaption(capturedSentence.CurrentText, selectedOffset, 1);

            // The wheel only opens where something disagreed. Elsewhere the
            // highlight and the delete button are the whole of the selection.
            string[] alternatives = capturedSentence.AlternativesFor(selectedOffset, out int fromReadings);
            if (alternatives.Length > 0)
            {
                // The character already in the sentence goes in front, so the
                // wheel opens on it and leaving it changes nothing until the
                // user has deliberately scrolled off it. Without this the
                // first thing shown is a replacement, and a user who taps つ,
                // sees っ and taps away has changed the text without ever
                // meaning to. Everything after it shifts by one, which is why
                // the confusables start one later than the model reported.
                wheelChoices = new string[alternatives.Length + 1];
                wheelChoices[0] = capturedSentence.CurrentText[selectedOffset].ToString();
                alternatives.CopyTo(wheelChoices, 1);
                wheelConfusablesStart = fromReadings + 1;

                BuildWheelRows();

                // Placed straight away rather than animated: there is nowhere
                // it is coming from. No preview to show either, since position
                // 0 is the sentence as it stands.
                wheelPosition = 0;
                wheelStack.TranslationY = WheelRestFor(0);
                MarkCurrentRow();
                ShowScriptTag();
                ShowCommitState();

                ShowBubbleAbove(character.Value.Bounds);
            }

            ApplyState();
        }

        // Takes whatever is under the marker and closes the wheel. On the
        // unchanged character this changes nothing, since ReplaceCharacter
        // refuses a replacement equal to what is already there, so leaving the
        // wheel without scrolling is free.
        //
        // The caption is not written here. ClearSelection sets it from the
        // model, which by then holds the new text, so there is one place that
        // knows how the label is filled.
        //
        // Note that this only runs when the user leaves the wheel. There is no
        // separate cancel: backing out of a correction is what undo is for.
        void CommitChoice()
        {
            string choice = CentredChoice();

            // Read before and compared after, which is what decides whether the
            // check flashes. ReplaceCharacter refuses a replacement equal to
            // what is already there, so asking the model what changed is a
            // reading of it, while testing wheelPosition would be a guess at
            // the same answer from outside.
            string before = capturedSentence?.CurrentText ?? string.Empty;

            // An empty choice would read as a deletion, since that is what the
            // empty string means to ReplaceCharacter.
            if (capturedSentence != null && selectedOffset >= 0 && choice.Length > 0)
            {
                capturedSentence.ReplaceCharacter(selectedOffset, choice);
            }

            bool changed = (capturedSentence?.CurrentText ?? string.Empty) != before;

            // The replacement can be longer or shorter than one character, so
            // every offset after it has moved and the selection's own is stale.
            ClearSelection();

            // Runs on every tap out of the wheel, including the ones that chose
            // the character that was already there. UpdateTranslation compares
            // the text before asking, which is what makes that harmless.
            UpdateTranslation();

            if (changed)
            {
                FlashApplied();
            }
        }

        // Every way out of the wheel other than the caption. The caption has
        // its own handler because a tap there also picks the next character,
        // while here there is nothing under the finger to move to.
        //
        // CommitChoice clears the selection and refreshes the English, so
        // ApplyState is only here to take the delete button and this catcher
        // back off screen.
        void OnBackgroundTapped(object? sender, TappedEventArgs e)
        {
            if (selectedOffset < 0)
            {
                return;
            }

            CommitChoice();
            ApplyState();
        }

        // Counts the flashes so a fade can tell whether it is still the current
        // one. Two corrections in quick succession otherwise end with the first
        // one's fade out hiding the second one's check.
        int appliedFlash;

        // Shown at once and taken away slowly: the arriving is the message, so
        // it is not worth animating, while the leaving should not be abrupt.
        async void FlashApplied()
        {
            int flash = ++appliedFlash;

            // Assigning Opacity does not stop an animation already driving it,
            // so a fade from the last flash would carry on pulling this one
            // back down to zero.
            appliedCheck.CancelAnimations();
            appliedCheck.Opacity = 1;

            await Task.Delay(250);

            if (flash != appliedFlash)
            {
                return;
            }

            await appliedCheck.FadeToAsync(0, 400, Easing.CubicIn);
        }

        // Removes the highlighted character. The empty string is a replacement
        // like any other, so the model needs nothing of its own for this.
        void OnDeleteCharacterClicked(object? sender, EventArgs e)
        {
            if (capturedSentence == null || selectedOffset < 0)
            {
                return;
            }

            capturedSentence.ReplaceCharacter(selectedOffset, string.Empty);

            ClearSelection();
            ApplyState();
            UpdateTranslation();
        }

        // The caption preview, the tag and the marker are all answers to
        // "which row is under the marker", so they are refreshed together
        // whenever that changes.
        // One row per suggestion, each exactly WheelRowHeight tall so the
        // offset arithmetic holds. Rebuilt per selection: the lists are a
        // handful of items and reusing them would mean reconciling counts for
        // nothing.
        //
        // A row is the character plus a rule across the full width beneath it.
        // The rule is what makes the bare space either side of the character
        // read as part of the row, which is where the finger goes to drag
        // without covering what it is choosing.
        void BuildWheelRows()
        {
            wheelStack.Clear();
            wheelRows.Clear();

            foreach (string choice in wheelChoices)
            {
                Label text = new Label
                {
                    Text = choice,
                    HeightRequest = WheelRowHeight - WheelRuleHeight,
                    HorizontalOptions = LayoutOptions.Fill,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                };

                BoxView rule = new BoxView
                {
                    HeightRequest = WheelRuleHeight,
                    Color = Color.FromArgb("#3A3A3A"),
                    HorizontalOptions = LayoutOptions.Fill,
                };

                VerticalStackLayout row = new VerticalStackLayout
                {
                    Spacing = 0,
                    HeightRequest = WheelRowHeight,
                    HorizontalOptions = LayoutOptions.Fill,
                };
                row.Add(text);
                row.Add(rule);

                // The Label is what gets restyled, so that is what is kept.
                wheelRows.Add(text);
                wheelStack.Add(row);
            }
        }

        // The finger moves the stack while it is down, and on release the
        // stack animates to the nearest row's rest position. Snapping is
        // therefore unconditional and always lands on a row, which is what
        // CarouselView would not do.
        void OnWheelPanned(object? sender, PanUpdatedEventArgs e)
        {
            if (wheelRows.Count == 0)
            {
                return;
            }

            switch (e.StatusType)
            {
                case GestureStatus.Started:
                    wheelPanStart = wheelStack.TranslationY;
                    break;

                case GestureStatus.Running:
                    // Clamped to the ends, so neither end can be scrolled past
                    // and then snapped back from, which is what made the bottom
                    // of the wheel feel sticky.
                    wheelStack.TranslationY = Math.Clamp(
                        wheelPanStart + e.TotalY,
                        WheelRestFor(wheelRows.Count - 1),
                        WheelRestFor(0));

                    // Followed live, but only acted on when the nearest row
                    // actually changes, so the caption is rewritten a few times
                    // per scroll rather than every frame.
                    int nearest = Math.Clamp(WheelRowAt(wheelStack.TranslationY), 0, wheelRows.Count - 1);
                    if (nearest != wheelPosition)
                    {
                        wheelPosition = nearest;
                        MarkCurrentRow();
                        ShowChoiceInCaption();
                        ShowScriptTag();
                        ShowCommitState();
                    }
                    break;

                case GestureStatus.Completed:
                case GestureStatus.Canceled:
                    SettleWheel();
                    break;
            }
        }

        async void SettleWheel()
        {
            await wheelStack.TranslateTo(0, WheelRestFor(wheelPosition), 140, Easing.CubicOut);
        }

        // A tap on a row that is only peeking brings it to the centre, so
        // reaching a suggestion two rows down is one tap rather than a careful
        // drag. It moves the wheel and nothing else: committing is still a tap
        // away from it, which is why no choice is taken here.
        void OnWheelTapped(object? sender, TappedEventArgs e)
        {
            if (wheelRows.Count == 0)
            {
                return;
            }

            Point? where = e.GetPosition(wheelViewport);
            if (where == null)
            {
                return;
            }

            // The stack's own coordinates are the viewport's shifted by however
            // far it has been scrolled, and every row is exactly one row tall,
            // so the row under the finger is a subtraction and a division.
            //
            // WheelRowAt is deliberately not used: it answers which row a rest
            // position belongs to, which is a different question, and it
            // carries the viewport's centring that a tap does not have.
            int row = (int)Math.Floor(
                (where.Value.Y - wheelStack.TranslationY) / WheelRowHeight);

            row = Math.Clamp(row, 0, wheelRows.Count - 1);

            // The centred row is already where a tap would ask it to go, and
            // animating to where the wheel already sits would only flicker.
            // This is also what absorbs the tap that Android raises at the end
            // of a drag that barely moved.
            if (row == wheelPosition)
            {
                return;
            }

            wheelPosition = row;

            // The same four as the pan handler, for the same reason: they are
            // all answers to which row is under the marker. Leaving out the
            // caption preview would show the sentence as the old row would
            // leave it while the wheel reads as the new one.
            MarkCurrentRow();
            ShowChoiceInCaption();
            ShowScriptTag();
            ShowCommitState();

            SettleWheel();
        }

        void OnWheelViewportSizeChanged(object? sender, EventArgs e)
        {
            if (wheelViewport.Width <= 0 || wheelViewport.Height <= 0)
            {
                return;
            }

            wheelViewport.Clip = new Microsoft.Maui.Controls.Shapes.RectangleGeometry(
                new Rect(0, 0, wheelViewport.Width, wheelViewport.Height));
        }

        // Lights the row under the marker and dims the rest.
        void MarkCurrentRow()
        {
            for (int i = 0; i < wheelRows.Count; i++)
            {
                bool current = i == wheelPosition;
                wheelRows[i].FontSize = current ? 18 : 12;
                wheelRows[i].TextColor = current ? Colors.White : Color.FromArgb("#7A7A7A");
            }
        }

        // Puts the centred suggestion into the caption so the user reads the
        // sentence as it would be, rather than guessing from one character in
        // a bubble. The model is untouched: this is the label only, and
        // ClearSelection puts the real text back, so every way out of the
        // wheel drops the preview.
        //
        // The suggestion is emphasised whole, so a two character one shows as
        // two bold characters. Nothing has to be measured for that: the span
        // is part of the text and moves with it, which a box drawn behind the
        // caption could not do without being re-measured every time a preview
        // changed the line's length.
        void ShowChoiceInCaption()
        {
            if (capturedSentence == null || selectedOffset < 0)
            {
                return;
            }

            string choice = CentredChoice();
            if (choice.Length == 0)
            {
                return;
            }

            string text = capturedSentence.CurrentText;
            SetCaption(
                text.Substring(0, selectedOffset) + choice + text.Substring(selectedOffset + 1),
                selectedOffset,
                choice.Length);
        }

        // The marker is dimmed on the unchanged character, where leaving the
        // wheel would change nothing. With the check gone this is the only
        // thing that says so, which is why it is dimmed rather than hidden:
        // the wheel still has to show where its centre is.
        void ShowCommitState()
        {
            wheelMarker.Opacity = wheelPosition == 0 ? 0.3 : 1;
        }

        // Whatever is under the marker, which is what gets committed. Empty
        // when the wheel is closed, so a caller can treat it as a no-op rather
        // than guarding the position itself.
        string CentredChoice()
        {
            if (wheelPosition < 0 || wheelPosition >= wheelChoices.Length)
            {
                return string.Empty;
            }

            return wheelChoices[wheelPosition];
        }

        // The line under the wheel, which says something different depending on
        // where the centred suggestion came from.
        //
        // Position 0 is the character already in the sentence, and it is
        // labelled as such, because the whole point of it being there is that
        // the user can see the wheel is offering a change rather than
        // reporting a fact.
        //
        // Past wheelConfusablesStart are the suggestions the confusables table
        // alone produced, and those get their script named: that is what tells
        // ー from 一 and カ from 力, which look the same at this size. One the
        // readings also offered does not, since the camera really saw it, and
        // a character merely being in the table is no reason to name its
        // script.
        //
        // Blank for the readings in between, and for anything mixed or outside
        // the three scripts. Hidden rather than left as an empty line.
        void ShowScriptTag()
        {
            string label;

            if (wheelPosition == 0)
            {
                label = "unchanged";
            }
            else if (wheelPosition >= wheelConfusablesStart)
            {
                label = JapaneseScript.NameOf(CentredChoice());
            }
            else
            {
                label = string.Empty;
            }

            wheelCurrentScript.Text = label;
            wheelCurrentScript.IsVisible = label.Length > 0;
        }

        // Clears the emphasis and the wheel together. Callers follow it with
        // ApplyState, which is what takes the delete button away.
        void ClearSelection()
        {
            // The caption may be showing a preview rather than the sentence, so
            // the real text goes back, unemphasised, before anything else.
            // Every way out of the wheel comes through here, which is what
            // makes that one assignment enough.
            if (capturedSentence != null)
            {
                SetCaption(capturedSentence.CurrentText);
            }

            selectedOffset = -1;
            wheelChoices = Array.Empty<string>();
            wheelConfusablesStart = 0;
            wheelPosition = 0;

            // Emptied rather than left holding the last character's
            // suggestions, so a reopened bubble never flashes them before the
            // new ones arrive.
            wheelStack.Clear();
            wheelRows.Clear();
            wheelCurrentScript.IsVisible = false;

            // Hidden by opacity rather than IsVisible, because MAUI skips laying
            // out what is not visible and the placement below needs to know
            // where layout put the bubble.
            characterBubble.Opacity = 0;
            bubbleTail.Opacity = 0;

            // A view hidden by Opacity is still laid out and still takes taps,
            // which would land on the bubble instead of the character under it.
            characterBubble.InputTransparent = true;
        }

        // bounds is the character's box in the label's own coordinates, so the
        // label's offset within the bubble's parent is added to reach the
        // coordinates the bubble is placed in.
        void ShowBubbleAbove(Rect bounds)
        {
            Point label = OffsetWithin(capturedLabel, characterBubble.Parent);

            // The tail is a square turned 45 degrees, so the point it adds below
            // the bubble is half its diagonal, and the gap has to clear that.
            const double tailSide = 10;
            double tailDrop = tailSide * Math.Sqrt(2) / 2;
            double gap = tailDrop + 5;

            double x = label.X + bounds.Center.X - characterBubble.WidthRequest / 2;
            double y = label.Y + bounds.Top - characterBubble.HeightRequest - gap;

            // The page grid insets its children below the status bar, so the
            // bubble's own slot is where the usable area starts, not the
            // parent's origin. That makes it the edge to keep clear of.
            double parentWidth = (characterBubble.Parent as VisualElement)?.Width ?? Width;
            double leftmost = characterBubble.X + 4;
            double rightmost = parentWidth - characterBubble.X - characterBubble.WidthRequest - 4;
            if (rightmost > leftmost)
            {
                x = Math.Clamp(x, leftmost, rightmost);
            }
            y = Math.Max(y, characterBubble.Y);

            // Translation is measured from where layout already put each view,
            // which carries that same inset, so placing anything means
            // subtracting its slot first.
            characterBubble.TranslationX = x - characterBubble.X;
            characterBubble.TranslationY = y - characterBubble.Y;
            characterBubble.Opacity = 1;

            // The tail follows the character rather than the bubble, because a
            // character near the screen edge keeps moving after the bubble has
            // stopped. It stays clear of the rounded corners, and its centre
            // sits on the bubble's bottom edge so the point lands below it.
            double corner = 10;
            double tailCentreX = Math.Clamp(
                label.X + bounds.Center.X,
                x + corner + tailSide / 2,
                x + characterBubble.WidthRequest - corner - tailSide / 2);

            bubbleTail.TranslationX = tailCentreX - tailSide / 2 - bubbleTail.X;
            bubbleTail.TranslationY = y + characterBubble.HeightRequest - tailSide / 2 - bubbleTail.Y;
            bubbleTail.Opacity = 1;

            // Open is the only state where the bubble should take a gesture.
            characterBubble.InputTransparent = false;
        }

        // Frame positions are relative to the parent, so the label's offset
        // inside the bubble's own parent is the sum of the frames up to it. The
        // bubble is translated from its slot in that same parent, so walking any
        // higher counts that parent's own position a second time, which on this
        // page is the status bar inset.
        static Point OffsetWithin(VisualElement element, Element? ancestor)
        {
            double x = 0;
            double y = 0;
            Element? current = element;

            while (current is VisualElement visual && current != ancestor)
            {
                x += visual.X;
                y += visual.Y;
                current = visual.Parent;
            }

            return new Point(x, y);
        }

        // MAUI cannot say where a character sits inside a Label, so this reaches
        // the Android TextView underneath and asks its Layout. The Layout works
        // in pixels and leaves out the view's padding, while MAUI works in
        // device independent units, which is what the conversions here are for.
        (int Offset, Rect Bounds)? FindCharacter(Point where)
        {
#if ANDROID
            if (capturedLabel.Handler?.PlatformView is not Android.Widget.TextView view)
            {
                return null;
            }

            Android.Text.Layout? layout = view.Layout;
            if (layout == null)
            {
                return null;
            }

            float density = (float)DeviceDisplay.MainDisplayInfo.Density;
            float x = (float)where.X * density - view.TotalPaddingLeft;
            float y = (float)where.Y * density - view.TotalPaddingTop;

            int line = layout.GetLineForVertical((int)y);
            int lineStart = layout.GetLineStart(line);
            int lineEnd = layout.GetLineEnd(line);

            // The offset is a caret position, which can be on either side of the
            // character under the finger.
            int offset = layout.GetOffsetForHorizontal(line, x);
            if (layout.GetPrimaryHorizontal(offset) > x && offset > lineStart)
            {
                offset--;
            }

            if (offset >= lineEnd)
            {
                offset = lineEnd - 1;
            }

            string text = view.Text ?? string.Empty;
            if (offset < lineStart || offset >= text.Length)
            {
                return null;
            }

            // The spaces between columns are not characters anyone needs
            // alternatives for.
            if (char.IsWhiteSpace(text[offset]))
            {
                return null;
            }

            float startX = layout.GetPrimaryHorizontal(offset);
            float endX = layout.GetPrimaryHorizontal(offset + 1);

            // After the last character of a line the caret reports the line's
            // start rather than its end, which would make the box span the whole
            // line and centre the bubble in the wrong place.
            if (endX <= startX)
            {
                endX = layout.GetLineRight(line);
            }

            Rect bounds = new Rect(
                (Math.Min(startX, endX) + view.TotalPaddingLeft) / density,
                (layout.GetLineTop(line) + view.TotalPaddingTop) / density,
                Math.Abs(endX - startX) / density,
                (layout.GetLineBottom(line) - layout.GetLineTop(line)) / density);

            return (offset, bounds);
#else
            return null;
#endif
        }

        // Steps the sentence back one correction. The caption is refreshed from
        // the model, the same way a correction refreshes it.
        void OnUndoClicked(object? sender, EventArgs e)
        {
            if (capturedSentence == null || !capturedSentence.CanUndo)
            {
                return;
            }

            capturedSentence.Undo();

            // The text has changed length, so the selection's offset is stale.
            // ClearSelection writes the caption from the model, so the undone
            // text lands there with it.
            ClearSelection();
            ApplyState();
            UpdateTranslation();
        }

        // Discarding goes back to an empty caption, not to the text that was
        // read before, so the next reading starts from nothing.
        void OnDiscardClicked(object? sender, EventArgs e)
        {
            state = ScannerState.LiveFeed;
            isEditing = false;
            SetCaption(string.Empty);
            capturedEditor.Text = string.Empty;

            // The readings and the undo history belong to the sentence that was
            // just thrown away.
            capturedSentence = null;

            boxOverlay.Reset();
            ApplyState();

            // With no sentence left there is nothing to translate, so this is
            // what takes the English away with the Japanese.
            UpdateTranslation();
        }

        // The overlay already hands this to the main thread before calling it.
        void ShowCapturedText(string text)
        {
            // A reading that was already in flight when the frame froze must not
            // overwrite the caption the user is now reading or editing.
            if (state != ScannerState.LiveFeed)
            {
                return;
            }

            SetCaption(text);
        }

        async Task ReadAndShowAsync(RgbaFrame frame)
        {
            OcrResultSentences result = await ocrService.ReadFrameAsync(frame);
            MainThread.BeginInvokeOnMainThread(() => boxOverlay.ShowSentences(result));
        }
    }
}

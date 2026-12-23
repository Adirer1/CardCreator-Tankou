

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
            ////temporary test code to show average color of camera frame
            //var testOcr = new TestOcr((r, g, b) =>
            //MainThread.BeginInvokeOnMainThread(() => colorBox.Color = Color.FromRgb(r, g, b)));
            //cameraView.OCR = testOcr.ReadFrameAsync;

        }


        protected override void OnAppearing()
        {
            base.OnAppearing();
            state = ScannerState.LiveFeed;
            ApplyState();
        }

        
        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            // The camera stops whenever the page is hidden, whatever the state is.
            cameraView.IsOn = false;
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

            capturedLabel.IsVisible = !editing;
            capturedEditor.IsVisible = editing;
            captionBorder.Stroke = editing ? Colors.White : Colors.Transparent;

            // The check only has work while the editor holds something the label
            // does not, so that is when it is lit, outlined green and alive.
            bool hasEdits = (capturedEditor.Text ?? string.Empty) != (capturedLabel.Text ?? string.Empty);
            confirmEditButton.BorderWidth = hasEdits ? 2 : 0;
            confirmEditButton.IsEnabled = hasEdits;

            // A MAUI Button keeps its normal look when disabled unless the page
            // declares a Disabled visual state, so the dimming is set by hand.
            confirmEditButton.Opacity = hasEdits ? 1 : 0.4;

            // The ring aims the live feed, so a frozen frame has no use for it.
            boxOverlay.ShowRing = state == ScannerState.LiveFeed;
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
            capturedSentence = new CapturedSentence(capturedLabel.Text ?? string.Empty, //uses empty string if null
                boxOverlay.RecentSentences());

            ApplyState();

            // A shutter flash: full white, then faded away over a moment.
            captureFlash.Opacity = 0.9;
            captureFlash.IsVisible = true;
            await captureFlash.FadeToAsync(0, 220, Easing.CubicOut);
            captureFlash.IsVisible = false;
        }

        // The pencil enters edit mode, and leaves it without keeping whatever
        // has not been confirmed. The check is the only way the edited text
        // reaches the label.
        void OnEditTapped(object? sender, TappedEventArgs e)
        {
            isEditing = !isEditing;

            if (isEditing)
            {
                capturedEditor.Text = capturedLabel.Text;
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
            capturedLabel.Text = capturedEditor.Text;

            // A typed edit changes the sentence as much as a tapped one does, so
            // it goes through the model too. Otherwise the readings stay ranked
            // against the old text and a later tap means a different character
            // to the model than to the label.
            capturedSentence?.ApplyChange(capturedLabel.Text ?? string.Empty);

            isEditing = false;
            capturedEditor.Unfocus();
            ApplyState();
        }

        // Every keystroke moves the text away from what the label holds, which is
        // what the check's outline reports.
        void OnEditorTextChanged(object? sender, TextChangedEventArgs e)
        {
            ApplyState();
        }

        // The highlighted character, as an index into the label's text, or -1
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

            // While a character is selected the caption may be showing a
            // preview, and the character boxes underneath belong to that
            // preview rather than to the sentence. So a tap there dismisses
            // and stops, and selecting another character is the next tap. One
            // tap that both cancelled a preview and selected against the text
            // it had just put back would be reading the finger's position
            // against a layout that no longer exists.
            if (selectedOffset >= 0)
            {
                ClearSelection();
                ApplyState();
                return;
            }

            Point? where = e.GetPosition(capturedLabel);
            if (where == null)
            {
                return;
            }

            (int Offset, Rect Bounds)? character = FindCharacter(where.Value);
            if (character == null)
            {
                ClearSelection();
                ApplyState();
                return;
            }

            // The offset indexes the label, so it only means the same character
            // to the model while the two hold the same text. Nothing is
            // selected at this point, so no preview is in the way: this is
            // only catching a genuine divergence.
            if (capturedSentence == null || capturedSentence.CurrentText != (capturedLabel.Text ?? string.Empty))
            {
                ClearSelection();
                ApplyState();
                return;
            }

            selectedOffset = character.Value.Offset;
            HighlightCharacter(character.Value.Bounds);

            // The wheel only opens where something disagreed. Elsewhere the
            // highlight and the delete button are the whole of the selection.
            string[] alternatives = capturedSentence.AlternativesFor(selectedOffset, out int fromReadings);
            if (alternatives.Length > 0)
            {
                // The character already in the sentence goes in front, so the
                // wheel opens on it and the check does nothing until the user
                // has deliberately scrolled off it. Without this the first
                // thing shown is a replacement, and a user who taps つ, sees
                // っ and presses the check has changed the text without ever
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

        // A tap takes the middle row. The caption is then refreshed from the
        // model rather than spliced here, so there is one place that knows how
        // the text changes.
        void OnBubbleTapped(object? sender, TappedEventArgs e)
        {
            if (capturedSentence == null || selectedOffset < 0)
            {
                return;
            }

            // An empty choice would read as a deletion, since that is what the
            // empty string means to ReplaceCharacter, so it has to stop here
            // rather than fall through.
            string choice = CentredChoice();
            if (choice.Length == 0)
            {
                return;
            }

            capturedSentence.ReplaceCharacter(selectedOffset, choice);
            capturedLabel.Text = capturedSentence.CurrentText;

            // The replacement can be longer or shorter than one character, so
            // every offset after it has moved and the selection's own is stale.
            ClearSelection();
            ApplyState();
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
            capturedLabel.Text = capturedSentence.CurrentText;

            ClearSelection();
            ApplyState();
        }

        // The caption preview, the tag and the check are all answers to "which
        // row is under the marker", so they are refreshed together whenever
        // that changes.
        // One Label per suggestion, each exactly one row tall so the offset
        // arithmetic holds. Rebuilt per selection: the lists are a handful of
        // items and reusing them would mean reconciling counts for nothing.
        void BuildWheelRows()
        {
            wheelStack.Clear();
            wheelRows.Clear();

            foreach (string choice in wheelChoices)
            {
                Label row = new Label
                {
                    Text = choice,
                    HeightRequest = WheelRowHeight,
                    HorizontalOptions = LayoutOptions.Fill,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                };

                wheelRows.Add(row);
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
        // The highlight is then resized to cover the whole replacement, so a
        // two character suggestion highlights two characters. That has to wait
        // for the label to be measured again: the text just changed, and a
        // longer line re-centres, which moves every character on it and not
        // only the replaced one. Dispatch queues the work behind the layout
        // pass the assignment above triggers.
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
            capturedLabel.Text = text.Substring(0, selectedOffset)
                + choice
                + text.Substring(selectedOffset + 1);

            int offset = selectedOffset;
            int length = choice.Length;
            Dispatcher.Dispatch(() =>
            {
                // The selection can have been cleared while this was queued.
                if (selectedOffset != offset)
                {
                    return;
                }

                Rect? bounds = CharacterRange(offset, length);
                if (bounds != null)
                {
                    HighlightCharacter(bounds.Value);
                }
            });
        }

        // The check and the marker are dimmed together on the unchanged
        // character, where pressing the check would do nothing. The check
        // stays tappable: the tap is already a no-op there, and taking the
        // touch away would make the dimming read as the control being broken
        // rather than as having nothing to do.
        void ShowCommitState()
        {
            double opacity = wheelPosition == 0 ? 0.3 : 1;
            commitChoiceButton.Opacity = opacity;
            wheelMarker.Opacity = opacity;
        }

        // Whatever is under the marker, which is what the check commits. Empty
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

        // The box a run of characters occupies in the label as it stands, which
        // is how the highlight learns to cover a two character replacement.
        // Same approach as FindCharacter, which maps a point to a character:
        // MAUI cannot answer either question, so both reach the Android
        // TextView underneath and ask its Layout.
        Rect? CharacterRange(int offset, int length)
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

            string text = view.Text ?? string.Empty;
            if (offset < 0 || offset >= text.Length || length < 1)
            {
                return null;
            }

            int line = layout.GetLineForOffset(offset);

            // A run that would spill onto the next line is cut at this one's
            // end, since a single box cannot cover both.
            int end = Math.Min(offset + length, layout.GetLineEnd(line));
            if (end <= offset)
            {
                return null;
            }

            float density = (float)DeviceDisplay.MainDisplayInfo.Density;
            float startX = layout.GetPrimaryHorizontal(offset);
            float endX = layout.GetPrimaryHorizontal(end);

            // Past the last character of a line the caret reports the line's
            // start, which would make the box span the whole line.
            if (endX <= startX)
            {
                endX = layout.GetLineRight(line);
            }

            return new Rect(
                (Math.Min(startX, endX) + view.TotalPaddingLeft) / density,
                (layout.GetLineTop(line) + view.TotalPaddingTop) / density,
                Math.Abs(endX - startX) / density,
                (layout.GetLineBottom(line) - layout.GetLineTop(line)) / density);
#else
            return null;
#endif
        }

        // The highlight is placed in the caption's own grid, which the label
        // fills, so the box the label reported needs no further offsetting.
        void HighlightCharacter(Rect bounds)
        {
            characterHighlight.WidthRequest = bounds.Width;
            characterHighlight.HeightRequest = bounds.Height;
            characterHighlight.TranslationX = bounds.X;
            characterHighlight.TranslationY = bounds.Y;
            characterHighlight.IsVisible = true;
        }

        // Clears the highlight and the wheel together. Callers follow it with
        // ApplyState, which is what takes the delete button away.
        void ClearSelection()
        {
            // The caption may be showing a preview rather than the sentence, so
            // the real text goes back before anything else. This is the only
            // place that undoes a preview, which is why every way out of the
            // wheel comes through here.
            if (capturedSentence != null)
            {
                capturedLabel.Text = capturedSentence.CurrentText;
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

            characterHighlight.IsVisible = false;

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
            capturedLabel.Text = capturedSentence.CurrentText;

            // The text has changed length, so the selection's offset is stale.
            ClearSelection();
            ApplyState();
        }

        // Discarding goes back to an empty caption, not to the text that was
        // read before, so the next reading starts from nothing.
        void OnDiscardClicked(object? sender, EventArgs e)
        {
            state = ScannerState.LiveFeed;
            isEditing = false;
            capturedLabel.Text = string.Empty;
            capturedEditor.Text = string.Empty;

            // The readings and the undo history belong to the sentence that was
            // just thrown away.
            capturedSentence = null;

            boxOverlay.Reset();
            ApplyState();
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

            capturedLabel.Text = text;
        }

        async Task ReadAndShowAsync(RgbaFrame frame)
        {
            OcrResultSentences result = await ocrService.ReadFrameAsync(frame);
            MainThread.BeginInvokeOnMainThread(() => boxOverlay.ShowSentences(result));
        }
    }
}

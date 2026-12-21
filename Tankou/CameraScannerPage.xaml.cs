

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

            // The bubble is only ever opened by a tap on the caption, so every
            // other state closes it.
            if (state != ScannerState.SentenceSelection || isEditing)
            {
                HideBubble();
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
            ApplyState();
            capturedSentence = new CapturedSentence(capturedLabel.Text ?? string.Empty, //uses empty string if null
                boxOverlay.RecentSentences());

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

        // The character the bubble currently belongs to, as an index into the
        // label's text, or -1 when the bubble is closed.
        int bubbleOffset = -1;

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

            (int Offset, Rect Bounds)? character = FindCharacter(where.Value);
            if (character == null)
            {
                HideBubble();
                return;
            }

            // Tapping the character the bubble already belongs to closes it.
            if (character.Value.Offset == bubbleOffset)
            {
                HideBubble();
                return;
            }

            bubbleOffset = character.Value.Offset;
            ShowBubbleAbove(character.Value.Bounds);
        }

        void HideBubble()
        {
            bubbleOffset = -1;

            // Hidden by opacity rather than IsVisible, because MAUI skips laying
            // out what is not visible and the placement below needs to know
            // where layout put the bubble.
            characterBubble.Opacity = 0;
            bubbleTail.Opacity = 0;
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

        // Discarding goes back to an empty caption, not to the text that was
        // read before, so the next reading starts from nothing.
        void OnDiscardClicked(object? sender, EventArgs e)
        {
            state = ScannerState.LiveFeed;
            isEditing = false;
            capturedLabel.Text = string.Empty;
            capturedEditor.Text = string.Empty;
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

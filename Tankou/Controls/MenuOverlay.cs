namespace Tankou.Controls
{
    // The three line icon, painted on the window rather than placed in a page.
    //
    // It used to be a view inside each page, which meant the page slide
    // animation carried it along: pushing word selection slid the icon off with
    // the scanner and slid a second one in. An overlay is outside the page
    // stack entirely, so transitions cannot touch it, and it keeps its place
    // while the pages move underneath.
    //
    // It also paints above the open flyout, which is what lets a second tap on
    // the icon close the sidebar.
    public class MenuOverlay : WindowOverlay
    {
        readonly MenuIcon icon = new();

        public MenuOverlay(IWindow window)
            : base(window)
        {
            // Touches go through to the app everywhere, so the overlay does not
            // swallow taps meant for the page under it. Only the icon's own
            // bounds are claimed, by Contains below.
            DisableUITouchEventPassthrough = false;

            AddWindowElement(icon);

            Tapped += OnTapped;
        }

        void OnTapped(object? sender, WindowOverlayTappedEventArgs e)
        {
            if (icon.Contains(e.Point))
            {
                AppShell.ToggleFlyout();
            }
        }

        // Drawn rather than built from views, which is the price of being on the
        // window instead of in a page: an overlay paints, it does not lay out.
        sealed class MenuIcon : IWindowOverlayElement
        {
            // Measured from the window's top left corner, which on Android is
            // behind the status bar, so Top has to clear it. This is the one
            // number here that a real phone has to confirm.
            const float Left = 16;
            const float Top = 56;
            const float Size = 44;

            const float BarInset = 12;
            const float BarGap = 6;
            const float BarThickness = 2;

            static readonly Color Disc = Color.FromArgb("#99000000");

            RectF Bounds => new(Left, Top, Size, Size);

            public void Draw(ICanvas canvas, RectF dirtyRect)
            {
                // A dark disc behind the bars, because this sits over a live
                // camera image and white on white disappears in a bright room.
                canvas.FillColor = Disc;
                canvas.FillEllipse(Bounds);

                canvas.StrokeColor = Colors.White;
                canvas.StrokeSize = BarThickness;

                float left = Left + BarInset;
                float right = Left + Size - BarInset;

                // Centred as a group, so the three bars sit in the middle of
                // the disc whatever the gap is set to.
                float first = Top + Size / 2 - BarGap;

                for (int i = 0; i < 3; i++)
                {
                    float y = first + i * BarGap;
                    canvas.DrawLine(left, y, right, y);
                }
            }

            public bool Contains(Point point)
            {
                return Bounds.Contains((float)point.X, (float)point.Y);
            }
        }
    }
}

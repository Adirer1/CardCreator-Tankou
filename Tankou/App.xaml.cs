namespace Tankou
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // Shell rather than a bare NavigationPage, for the sidebar. It
            // still gives everything the NavigationPage did, a stack to push
            // onto and the phone's back button, and it adds the flyout, the
            // white backdrop over the page behind it, and routing to Settings.
            // The scanner page is its content, so that is still what opens.
            Window window = new(new AppShell())
            {
                Title = "Tankou",
            };

            // The menu icon is painted on the window, not placed in a page, so
            // the page slide animation cannot carry it along. Added on Created
            // rather than here, because the window has no handler yet and an
            // overlay with nothing to attach to would be dropped.
            window.Created += (_, _) =>
                window.AddOverlay(new Controls.MenuOverlay(window));

            return window;
        }
    }
}

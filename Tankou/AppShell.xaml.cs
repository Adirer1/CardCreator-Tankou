namespace Tankou
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Settings is reached by route rather than by being a flyout item,
            // so it does not sit in the sidebar as a permanent destination: the
            // sidebar is a menu of actions, and this is one of them.
            Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
        }

        // The only way the sidebar opens, and the second way it closes, the
        // first being a tap on the backdrop.
        //
        // The behaviour is flipped to Flyout only while the drawer is open.
        // Disabled turns off the edge swipe, which would otherwise fight the
        // scanner page's pan gestures, but it also turns off opening in code,
        // so it cannot simply be left on.
        public static void ToggleFlyout()
        {
            if (Current == null)
            {
                return;
            }

            if (Current.FlyoutIsPresented)
            {
                Current.FlyoutIsPresented = false;
                return;
            }

            Current.FlyoutBehavior = FlyoutBehavior.Flyout;
            Current.FlyoutIsPresented = true;
        }

        protected override void OnPropertyChanged(string? propertyName = null)
        {
            base.OnPropertyChanged(propertyName);

            // Locked again the moment it closes, however it was closed, so the
            // edge swipe is only ever live while the drawer is already open.
            if (propertyName == FlyoutIsPresentedProperty.PropertyName
                && !FlyoutIsPresented)
            {
                FlyoutBehavior = FlyoutBehavior.Disabled;
            }
        }

        async void OnSettingsClicked(object? sender, EventArgs e)
        {
            // Closed first, so the sidebar is not left sitting over the page
            // that is being navigated to.
            FlyoutIsPresented = false;

            await GoToAsync(nameof(SettingsPage));
        }
    }
}

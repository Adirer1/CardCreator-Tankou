using Tankou.Services;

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
            Routing.RegisterRoute(nameof(MappingPage), typeof(MappingPage));
            Routing.RegisterRoute(nameof(AboutPage), typeof(AboutPage));
        }

        // The first launch goes straight to the mapping page, so the very first
        // card does not land in the wrong fields before the user has had a say.
        // Once, here rather than in the constructor, because navigating needs
        // the Shell to have arrived somewhere first.
        protected override async void OnNavigated(ShellNavigatedEventArgs args)
        {
            base.OnNavigated(args);

            if (checkedFirstRun)
            {
                return;
            }

            checkedFirstRun = true;

            if (MappingStore.HasBeenIntroduced)
            {
                return;
            }

            await GoToAsync(nameof(MappingPage));
        }

        bool checkedFirstRun;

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

            OpenFlyout();
        }

        // Dismisses whichever sidebar page is showing. The sidebar is still
        // open underneath, untouched, so there is nothing to put back.
        public static async void CloseSidebarPage()
        {
            if (Current == null)
            {
                return;
            }

            await Current.GoToAsync("..");
        }

        static void OpenFlyout()
        {
            if (Current == null)
            {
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

        // The sidebar is deliberately left open. Both pages are presented as
        // modals, which on Android is a window of their own above everything
        // Shell draws, so they cover the open drawer rather than needing it
        // out of the way. Nothing moves on the way in, and on the way out the
        // sidebar is still exactly as it was.
        //
        // Shell will not close it behind our backs either: it only does that
        // for a tap on a real flyout item, and these are ordinary buttons in
        // our own FlyoutContent.
        async void OnSettingsClicked(object? sender, EventArgs e)
        {
            await GoToAsync(nameof(SettingsPage));
        }

        async void OnMappingClicked(object? sender, EventArgs e)
        {
            await GoToAsync(nameof(MappingPage));
        }

        async void OnAboutClicked(object? sender, EventArgs e)
        {
            await GoToAsync(nameof(AboutPage));
        }
    }
}

namespace Tankou
{
    public partial class AboutPage : ContentPage
    {
        public AboutPage()
        {
            InitializeComponent();

            versionLabel.Text = $"Version {AppInfo.Current.VersionString}";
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
    }
}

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
            // Wrapped in a NavigationPage so there is a second page to go to.
            // It also brings the phone's own back button with it, which is what
            // takes the user off word selection and back to the sentence. Both
            // pages set HasNavigationBar false: the camera fills the screen and
            // a title bar over it would be in the way.
            return new Window(new NavigationPage(new CameraScannerPage()))
            {
                Title = "Tankou",
            };
        }
    }
}

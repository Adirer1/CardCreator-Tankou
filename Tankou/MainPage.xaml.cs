

using Tankou.Core.Services;
using Tankou.Core.Models;
using Tankou.Services;

namespace Tankou
{
    public partial class MainPage : ContentPage
    {
        readonly IOcrService ocrService = new MlKitOcrService();
        public MainPage()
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
            cameraView.IsOn = true;
        }

        
        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            cameraView.IsOn = false;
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
            cameraView.IsOn = false;
            captureButton.IsVisible = false;
            discardButton.IsVisible = true;

            // A shutter flash: full white, then faded away over a moment.
            captureFlash.Opacity = 0.9;
            captureFlash.IsVisible = true;
            await captureFlash.FadeToAsync(0, 220, Easing.CubicOut);
            captureFlash.IsVisible = false;
        }

        void OnDiscardClicked(object? sender, EventArgs e)
        {
            cameraView.IsOn = true;
            discardButton.IsVisible = false;
            captureButton.IsVisible = true;
        }

        // The overlay already hands this to the main thread before calling it.
        void ShowCapturedText(string text)
        {
            capturedLabel.Text = text;
        }

        async Task ReadAndShowAsync(RgbaFrame frame)
        {
            OcrResultSentences result = await ocrService.ReadFrameAsync(frame);
            MainThread.BeginInvokeOnMainThread(() => boxOverlay.ShowSentences(result));
        }
    }
}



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
        async Task ReadAndShowAsync(RgbaFrame frame)
        {
            OcrResultSentences result = await ocrService.ReadFrameAsync(frame);
            MainThread.BeginInvokeOnMainThread(() => boxOverlay.ShowSentences(result));
        }
    }
}

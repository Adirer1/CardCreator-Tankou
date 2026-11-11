using Android.Graphics;
using Android.Gms.Extensions;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Tankou.Core.Models;
using Xamarin.Google.MLKit.Vision.Common;
using Xamarin.Google.MLKit.Vision.Text;
using Xamarin.Google.MLKit.Vision.Text.Japanese;


namespace Tankou.Services
{
    public class MlKitOcrService
    {
        readonly ITextRecognizer recognizer =
            TextRecognition.GetClient(new JapaneseTextRecognizerOptions.Builder().Build());

        Bitmap? bitmap;

        public async Task ReadFrameAsync(RgbaFrame frame)
        {
            var timer = Stopwatch.StartNew();// for testing
            InputImage image = InputImage.FromBitmap(ToBitmap(frame), 0);
            Text result = await recognizer.Process(image).AsAsync<Text>();
            Debug.WriteLine($"[Tankou] read in {timer.ElapsedMilliseconds} ms: {result.GetText()}"); // for testing
        }

        Bitmap ToBitmap(RgbaFrame frame)
        {
            if (bitmap == null || bitmap.Width != frame.Width || bitmap.Height != frame.Height)
            {
                bitmap?.Recycle();
                bitmap = Bitmap.CreateBitmap(frame.Width, frame.Height, Bitmap.Config.Argb8888!);
                if (bitmap.RowBytes != frame.Width * 4)   
                {
                    int rowBytes = bitmap.RowBytes;
                    bitmap.Recycle();
                    bitmap = null;
                    throw new InvalidOperationException
                        ($"[Tankou] bitmap rows are padded: {rowBytes} bytes per row");
                }
            }
            IntPtr pixels = bitmap.LockPixels();
            try
            {
                Marshal.Copy(frame.Pixels, 0, pixels, frame.Pixels.Length);
            }
            finally
            {
                bitmap.UnlockPixels();
            }
            return bitmap;
        }
    }
}
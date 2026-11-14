using Android.Graphics;
using Android.Gms.Extensions;
using System.Text;
using System.Runtime.InteropServices;
using Tankou.Core.Models;
using Tankou.Core.Services;
using Xamarin.Google.MLKit.Vision.Common;
using Xamarin.Google.MLKit.Vision.Text;
using Xamarin.Google.MLKit.Vision.Text.Japanese;


namespace Tankou.Services
{
    public class MlKitOcrService : IOcrService
    {
        readonly ITextRecognizer recognizer =
            TextRecognition.GetClient(new JapaneseTextRecognizerOptions.Builder().Build());

        Bitmap? bitmap;

        public async Task<OcrResultSentences> ReadFrameAsync(RgbaFrame frame)
        {
            InputImage image = InputImage.FromBitmap(ToBitmap(frame), 0);
            Text result = await recognizer.Process(image).AsAsync<Text>();

            List<DetectedSentence> sentences = new List<DetectedSentence>();

            foreach (Text.TextBlock block in result.TextBlocks)
            {
                StringBuilder text = new StringBuilder();
                Android.Graphics.Rect? bounds = null;

                foreach (Text.Line line in block.Lines)
                {
                    if (line.BoundingBox == null)
                    {
                        continue;
                    }

                    text.Append(line.Text);

                    if (bounds == null)
                    {
                        bounds = new Android.Graphics.Rect(line.BoundingBox);
                    }
                    else
                    {
                        bounds.Union(line.BoundingBox);
                    }

                    if (EndsSentence(line.Text))
                    {
                        sentences.Add(new DetectedSentence(text.ToString(),
                            ToNormalized(bounds, frame.Width, frame.Height)));
                        text.Clear();
                        bounds = null;
                    }
                }

                if (bounds != null)
                {
                    sentences.Add(new DetectedSentence(text.ToString(),
                        ToNormalized(bounds, frame.Width, frame.Height)));
                }
            }

            return new OcrResultSentences(sentences, frame.Width, frame.Height);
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
        static NormalizedRectangle ToNormalized(Android.Graphics.Rect box, int frameWidth, int frameHeight)
        {
            return new NormalizedRectangle(
                (float)box.Left / frameWidth,
                (float)box.Top / frameHeight,
                (float)box.Width() / frameWidth,
                (float)box.Height() / frameHeight);
        }

        static bool EndsSentence(string line)
        {
            if (line.Length == 0)
            {
                return false;
            }
            char last = line[line.Length - 1];
            return last is '。' or '．' or '！' or '？' or '!' or '?';
        }
    }
}
using Android.Graphics;
using Android.Gms.Extensions;
using System.Text;
using System.Runtime.InteropServices;
using Tankou.Core.Models;
using Tankou.Core.Services;
using Xamarin.Google.MLKit.Vision.Common;
using Xamarin.Google.MLKit.Vision.Text;
using Xamarin.Google.MLKit.Vision.Text.Japanese;
using PointF = System.Drawing.PointF;



namespace Tankou.Services
{
    public class MlKitOcrService : IOcrService
    {
        readonly record struct ReadLine(string Text, TextBox Box);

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
                List<TextBox> boxes = new List<TextBox>();

                // A block can hold several columns, the lines are put
                // into reading order here.
                List<ReadLine> readLines = new List<ReadLine>();
                foreach (Text.Line line in block.Lines)
                {
                    TextBox? lineBox = ToTextBox(line);
                    if (lineBox == null)
                    {
                        continue;
                    }
                    readLines.Add(new ReadLine(line.Text, lineBox));
                }
                if (readLines.Count == 0)
                {
                    continue;
                }

                List<TextBox> blockBoxes = new List<TextBox>();
                foreach (ReadLine readLine in readLines)
                {
                    blockBoxes.Add(readLine.Box);
                }
                bool horizontal = ReadingOrder.IsHorizontal(blockBoxes);
                readLines.Sort((a, b) => ReadingOrder.Compare(a.Box, b.Box, horizontal));

                foreach (ReadLine readLine in readLines)
                {
                    TextBox box = readLine.Box;
                    if (text.Length > 0)
                    {
                        text.Append(' ');
                    }
                    text.Append(readLine.Text);
                    boxes.Add(box);

                    if (EndsSentence(readLine.Text))
                    {
                        sentences.Add(new DetectedSentence(text.ToString(),
                           boxes));
                        text.Clear();
                        boxes = new List<TextBox>();
                    }
                }

                if (boxes.Count > 0)
                {
                    sentences.Add(new DetectedSentence(text.ToString(),
                        boxes));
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
        
        static TextBox? ToTextBox(Text.Line line)
        {
            Android.Graphics.Point[]? cornerPoints = line.GetCornerPoints();
            if (cornerPoints == null)
            {
                return null;
            }
            if (cornerPoints.Length != 4)
            {
                return null;
            }

            PointF pOne = new PointF(cornerPoints[0].X, cornerPoints[0].Y);
            PointF pTwo = new PointF(cornerPoints[1].X, cornerPoints[1].Y);
            PointF pThree = new PointF(cornerPoints[2].X, cornerPoints[2].Y);
            PointF pFour = new PointF(cornerPoints[3].X, cornerPoints[3].Y);
            return TextBox.CreateBox(pOne, pTwo, pThree, pFour, line.Angle);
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
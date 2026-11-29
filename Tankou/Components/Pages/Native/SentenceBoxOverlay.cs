
using DrawnUi.Draw;
using SkiaSharp;
using Tankou.Core.Models;

namespace Tankou.Components.Pages.Native
{
    public class SentenceBoxOverlay : SkiaControl
    {
        IReadOnlyList<DetectedSentence> sentences = Array.Empty<DetectedSentence>();
        int frameWidth;
        int frameHeight;
        readonly SKPathBuilder pathBuilder = new SKPathBuilder();

        readonly SKPaint boxPaint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 4,
            Color = SKColors.Lime,
            IsAntialias = true
        };

        public void ShowSentences(OcrResultSentences result)
        {
            sentences = result.Sentences;
            frameWidth = result.FrameWidth;
            frameHeight = result.FrameHeight;
            Update();
        }

        protected override void Paint(DrawingContext ctx)
        {
            base.Paint(ctx);

            if (sentences.Count == 0 || frameWidth == 0 || frameHeight == 0)
            {
                return;
            }

            SKRect dest = ctx.Destination;
            float scale = Math.Max(dest.Width / frameWidth, dest.Height / frameHeight);
            float left = dest.Left + (dest.Width - frameWidth * scale) / 2;
            float top = dest.Top + (dest.Height - frameHeight * scale) / 2;

            SKCanvas canvas = ctx.Context.Canvas;

            

            foreach (DetectedSentence sentence in sentences)
            {
                foreach (TextBox box in sentence.Boxes)
                {
                    pathBuilder.MoveTo(left + box[0].X * scale, top + box[0].Y * scale);
                    pathBuilder.LineTo(left + box[1].X * scale, top + box[1].Y * scale);
                    pathBuilder.LineTo(left + box[2].X * scale, top + box[2].Y * scale);
                    pathBuilder.LineTo(left + box[3].X * scale, top + box[3].Y * scale);
                    pathBuilder.Close();
                    using SKPath path = pathBuilder.Detach();
                    canvas.DrawPath(path, boxPaint);
                }
            }
        }
    }
}


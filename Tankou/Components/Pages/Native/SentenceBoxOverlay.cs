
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
                float drawnWidth = frameWidth * scale;
                float drawnHeight = frameHeight * scale;
                float left = dest.Left + (dest.Width - drawnWidth) / 2;
                float top = dest.Top + (dest.Height - drawnHeight) / 2;

                SKCanvas canvas = ctx.Context.Canvas;

                foreach (DetectedSentence sentence in sentences)
                {
                    NormalizedRectangle box = sentence.Box;
                    canvas.DrawRect(
                        left + box.X * drawnWidth,
                        top + box.Y * drawnHeight,
                        box.Width * drawnWidth,
                        box.Height * drawnHeight,
                        boxPaint);
                }
            }
        }
    }


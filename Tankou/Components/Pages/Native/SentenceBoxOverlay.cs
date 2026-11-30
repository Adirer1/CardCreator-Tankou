
using DrawnUi.Draw;
using MudBlazor.Extensions;
using SkiaSharp;
using Tankou.Core.Models;
using PointF = System.Drawing.PointF;

namespace Tankou.Components.Pages.Native
{
    public class SentenceBoxOverlay : SkiaControl
    {
        IReadOnlyList<DetectedSentence> sentences = Array.Empty<DetectedSentence>();
        List<DetectedSentence>? selectedSentences;
        int frameWidth;
        int frameHeight;
        readonly SKPathBuilder pathBuilder = new SKPathBuilder();

        readonly SKPaint dot = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            Color = SKColors.Purple,
            IsAntialias = true
        };

        //readonly SKPaint boxPaint = new SKPaint
        //{
        //    Style = SKPaintStyle.Stroke,
        //    StrokeWidth = 4,
        //    Color = SKColors.Lime,
        //    IsAntialias = true
        //};

        readonly SKPaint highlightPaint = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            Color = SKColors.LightBlue.WithAlpha(80),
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


            SKRect dest = ctx.Destination;
            
            float dotY = dest.Top + dest.Height * (6f / 16f);
            float dotRadius = Math.Min(dest.Width, dest.Height) / 14;
            SKCanvas canvas = ctx.Context.Canvas;

            dot.StrokeWidth = dotRadius / 20f;
            canvas.DrawCircle(dest.MidX, dotY, dotRadius, dot);//14 means the circle has the width of 1/7 of the smaller dimension


            if (sentences.Count == 0 || frameWidth == 0 || frameHeight == 0)
            {
                return;
            }

            float scale = Math.Max(dest.Width / frameWidth, dest.Height / frameHeight);
            float left = dest.Left + (dest.Width - frameWidth * scale) / 2;
            float top = dest.Top + (dest.Height - frameHeight * scale) / 2;

            // The boxes are in frame pixels and the dot is in screen coordinates,
            // so the dot is mapped back into frame space: the inverse of the
            // left + x * scale used when drawing.
            SKPoint dotInFrame = new SKPoint((dest.MidX - left) / scale, (dotY - top) / scale);

            // Selection square around the dot, twice the circle's width so the user
            // has some margin of error. dotRadius is a screen measurement, so it is
            // divided by the scale to reach the frame pixels the boxes live in.
            float selectorHalfWidth = dotRadius * 2f / scale;
            TextBox? selectorBox = TextBox.CreateBox(
                new PointF(dotInFrame.X - selectorHalfWidth, dotInFrame.Y - selectorHalfWidth),
                new PointF(dotInFrame.X + selectorHalfWidth, dotInFrame.Y - selectorHalfWidth),
                new PointF(dotInFrame.X + selectorHalfWidth, dotInFrame.Y + selectorHalfWidth),
                new PointF(dotInFrame.X - selectorHalfWidth, dotInFrame.Y + selectorHalfWidth),
                0f);
            if (selectorBox == null)
            {
                return;
            }

            if(selectedSentences == null)
            {
                selectedSentences = new List<DetectedSentence>();
            } 
            else selectedSentences.Clear();

            foreach (DetectedSentence sentence in sentences)
            {
                foreach (TextBox box in sentence.Boxes)
                {
                    //pathBuilder.MoveTo(left + box[0].X * scale, top + box[0].Y * scale);
                    //pathBuilder.LineTo(left + box[1].X * scale, top + box[1].Y * scale);
                    //pathBuilder.LineTo(left + box[2].X * scale, top + box[2].Y * scale);
                    //pathBuilder.LineTo(left + box[3].X * scale, top + box[3].Y * scale);
                    //pathBuilder.Close();
                    //using SKPath path = pathBuilder.Detach();
                    //canvas.DrawPath(path, boxPaint);

                    if(selectorBox.AreTouching(box,0))
                    {

                        selectedSentences.Add(sentence);
                        break;
                    }
                }
            }

            if(selectedSentences.Count == 0) return;

            foreach (DetectedSentence selectedSentence in selectedSentences)
            {
                foreach (TextBox selectedBox in selectedSentence.Boxes)
                {
                    pathBuilder.MoveTo(left + selectedBox[0].X * scale, top + selectedBox[0].Y * scale);
                    pathBuilder.LineTo(left + selectedBox[1].X * scale, top + selectedBox[1].Y * scale);
                    pathBuilder.LineTo(left + selectedBox[2].X * scale, top + selectedBox[2].Y * scale);
                    pathBuilder.LineTo(left + selectedBox[3].X * scale, top + selectedBox[3].Y * scale);
                    pathBuilder.Close();
                    using SKPath path = pathBuilder.Detach();
                    canvas.DrawPath(path, highlightPaint);
                }
            }

            if (selectedSentences[0].Boxes[0].IsHorizontal)
            {
                selectedSentences.Sort(CompareHorizontal);
            }
            else selectedSentences.Sort(CompareVertical);
        }

        // Vertical Japanese reads top to bottom within a column and right to
        // left across columns, so x is reversed while y is not.
        static int CompareVertical(DetectedSentence a, DetectedSentence b)
        {
            float margin = (a.Boxes[0].LengthAcross + b.Boxes[0].LengthAcross) / 2f;
            float xDifference = MathF.Abs(a.Boxes[0].Center.X - b.Boxes[0].Center.X);
            if (xDifference < margin)
            {
                return a.Boxes[0].Center.Y.CompareTo(b.Boxes[0].Center.Y);
            }

            return b.Boxes[0].Center.X.CompareTo(a.Boxes[0].Center.X);
        }
        static int CompareHorizontal(DetectedSentence a, DetectedSentence b)
        {
            float margin = (a.Boxes[0].LengthAcross + b.Boxes[0].LengthAcross) / 2f;
            float yDifference = MathF.Abs(a.Boxes[0].Center.Y - b.Boxes[0].Center.Y);
            if (yDifference < margin)
            {
                return a.Boxes[0].Center.X.CompareTo(b.Boxes[0].Center.X);
            }    

            return a.Boxes[0].Center.Y.CompareTo(b.Boxes[0].Center.Y);
        }


    }
}


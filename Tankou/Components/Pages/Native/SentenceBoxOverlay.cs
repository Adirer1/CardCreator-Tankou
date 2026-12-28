
using DrawnUi.Draw;
using SkiaSharp;
using System.Text;
using Tankou.Core.Models;
using Tankou.Core.Services;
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
        readonly RecentSentencesRingBuffer recentSentences = new RecentSentencesRingBuffer();
       
        public string[] RecentSentences()
        {
            return recentSentences.ToArray();
        }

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

        // Called with the selected text whenever it changes. CameraScannerPage assigns
        // its own method here, the same way it assigns ScannerCamera.OCR.
        public Action<string>? SelectedTextChanged { get; set; }

        readonly StringBuilder textBuilder = new StringBuilder();
        string selectedText = string.Empty;

        // OCR gives a slightly different reading each time, so text is only
        // shown once two readings in a row agree on it. candidateText holds
        // the reading that is waiting for a second opinion, and isNewResult
        // marks the one paint that follows a fresh OCR result - Paint runs far
        // more often than results arrive, so counting paints would let the
        // same reading agree with itself.
        string candidateText = string.Empty;
        bool isNewResult;

        // Where the ring sits, as fractions of the frame it is drawn in. They
        // are published because the page puts the caption underneath it, and a
        // fraction holds in pixels here and in device independent units there.
        public const double RingCentreFraction = 6.0 / 16.0;
        public const double RingRadiusFraction = 1.0 / 14.0;

        // How far down the frame the ring reaches, in whatever units width and
        // height are given in.
        public static double RingBottom(double width, double height)
        {
            return height * RingCentreFraction
                + Math.Min(width, height) * RingRadiusFraction;
        }

        // The ring is the aiming indicator, so it belongs to the live feed only.
        // Once a frame is frozen there is nothing left to aim at.
        bool showRing = true;
        public bool ShowRing
        {
            get { return showRing; }
            set
            {
                if (showRing == value)
                {
                    return;
                }

                showRing = value;
                Update();
            }
        }

        public void ShowSentences(OcrResultSentences result)
        {
            sentences = result.Sentences;
            frameWidth = result.FrameWidth;
            frameHeight = result.FrameHeight;
            isNewResult = true;
            Update();
        }

        // Discarding a frame throws away what was read with it. Without this the
        // agreement check would keep the old text as the last thing it agreed on,
        // so pointing at the very same sentence again would report no change and
        // the caption would stay empty.
        public void Reset()
        {
            sentences = Array.Empty<DetectedSentence>();
            selectedText = string.Empty;
            candidateText = string.Empty;
            isNewResult = false;
            recentSentences.Clear();
            Update();
        }

        protected override void Paint(DrawingContext ctx)
        {
            base.Paint(ctx);

            textBuilder.Clear();

            SKRect dest = ctx.Destination;

            float dotY = dest.Top + dest.Height * (float)RingCentreFraction;
            float dotRadius = Math.Min(dest.Width, dest.Height) * (float)RingRadiusFraction;
            SKCanvas canvas = ctx.Context.Canvas;

            if (showRing)
            {
                dot.StrokeWidth = dotRadius / 20f;
                //14 means the circle has the width of 1/7 of the smaller dimension
                canvas.DrawCircle(dest.MidX, dotY, dotRadius, dot);
            }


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

            if (selectedSentences == null)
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

                    if (selectorBox.AreTouching(box, 0))
                    {

                        selectedSentences.Add(sentence);
                        break;
                    }
                }
            }

            if (selectedSentences.Count > 0)
            {


                // The direction comes from the longest selected box, not the
                // first one. OCR occasionally returns a small misread fragment
                // whose angle is meaningless, and a short box's direction is
                // unreliable anyway: elongation is what makes it certain.
                TextBox longestBox = selectedSentences[0].Boxes[0];
                foreach (DetectedSentence selectedSentence in selectedSentences)
                {
                    foreach (TextBox selectedBox in selectedSentence.Boxes)
                    {
                        if (selectedBox.LengthAlong > longestBox.LengthAlong)
                        {
                            longestBox = selectedBox;
                        }
                    }
                }

                if (longestBox.IsHorizontal)
                {
                    selectedSentences.Sort(CompareHorizontal);
                }
                else selectedSentences.Sort(CompareVertical);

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
                    if (textBuilder.Length > 0)
                    {
                        textBuilder.Append(' ');
                    }
                    textBuilder.Append(selectedSentence.Text);
                }
            }
            if (isNewResult)
            {
                isNewResult = false;

                if (!textBuilder.Equals(selectedText.AsSpan()))
                {
                    if (textBuilder.Equals(candidateText.AsSpan()))
                    {
                        selectedText = candidateText;
                        MainThread.BeginInvokeOnMainThread(SendSelectedText);
                    }
                    else
                    {
                        candidateText = textBuilder.ToString();
                    }
                }
            }
        }


        void SendSelectedText()
        {
            recentSentences.Add(selectedText);
            SelectedTextChanged?.Invoke(selectedText);
        }

        // Each sentence is placed by its first box. The rule itself lives in
        // Core, because the OCR service needs the same one for the lines inside
        // a block.
        static int CompareVertical(DetectedSentence a, DetectedSentence b)
        {
            return ReadingOrder.Compare(a.Boxes[0], b.Boxes[0], false);
        }

        static int CompareHorizontal(DetectedSentence a, DetectedSentence b)
        {
            return ReadingOrder.Compare(a.Boxes[0], b.Boxes[0], true);
        }


    }
}


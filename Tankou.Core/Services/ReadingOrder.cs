using Tankou.Core.Models;

namespace Tankou.Core.Services
{

    public static class ReadingOrder
    {
        // Vertical Japanese reads top to bottom within a column and right to
        // left across columns, so only the x comparison is reversed.
        public static int Compare(TextBox a, TextBox b, bool horizontal)
        {
            // Half the across-length: big enough to absorb jitter between boxes
            // that really are in the same line or column, small enough not to
            // reach the neighbouring one, which sits about one across-length
            // away.
            float margin = (a.LengthAcross + b.LengthAcross) / 4f;

            if (horizontal)
            {
                if (MathF.Abs(a.Center.Y - b.Center.Y) < margin)
                {
                    return a.Center.X.CompareTo(b.Center.X);
                }
                return a.Center.Y.CompareTo(b.Center.Y);
            }

            if (MathF.Abs(a.Center.X - b.Center.X) < margin)
            {
                return a.Center.Y.CompareTo(b.Center.Y);
            }
            return b.Center.X.CompareTo(a.Center.X);
        }

        // The direction of the longest box, not the first: OCR returns small
        // misread fragments whose angle is meaningless, and a short box's
        // direction is unreliable anyway.
        public static bool IsHorizontal(IReadOnlyList<TextBox> boxes)
        {
            TextBox longest = boxes[0];
            for (int i = 1; i < boxes.Count; i++)
            {
                if (boxes[i].LengthAlong > longest.LengthAlong)
                {
                    longest = boxes[i];
                }
            }
            return longest.IsHorizontal;
        }
    }
}

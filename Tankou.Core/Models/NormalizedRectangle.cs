


    namespace Tankou.Core.Models
    {
        public readonly record struct NormalizedRectangle(float X, float Y, float Width, float Height) // X and Y are normalized coordinates (0.0 to 1.0) representing the top-left corner of the rectangle, Width and Height are also normalized (0.0 to 1.0) representing the size of the rectangle
        {
            public float Right { get => X + Width; }
            public float Bottom { get => Y + Height; }
        }
    }


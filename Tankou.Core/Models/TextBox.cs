using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using PointF = System.Drawing.PointF;

namespace Tankou.Core.Models
{
    public class TextBox
    {

       

        TextBox( PointF pOne, PointF pTwo, PointF pThree, PointF pFour, float angle)
        {
            vertices = new PointF[] { pOne, pTwo, pThree, pFour };
            normals = new PointF[4];
            myShadows = new Shadow[4];
            for (int i = 0; i < 4; i++)
            {// Calculate the normal unit vector for each edge of the box
                float tempX = (-1) * (vertices[(i + 1) % 4].Y - vertices[i].Y);
                float tempY = vertices[(i + 1) % 4].X - vertices[i].X;
                float length = MathF.Sqrt(tempX * tempX + tempY * tempY);
                normals[i].X = tempX / length;
                normals[i].Y = tempY / length;

                myShadows[i] = FindShadow(normals[i], this);
            }
            this.angle = angle;

            PointF top = new PointF(vertices[1].X - vertices[0].X, vertices[1].Y - vertices[0].Y);
            PointF bottom = new PointF(vertices[2].X - vertices[3].X, vertices[2].Y - vertices[3].Y);
            PointF left = new PointF(vertices[3].X - vertices[0].X, vertices[3].Y - vertices[0].Y);
            PointF right = new PointF(vertices[2].X - vertices[1].X, vertices[2].Y - vertices[1].Y);

            lengthAlong = (MathF.Sqrt(Dot(top, top)) + MathF.Sqrt(Dot(bottom, bottom))) / 2f;
            lengthAcross = (MathF.Sqrt(Dot(left, left)) + MathF.Sqrt(Dot(right, right))) / 2f;

        }
        readonly PointF[] vertices;
        readonly PointF[] normals;

        readonly Shadow[] myShadows;

        float angle;

        readonly float lengthAlong;

        public float LengthAlong
        {
            get 
            {
               return lengthAlong;
            }
        }

        readonly float lengthAcross;

        public float LengthAcross
        {
            get
            {
                return lengthAcross;
            }
        }

        public PointF this[int index]// get the vertex at the specified index (0-3)
        {
            get
            {
                return vertices[index];
            }
        }

        // The average of the four corners. For a parallelogram this is the
        // true centre, and it is the point the boxes are sorted by.
        public PointF Center
        {
            get
            {
                float x = 0f;
                float y = 0f;
                for (int i = 0; i < 4; i++)
                {
                    x += vertices[i].X;
                    y += vertices[i].Y;
                }
                return new PointF(x / 4f, y / 4f);
            }
        }

        public float Angle
        {
            get
            {
                return angle;
            }
        }

        // ML Kit's Angle is the direction the line runs, not the rotation of the
        // glyphs: measured on a vertical manga page every column came back at
        // 82-92 degrees while horizontal lines read near 0. Comparing the edge
        // lengths cannot answer this, because a line of text is longer along its
        // own reading direction whichever way that runs on screen.
        public bool IsHorizontal
        {
            get
            {
                float turn = MathF.Abs(angle);
                return turn < 45f || turn > 135f;
            }
        }

        public static TextBox? CreateBox(PointF pOne, PointF pTwo, PointF pThree, PointF pFour, float angle)
        {
            if (pOne == pTwo || pOne == pThree || pOne == pFour ||
                pTwo == pThree || pTwo == pFour || pThree == pFour)
            {
                return null;
            }
            else
            {
                return new TextBox(pOne, pTwo, pThree, pFour, angle);
            }
        }

        public bool AreTouching(TextBox other, float margin)
        {
            if (!CheckOverlap(other, margin) || !other.CheckOverlap(this, margin))
            {
                return false;
            }
            else
            {
                return true;
            }

        }
        private bool CheckOverlap(TextBox other, float margin)
        {
            Shadow shadowB;
            for(int i = 0; i < 4; i++)
            {

                shadowB = FindShadow(normals[i], other);
                if (!myShadows[i].Overlaps(shadowB, margin))
                {
                    return false;
                }

            }
            return true;
        }


        private Shadow FindShadow(PointF axis, TextBox box)
        {
            float current;
            float max = float.MinValue;
            float min = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                current = Dot(axis, box.vertices[i]);
                if (current < min)
                {
                    min = current;
                }
                if (current > max)
                {
                    max = current;
                }
            }
            return new Shadow(min, max);
        }

        private static float Dot(PointF a, PointF b)
        {
            return a.X * b.X + a.Y * b.Y;
        }
        readonly record struct Shadow(float min, float max)
        {
            public bool Overlaps(Shadow other, float margin)
            {
                return !(other.min > max + margin || other.max < min - margin);
            }
        }

    }
}

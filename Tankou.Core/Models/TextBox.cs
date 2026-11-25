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
            for(int i = 0; i < 4; i++)
            {// Calculate the normal unit vector for each edge of the box
                float tempX = (-1) * (vertices[(i + 1) % 4].Y - vertices[i].Y);
                float tempY = vertices[(i + 1) % 4].X - vertices[i].X;
                float length = MathF.Sqrt(tempX * tempX + tempY * tempY);
                normals[i].X = tempX / length;
                normals[i].Y = tempY / length;
            }
            this.angle = angle;
        }
        readonly PointF[] vertices;
        readonly PointF[] normals;

        float angle;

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
            Shadow shadowA, shadowB;
            foreach (PointF axis in normals)
            {
                shadowA = FindShadow(axis, this);
                shadowB = FindShadow(axis, other);
                if (!shadowA.Overlaps(shadowB, margin))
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

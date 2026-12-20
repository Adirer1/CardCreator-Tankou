using System;
using System.Collections.Generic;
using System.Text;

namespace Tankou.Core.Services
{
    public static class TextDistance
    {
        public static int Distance(string a, string b)
        {
            if (a == null || b == null)
            {
                return 0;
            }
            int[,] grid = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++)
            {
                grid[i, 0] = i;
            }
            for (int j = 0; j <= b.Length; j++)
            {
                grid[0, j] = j;
            }
            for (int i = 1; i <= a.Length; i++)
            {
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost;
                    if (a[i - 1] == b[j - 1])
                    {
                        cost = 0;
                    }
                    else
                    {
                        cost = 1;
                    }
                    grid[i, j] = Min(
                        grid[i - 1, j] + 1,
                        grid[i, j - 1] + 1,
                        grid[i - 1, j - 1] + cost
                    );
                }
            }
            return grid[a.Length, b.Length];
        }
        static int Min(int a, int b, int c)
        {
            return Math.Min(Math.Min(a, b), c);
        }
    }
}

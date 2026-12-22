using System;
using System.Collections.Generic;
using System.Text;
using Tankou.Core.Models;

namespace Tankou.Core.Services
{
    public static class TextDistance
    {
        public static int[,] BuildGrid(string a, string b) // Levenshtein distance algorithm
        {
            a ??= string.Empty;
            b ??= string.Empty;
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
            return grid;    
        }

        public static void CalculateDifferences(string captured, ref Reading reading)
        {
            int[,] grid = BuildGrid(captured, reading.text);
            reading.distanceToCurrentText = grid[grid.GetLength(0) - 1, grid.GetLength(1) - 1];
            reading.replacementTextsArray = BuildDifferenceArray(captured, reading.text, grid);

        }


        static int Min(int a, int b, int c)
        {
            return Math.Min(Math.Min(a, b), c);
        }

        public static string[] BuildDifferenceArray(string captured, string readingText, int[,] grid)
        {
            string[] array = new string[grid.GetLength(0) - 1];

            int i = captured.Length;
            int j = readingText.Length;
            string pending = string.Empty;
            while (i > 0 || j > 0)
            {
                int cost;
                if (i > 0 && j > 0 && captured[i - 1] == readingText[j - 1])
                {
                    cost = 0;
                }
                else
                {
                    cost = 1;
                }

                if (i > 0 && j > 0 && grid[i, j] == grid[i - 1, j - 1] + cost)
                {
                    array[i - 1] = readingText[j - 1] + pending;
                    pending = string.Empty;
                    i--;
                    j--;
                }
                else if (i > 0 && grid[i, j] == grid[i - 1, j] + 1)
                {
                    array[i - 1] = pending;
                    pending = string.Empty;
                    i--;
                }
                else
                {
                    pending = readingText[j - 1] + pending;
                    j--;
                }
            }

            if (pending.Length > 0 && array.Length > 0)
            {
                array[0] = pending + array[0];
            }

            return array;
        }


    }
}

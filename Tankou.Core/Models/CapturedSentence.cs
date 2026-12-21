using System;
using System.Collections.Generic;
using System.Text;
using Tankou.Core.Services;
using System.Linq;

namespace Tankou.Core.Models
{
    public sealed class CapturedSentence
    {
        List<string> orderedSentences;
        string currentText;
        readonly Stack<string> previousSentences;
        public CapturedSentence(string text, string[] buffer)
        {
            currentText = text;
            orderedSentences = SortSentences(buffer);
            previousSentences = new Stack<string>();
        }

        int DistanceToText(string reading)
        {
            return TextDistance.Distance(reading, currentText);
        }

        List<string> SortSentences(string[] sentences)
        {
            return sentences.OrderBy(DistanceToText).ToList();
        }
    }
}

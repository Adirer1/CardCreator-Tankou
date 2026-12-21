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
        readonly Stack<string> previousSentences;

        public string CurrentText { get; private set; }

        public CapturedSentence(string text, string[] buffer)
        {
            CurrentText = text;
            orderedSentences = SortSentences(buffer);
            previousSentences = new Stack<string>();
        }

        public void Undo()
        {
            if (previousSentences.Count > 0)
            {
                CurrentText = previousSentences.Pop();
                orderedSentences = SortSentences(orderedSentences);
            }
        }

        public void ApplyChange(string newText)
        {
            previousSentences.Push(CurrentText);
            CurrentText = newText;
            orderedSentences = SortSentences(orderedSentences);
        }


        int DistanceToText(string reading)
        {
            return TextDistance.Distance(reading, CurrentText);
        }

        List<string> SortSentences(IEnumerable<string> sentences)
        {
            return sentences.OrderBy(DistanceToText).ToList();
        }
    }
}

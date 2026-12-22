using System;
using System.Collections.Generic;
using System.Text;
using Tankou.Core.Services;
using System.Linq;

namespace Tankou.Core.Models
{
    public sealed class CapturedSentence
    {
        Reading[] orderedReadings;

        readonly Stack<string> previousSentences;

        public string CurrentText { get; private set; }

        public CapturedSentence(string text, string[] buffer)
        {
            orderedReadings = new Reading[buffer.Length];
            CurrentText = text;
            InsertReadings(buffer);
            CalculateAndSortReadings();
            previousSentences = new Stack<string>();
        }

        public void Undo()
        {
            if (previousSentences.Count > 0)
            {
                CurrentText = previousSentences.Pop();
                CalculateAndSortReadings();
            }
        }

        public void ReplaceCharacter(int index, string newCharacter)
        {
            if (index >= 0 && index < CurrentText.Length && newCharacter != null && newCharacter != CurrentText[index].ToString())
            {
                string newText = CurrentText.Substring(0, index) + newCharacter + CurrentText.Substring(index + 1);
                ApplyChange(newText);
            }
        }


        public void ApplyChange(string newText)
        {
            previousSentences.Push(CurrentText);
            CurrentText = newText;
            CalculateAndSortReadings();
        }


        void CalculateDistanceToText(ref Reading reading)
        {
            TextDistance.CalculateDifferences(CurrentText, ref reading);
        }

        void CalculateAndSortReadings()
        {

            for(int i = 0; i < orderedReadings.Length; i++)
            {
                CalculateDistanceToText(ref orderedReadings[i]);
            }
            orderedReadings = orderedReadings.OrderBy(r => r.distanceToCurrentText).ToArray();
        }
        void InsertReadings(string[] buffer)
        {
            for(int i = 0; i < buffer.Length; i++)
            {
                orderedReadings[i].text = buffer[i];
            }
        }

        public string[] AlternativesFor(int index)
        {
            if (index >= 0 && index < CurrentText.Length)
            {
                string currentCharacter = CurrentText[index].ToString();
                List<string> alternatives = new List<string>();

                string alternative;
                for (int i = 0; i < orderedReadings.Length; i++)
                {
                    alternative = orderedReadings[i].replacementTextsArray[index];
                    if (alternative != currentCharacter && alternative != "")
                    {
                        alternatives.Add(alternative);
                    }
                }
                return alternatives.Distinct().ToArray();
            }
            else return Array.Empty<string>();

        }
    }
}

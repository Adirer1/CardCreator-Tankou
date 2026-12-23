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

        public bool CanUndo => previousSentences.Count > 0;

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

        // fromReadings is how many of the returned suggestions the readings
        // produced. They come first, so anything at that index or past it came
        // from the confusables table alone. The caller needs the difference
        // because the two are different kinds of claim: a reading says the
        // camera saw this, the table only says these get mixed up in general.
        public string[] AlternativesFor(int index, out int fromReadings)
        {
            fromReadings = 0;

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

                // Counted after deduplicating the readings on their own, so the
                // count lines up with where the readings end in the result
                // rather than with how many were collected.
                List<string> distinct = alternatives.Distinct().ToList();
                fromReadings = distinct.Count;

                // Added after the readings, so the second Distinct keeps the
                // readings' positions and these land below them. One the
                // readings already offered is merged rather than repeated,
                // which promotes it to that reading's place and counts it as a
                // reading, since that is what it is.
                distinct.AddRange(Confusables.For(CurrentText[index]));

                return distinct.Distinct().ToArray();
            }
            else return Array.Empty<string>();

        }
    }
}

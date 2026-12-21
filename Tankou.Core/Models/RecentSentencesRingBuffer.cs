using System;
using System.Collections.Generic;
using System.Text;


namespace Tankou.Core.Models
{
    public sealed class RecentSentencesRingBuffer
    {
        const int Capacity = 50;

        private readonly CircularBuffer<string> buffer;

        public RecentSentencesRingBuffer()
        {
            buffer = new CircularBuffer<string>(Capacity);
        }

        public void Add(string sentence)
        {
            if(string.IsNullOrWhiteSpace(sentence))
            {
                return;
            }
            else buffer.Add(sentence);
        }

        public void Clear()
        {
            buffer.Clear();
        }

        public string[] ToArray()
        {
            return buffer.ToArray();
        }

    }
}

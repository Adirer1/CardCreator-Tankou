using System;
using System.Collections.Generic;
using System.Text;

namespace Tankou.Core.Models
{
    public class CircularBuffer<T>
    {

        private readonly Queue<T> queue;
        private readonly int size;

        public CircularBuffer(int Size)
        {
            size = Size;
            queue = new Queue<T>(Size);

        }
        public void Add(T obj)
        {
            if(queue.Count >= size)
            {
                queue.Dequeue();
            }
            queue.Enqueue(obj);
        }
        public void Clear()
        {
            queue.Clear();
        }
        public T[] ToArray()
        {
            return queue.ToArray();
        }
    }
}

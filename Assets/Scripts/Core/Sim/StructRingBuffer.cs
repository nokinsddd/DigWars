using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Кольцевой буфер структур без аллокаций в устойчивом режиме.
    /// Массив растёт только при переполнении.
    /// </summary>
    internal sealed class StructRingBuffer<T>
        where T : struct
    {
        private T[] _items;
        private int _head;
        private int _count;

        public int Count
        {
            get { return _count; }
        }

        public int Capacity
        {
            get { return _items.Length; }
        }

        public StructRingBuffer(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _items = new T[capacity];
        }

        public void Enqueue(in T item)
        {
            if (_count == _items.Length)
            {
                Grow();
            }

            int tail = _head + _count;
            if (tail >= _items.Length)
            {
                tail -= _items.Length;
            }

            _items[tail] = item;
            _count++;
        }

        public bool TryDequeue(out T item)
        {
            if (_count == 0)
            {
                item = default;
                return false;
            }

            item = _items[_head];
            _head++;
            if (_head == _items.Length)
            {
                _head = 0;
            }

            _count--;
            return true;
        }

        public void Clear()
        {
            _head = 0;
            _count = 0;
        }

        private void Grow()
        {
            var items = new T[_items.Length * 2];
            for (int i = 0; i < _count; i++)
            {
                int source = _head + i;
                if (source >= _items.Length)
                {
                    source -= _items.Length;
                }

                items[i] = _items[source];
            }

            _items = items;
            _head = 0;
        }
    }
}

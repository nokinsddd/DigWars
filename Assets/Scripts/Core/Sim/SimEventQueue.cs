using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Кольцевой буфер доменных событий. В устойчивом режиме не аллоцирует:
    /// массив растёт только при переполнении.
    /// </summary>
    public sealed class SimEventQueue : ISimEventSink
    {
        private SimEvent[] _events;
        private int _head;
        private int _count;

        public int Count
        {
            get { return _count; }
        }

        public int Capacity
        {
            get { return _events.Length; }
        }

        public SimEventQueue(int capacity = 256)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _events = new SimEvent[capacity];
        }

        public void Publish(in SimEvent simEvent)
        {
            if (_count == _events.Length)
            {
                Grow();
            }

            int tail = _head + _count;
            if (tail >= _events.Length)
            {
                tail -= _events.Length;
            }

            _events[tail] = simEvent;
            _count++;
        }

        public bool TryDequeue(out SimEvent simEvent)
        {
            if (_count == 0)
            {
                simEvent = default;
                return false;
            }

            simEvent = _events[_head];
            _head++;
            if (_head == _events.Length)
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
            var events = new SimEvent[_events.Length * 2];
            for (int i = 0; i < _count; i++)
            {
                int source = _head + i;
                if (source >= _events.Length)
                {
                    source -= _events.Length;
                }

                events[i] = _events[source];
            }

            _events = events;
            _head = 0;
        }
    }
}

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Кольцевой буфер доменных событий. В устойчивом режиме не аллоцирует:
    /// массив растёт только при переполнении.
    /// </summary>
    public sealed class SimEventQueue : ISimEventSink
    {
        private readonly StructRingBuffer<SimEvent> _buffer;

        public int Count
        {
            get { return _buffer.Count; }
        }

        public int Capacity
        {
            get { return _buffer.Capacity; }
        }

        public SimEventQueue(int capacity = 256)
        {
            _buffer = new StructRingBuffer<SimEvent>(capacity);
        }

        public void Publish(in SimEvent simEvent)
        {
            _buffer.Enqueue(simEvent);
        }

        public bool TryDequeue(out SimEvent simEvent)
        {
            return _buffer.TryDequeue(out simEvent);
        }

        public void Clear()
        {
            _buffer.Clear();
        }
    }
}

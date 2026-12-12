namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Очередь приказов. Заполняется вводом/сетью, разбирается серверной системой.
    /// </summary>
    public sealed class SimCommandQueue
    {
        private readonly StructRingBuffer<SimCommand> _buffer;

        public int Count
        {
            get { return _buffer.Count; }
        }

        public int Capacity
        {
            get { return _buffer.Capacity; }
        }

        public SimCommandQueue(int capacity = 256)
        {
            _buffer = new StructRingBuffer<SimCommand>(capacity);
        }

        public void Enqueue(in SimCommand command)
        {
            _buffer.Enqueue(command);
        }

        public bool TryDequeue(out SimCommand command)
        {
            return _buffer.TryDequeue(out command);
        }

        public void Clear()
        {
            _buffer.Clear();
        }
    }
}

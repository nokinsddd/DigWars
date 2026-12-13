using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Очередь отложенных приказов юнита. Приказы хранятся по слоту сущности
    /// и проверяются по поколению, поэтому удалённый юнит не оставляет очередь
    /// новому юниту в том же слоте.
    /// </summary>
    public sealed class UnitOrderQueue
    {
        public const int MaxOrdersPerUnit = 8;

        private UnitOrder[] _orders;
        private int[] _generations;
        private byte[] _counts;

        public UnitOrderQueue(int capacity = 1024)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _orders = new UnitOrder[capacity * MaxOrdersPerUnit];
            _generations = new int[capacity];
            _counts = new byte[capacity];
        }

        public int Count(EntityId id)
        {
            return IsCurrent(id) ? _counts[id.Index] : 0;
        }

        public bool TryEnqueue(EntityId id, in UnitOrder order)
        {
            if (!id.IsValid)
            {
                return false;
            }

            EnsureCapacity(id.Index + 1);
            if (_generations[id.Index] != id.Generation)
            {
                _generations[id.Index] = id.Generation;
                _counts[id.Index] = 0;
            }

            int count = _counts[id.Index];
            if (count >= MaxOrdersPerUnit)
            {
                return false;
            }

            _orders[id.Index * MaxOrdersPerUnit + count] = order;
            _counts[id.Index] = (byte)(count + 1);
            return true;
        }

        public bool TryDequeue(EntityId id, out UnitOrder order)
        {
            order = UnitOrder.None;
            if (!IsCurrent(id) || _counts[id.Index] == 0)
            {
                return false;
            }

            int baseIndex = id.Index * MaxOrdersPerUnit;
            int count = _counts[id.Index];
            order = _orders[baseIndex];
            for (int i = 1; i < count; i++)
            {
                _orders[baseIndex + i - 1] = _orders[baseIndex + i];
            }

            _orders[baseIndex + count - 1] = UnitOrder.None;
            _counts[id.Index] = (byte)(count - 1);
            return true;
        }

        public void Clear(EntityId id)
        {
            if (!IsCurrent(id))
            {
                return;
            }

            int baseIndex = id.Index * MaxOrdersPerUnit;
            int count = _counts[id.Index];
            for (int i = 0; i < count; i++)
            {
                _orders[baseIndex + i] = UnitOrder.None;
            }

            _counts[id.Index] = 0;
        }

        private bool IsCurrent(EntityId id)
        {
            return id.IsValid
                && id.Index < _generations.Length
                && _generations[id.Index] == id.Generation;
        }

        private void EnsureCapacity(int required)
        {
            if (required <= _generations.Length)
            {
                return;
            }

            int capacity = _generations.Length;
            while (capacity < required)
            {
                capacity *= 2;
            }

            Array.Resize(ref _generations, capacity);
            Array.Resize(ref _counts, capacity);
            Array.Resize(ref _orders, capacity * MaxOrdersPerUnit);
        }
    }
}

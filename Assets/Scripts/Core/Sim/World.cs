using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Корень симуляции: номер тика, реестр сущностей и очередь доменных событий.
    /// Не знает о Unity; массивы растут только при исчерпании ёмкости.
    /// </summary>
    public sealed class World
    {
        private readonly SimEventQueue _events;
        private int[] _generations;
        private bool[] _alive;
        private int[] _freeIndices;
        private int _freeCount;
        private int _nextIndex;
        private int _entityCount;

        public int Tick { get; private set; }
        public int EntityCount
        {
            get { return _entityCount; }
        }

        public int EntityCapacity
        {
            get { return _generations.Length; }
        }

        public SimEventQueue Events
        {
            get { return _events; }
        }

        public World(int entityCapacity = 1024, int eventCapacity = 256)
        {
            if (entityCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(entityCapacity));
            }

            _generations = new int[entityCapacity];
            _alive = new bool[entityCapacity];
            _freeIndices = new int[entityCapacity];
            _events = new SimEventQueue(eventCapacity);
        }

        public EntityId CreateEntity()
        {
            int index;

            if (_freeCount > 0)
            {
                _freeCount--;
                index = _freeIndices[_freeCount];
            }
            else
            {
                if (_nextIndex == _generations.Length)
                {
                    Grow();
                }

                index = _nextIndex;
                _nextIndex++;
            }

            _alive[index] = true;
            _generations[index]++;
            _entityCount++;
            return new EntityId(index, _generations[index]);
        }

        public bool DestroyEntity(EntityId id)
        {
            if (!IsAlive(id))
            {
                return false;
            }

            _alive[id.Index] = false;
            _freeIndices[_freeCount] = id.Index;
            _freeCount++;
            _entityCount--;
            return true;
        }

        public bool IsAlive(EntityId id)
        {
            if (!id.IsValid || id.Index >= _nextIndex)
            {
                return false;
            }

            return _alive[id.Index] && _generations[id.Index] == id.Generation;
        }

        internal void AdvanceTick()
        {
            Tick++;
        }

        private void Grow()
        {
            int capacity = _generations.Length * 2;
            Array.Resize(ref _generations, capacity);
            Array.Resize(ref _alive, capacity);
            Array.Resize(ref _freeIndices, capacity);
        }
    }
}

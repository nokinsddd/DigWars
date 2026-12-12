using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Корень симуляции: номер тика, реестр сущностей, юниты и очередь доменных событий.
    /// Не знает о Unity; массивы растут только при исчерпании ёмкости.
    /// </summary>
    public sealed class World
    {
        private readonly SimEventQueue _events;
        private int[] _generations;
        private bool[] _alive;
        private int[] _freeIndices;
        private UnitState[] _units;
        private int[] _unitByEntity;
        private int _freeCount;
        private int _nextIndex;
        private int _entityCount;
        private int _unitCount;

        public int Tick { get; private set; }
        public int EntityCount
        {
            get { return _entityCount; }
        }

        public int EntityCapacity
        {
            get { return _generations.Length; }
        }

        public int UnitCount
        {
            get { return _unitCount; }
        }

        public int UnitCapacity
        {
            get { return _units.Length; }
        }

        public ReadOnlySpan<UnitState> Units
        {
            get { return new ReadOnlySpan<UnitState>(_units, 0, _unitCount); }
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
            _units = new UnitState[entityCapacity];
            _unitByEntity = new int[entityCapacity];
            _events = new SimEventQueue(eventCapacity);

            for (int i = 0; i < _unitByEntity.Length; i++)
            {
                _unitByEntity[i] = -1;
            }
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

        public EntityId CreateUnit(in UnitState state)
        {
            if (state.Type == UnitType.None)
            {
                throw new ArgumentException("Unit type must not be None.", nameof(state));
            }

            if (state.DefinitionIndex < 0)
            {
                throw new ArgumentException("Unit definition index must be non-negative.", nameof(state));
            }

            EntityId id = CreateEntity();

            if (_unitByEntity[id.Index] >= 0)
            {
                throw new InvalidOperationException($"Entity {id} already has a unit component.");
            }

            UnitState unit = state;
            unit.Id = id;
            _unitByEntity[id.Index] = _unitCount;
            _units[_unitCount] = unit;
            _unitCount++;
            return id;
        }

        public bool DestroyEntity(EntityId id)
        {
            if (!IsAlive(id))
            {
                return false;
            }

            if (TryGetUnitIndex(id, out int unitIndex))
            {
                RemoveUnitAt(unitIndex);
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

        public bool TryGetUnit(EntityId id, out UnitState unit)
        {
            if (!TryGetUnitIndex(id, out int unitIndex))
            {
                unit = default;
                return false;
            }

            unit = _units[unitIndex];
            return true;
        }

        public ref UnitState GetUnitRef(EntityId id)
        {
            if (!TryGetUnitIndex(id, out int unitIndex))
            {
                throw new ArgumentException($"Entity {id} is not a live unit.", nameof(id));
            }

            return ref _units[unitIndex];
        }

        public ref UnitState GetUnitAt(int unitIndex)
        {
            if ((uint)unitIndex >= (uint)_unitCount)
            {
                throw new ArgumentOutOfRangeException(nameof(unitIndex));
            }

            return ref _units[unitIndex];
        }

        internal void AdvanceTick()
        {
            Tick++;
        }

        private bool TryGetUnitIndex(EntityId id, out int unitIndex)
        {
            unitIndex = -1;

            if (!id.IsValid || id.Index >= _nextIndex)
            {
                return false;
            }

            int candidate = _unitByEntity[id.Index];
            if (candidate < 0
                || candidate >= _unitCount
                || _units[candidate].Id != id)
            {
                return false;
            }

            unitIndex = candidate;
            return true;
        }

        private void RemoveUnitAt(int unitIndex)
        {
            int lastIndex = _unitCount - 1;
            EntityId removed = _units[unitIndex].Id;

            if (unitIndex != lastIndex)
            {
                _units[unitIndex] = _units[lastIndex];
                _unitByEntity[_units[unitIndex].Id.Index] = unitIndex;
            }

            _units[lastIndex] = default;
            _unitByEntity[removed.Index] = -1;
            _unitCount--;
        }

        private void Grow()
        {
            int capacity = _generations.Length * 2;
            int previousCapacity = _generations.Length;
            Array.Resize(ref _generations, capacity);
            Array.Resize(ref _alive, capacity);
            Array.Resize(ref _freeIndices, capacity);
            Array.Resize(ref _units, capacity);
            Array.Resize(ref _unitByEntity, capacity);

            for (int i = previousCapacity; i < capacity; i++)
            {
                _unitByEntity[i] = -1;
            }
        }
    }
}

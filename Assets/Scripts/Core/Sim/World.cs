using System;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Корень симуляции: номер тика, реестр сущностей, юниты, здания,
    /// балансы игроков и очередь доменных событий.
    /// Не знает о Unity; массивы растут только при исчерпании ёмкости.
    public sealed class World
    {
        private const int MaxPlayers = 4;

        private readonly SimEventQueue _events;
        private readonly UnitOrderQueue _orders;
        private readonly PlayerModifiers _modifiers;
        private UnitOccupancy _occupancy;
        private PipeNetwork _pipes;
        private readonly int[] _gold = new int[MaxPlayers];
        private readonly int[] _metal = new int[MaxPlayers];
        private int[] _generations;
        private bool[] _alive;
        private int[] _freeIndices;
        private UnitState[] _units;
        private int[] _unitByEntity;
        private BuildingState[] _buildings;
        private int[] _buildingByEntity;
        private int _freeCount;
        private int _nextIndex;
        private int _entityCount;
        private int _unitCount;
        private int _buildingCount;
        private int _winnerPlayer = -1;

        public int Tick { get; private set; }

        public bool IsMatchOver
        {
            get { return _winnerPlayer >= 0; }
        }

        public int WinnerPlayer
        {
            get { return _winnerPlayer; }
        }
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

        public int BuildingCount
        {
            get { return _buildingCount; }
        }

        public int BuildingCapacity
        {
            get { return _buildings.Length; }
        }

        public ReadOnlySpan<BuildingState> Buildings
        {
            get { return new ReadOnlySpan<BuildingState>(_buildings, 0, _buildingCount); }
        }

        public SimEventQueue Events
        {
            get { return _events; }
        }

        public UnitOrderQueue Orders
        {
            get { return _orders; }
        }

        public PlayerModifiers Modifiers
        {
            get { return _modifiers; }
        }

        public UnitOccupancy Occupancy
        {
            get { return _occupancy; }
        }

        public void InitializeOccupancy(TerrainGrid grid)
        {
            _occupancy = new UnitOccupancy(
                grid ?? throw new ArgumentNullException(nameof(grid)));
        }

        public PipeNetwork Pipes
        {
            get { return _pipes; }
        }

        public void InitializePipes(TerrainGrid grid)
        {
            _pipes = new PipeNetwork(
                grid ?? throw new ArgumentNullException(nameof(grid)));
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
            _buildings = new BuildingState[entityCapacity];
            _buildingByEntity = new int[entityCapacity];
            _events = new SimEventQueue(eventCapacity);
            _orders = new UnitOrderQueue(entityCapacity);
            _modifiers = new PlayerModifiers();

            for (int i = 0; i < _unitByEntity.Length; i++)
            {
                _unitByEntity[i] = -1;
                _buildingByEntity[i] = -1;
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

        public EntityId CreateBuilding(in BuildingState state)
        {
            if (state.Type == BuildingType.None)
            {
                throw new ArgumentException("Building type must not be None.", nameof(state));
            }

            if (state.DefinitionIndex < 0)
            {
                throw new ArgumentException(
                    "Building definition index must be non-negative.",
                    nameof(state));
            }

            EntityId id = CreateEntity();

            if (_buildingByEntity[id.Index] >= 0)
            {
                throw new InvalidOperationException($"Entity {id} already has a building component.");
            }

            BuildingState building = state;
            building.Id = id;
            _buildingByEntity[id.Index] = _buildingCount;
            _buildings[_buildingCount] = building;
            _buildingCount++;
            return id;
        }

        public bool DestroyEntity(EntityId id)
        {
            if (!IsAlive(id))
            {
                return false;
            }

            _orders.Clear(id);

            if (TryGetUnitIndex(id, out int unitIndex))
            {
                RemoveUnitAt(unitIndex);
            }

            if (TryGetBuildingIndex(id, out int buildingIndex))
            {
                RemoveBuildingAt(buildingIndex);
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

        public bool TryGetBuilding(EntityId id, out BuildingState building)
        {
            if (!TryGetBuildingIndex(id, out int buildingIndex))
            {
                building = default;
                return false;
            }

            building = _buildings[buildingIndex];
            return true;
        }

        public ref BuildingState GetBuildingRef(EntityId id)
        {
            if (!TryGetBuildingIndex(id, out int buildingIndex))
            {
                throw new ArgumentException($"Entity {id} is not a live building.", nameof(id));
            }

            return ref _buildings[buildingIndex];
        }

        public ref BuildingState GetBuildingAt(int buildingIndex)
        {
            if ((uint)buildingIndex >= (uint)_buildingCount)
            {
                throw new ArgumentOutOfRangeException(nameof(buildingIndex));
            }

            return ref _buildings[buildingIndex];
        }

        public int GetResource(int player, ResourceType type)
        {
            ValidatePlayer(player);
            switch (type)
            {
                case ResourceType.Gold:
                    return _gold[player];
                case ResourceType.Metal:
                    return _metal[player];
                default:
                    return 0;
            }
        }

        public int CountUnits(int player)
        {
            ValidatePlayer(player);
            int count = 0;
            for (int i = 0; i < _unitCount; i++)
            {
                if (_units[i].OwnerPlayer == player && _units[i].IsAlive)
                {
                    count++;
                }
            }

            return count;
        }

        public int CountBuildings(int player)
        {
            ValidatePlayer(player);
            int count = 0;
            for (int i = 0; i < _buildingCount; i++)
            {
                if (_buildings[i].OwnerPlayer == player && _buildings[i].IsAlive)
                {
                    count++;
                }
            }

            return count;
        }

        public void EndMatch(int winnerPlayer)
        {
            ValidatePlayer(winnerPlayer);
            if (_winnerPlayer >= 0)
            {
                return;
            }

            _winnerPlayer = winnerPlayer;
        }

        public void AddResource(int player, ResourceType type, int amount)
        {
            ValidatePlayer(player);
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }
            switch (type)
            {
                case ResourceType.Gold:
                    _gold[player] += amount;
                    break;
                case ResourceType.Metal:
                    _metal[player] += amount;
                    break;
                default:
                    throw new ArgumentException("Resource type must be Gold or Metal.", nameof(type));
            }
        }

        public bool TrySpendResource(int player, ResourceType type, int amount)
        {
            ValidatePlayer(player);
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            int balance = GetResource(player, type);
            if (balance < amount)
            {
                return false;
            }

            switch (type)
            {
                case ResourceType.Gold:
                    _gold[player] -= amount;
                    return true;
                case ResourceType.Metal:
                    _metal[player] -= amount;
                    return true;
                default:
                    return false;
            }
        }

        private static void ValidatePlayer(int player)
        {
            if (player < 0 || player >= MaxPlayers)
            {
                throw new ArgumentOutOfRangeException(nameof(player));
            }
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

        private bool TryGetBuildingIndex(EntityId id, out int buildingIndex)
        {
            buildingIndex = -1;

            if (!id.IsValid || id.Index >= _nextIndex)
            {
                return false;
            }

            int candidate = _buildingByEntity[id.Index];
            if (candidate < 0
                || candidate >= _buildingCount
                || _buildings[candidate].Id != id)
            {
                return false;
            }

            buildingIndex = candidate;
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

        private void RemoveBuildingAt(int buildingIndex)
        {
            int lastIndex = _buildingCount - 1;
            EntityId removed = _buildings[buildingIndex].Id;

            if (buildingIndex != lastIndex)
            {
                _buildings[buildingIndex] = _buildings[lastIndex];
                _buildingByEntity[_buildings[buildingIndex].Id.Index] = buildingIndex;
            }

            _buildings[lastIndex] = default;
            _buildingByEntity[removed.Index] = -1;
            _buildingCount--;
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
            Array.Resize(ref _buildings, capacity);
            Array.Resize(ref _buildingByEntity, capacity);

            for (int i = previousCapacity; i < capacity; i++)
            {
                _unitByEntity[i] = -1;
                _buildingByEntity[i] = -1;
            }
        }
    }
}

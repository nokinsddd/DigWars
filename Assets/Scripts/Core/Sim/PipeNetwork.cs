using System;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Трубная сеть игрока. Трубы кладутся по пустым клеткам, соединяют базу
    /// и refinery; нефтеперерабатывающий завод работает только при связи с базой.
    public sealed class PipeNetwork
    {
        public const int PlaceGoldCost = 2;
        public const int PlaceMetalCost = 0;
        private const int PlayerCapacity = 4;

        private readonly TerrainGrid _grid;
        private readonly int[] _pipeOwner;
        private readonly int[] _buildingOwner;
        private readonly bool[] _anyBuilding;
        private readonly bool[] _networkBuilding;
        private readonly bool[] _connected;
        private readonly bool[] _visited;
        private readonly int[] _queue;
        private readonly int[] _pipeCountByPlayer = new int[PlayerCapacity];
        private int _version;

        public int Version
        {
            get { return _version; }
        }

        public int PipeCount
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _pipeCountByPlayer.Length; i++)
                {
                    total += _pipeCountByPlayer[i];
                }

                return total;
            }
        }

        public PipeNetwork(TerrainGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _pipeOwner = new int[grid.CellCount];
            _buildingOwner = new int[grid.CellCount];
            _anyBuilding = new bool[grid.CellCount];
            _networkBuilding = new bool[grid.CellCount];
            _connected = new bool[grid.CellCount];
            _visited = new bool[grid.CellCount];
            _queue = new int[grid.CellCount];

            for (int i = 0; i < _pipeOwner.Length; i++)
            {
                _pipeOwner[i] = -1;
                _buildingOwner[i] = -1;
            }
        }

        public int GetPipeCount(int player)
        {
            ValidatePlayer(player);
            return _pipeCountByPlayer[player];
        }

        public bool HasAnyPipe(int cellX, int cellY)
        {
            if (!_grid.InBounds(cellX, cellY))
            {
                return false;
            }

            return _pipeOwner[_grid.IndexOf(cellX, cellY)] >= 0;
        }

        public bool HasPipe(int player, int cellX, int cellY)
        {
            ValidatePlayer(player);
            if (!_grid.InBounds(cellX, cellY))
            {
                return false;
            }

            return _pipeOwner[_grid.IndexOf(cellX, cellY)] == player;
        }

        public bool HasNetworkBuilding(int player, int cellX, int cellY)
        {
            ValidatePlayer(player);
            if (!_grid.InBounds(cellX, cellY))
            {
                return false;
            }

            int cell = _grid.IndexOf(cellX, cellY);
            return _networkBuilding[cell] && _buildingOwner[cell] == player;
        }

        public bool IsConnected(int player, int cellX, int cellY)
        {
            ValidatePlayer(player);
            if (!_grid.InBounds(cellX, cellY))
            {
                return false;
            }

            int cell = _grid.IndexOf(cellX, cellY);
            if (!_connected[cell])
            {
                return false;
            }

            return _pipeOwner[cell] == player
                || (_networkBuilding[cell] && _buildingOwner[cell] == player);
        }

        public bool CanPlacePipe(
            World world,
            int player,
            int cellX,
            int cellY)
        {
            ValidatePlayer(player);
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (!_grid.InBounds(cellX, cellY)
                || !_grid.IsWalkable(cellX, cellY))
            {
                return false;
            }

            int cell = _grid.IndexOf(cellX, cellY);
            if (_pipeOwner[cell] >= 0 || _anyBuilding[cell])
            {
                return false;
            }

            ReadOnlySpan<BuildingState> buildings = world.Buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState building = buildings[i];
                if (building.IsAlive
                    && building.CellX == cellX
                    && building.CellY == cellY)
                {
                    return false;
                }
            }

            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                _grid.GetNeighbor(
                    cellX,
                    cellY,
                    direction,
                    out int neighborX,
                    out int neighborY);
                if (!_grid.InBounds(neighborX, neighborY))
                {
                    continue;
                }

                int neighbor = _grid.IndexOf(neighborX, neighborY);
                if (_pipeOwner[neighbor] == player
                    || (_networkBuilding[neighbor] && _buildingOwner[neighbor] == player))
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryPlacePipe(
            World world,
            int player,
            int cellX,
            int cellY)
        {
            if (!CanPlacePipe(world, player, cellX, cellY))
            {
                return false;
            }

            int goldCost = world.Modifiers.GetPipeCost(
                player,
                PlaceGoldCost);
            if (world.GetResource(player, ResourceType.Gold) < goldCost
                || world.GetResource(player, ResourceType.Metal) < PlaceMetalCost)
            {
                return false;
            }

            if (goldCost > 0)
            {
                world.TrySpendResource(player, ResourceType.Gold, goldCost);
            }

            int cell = _grid.IndexOf(cellX, cellY);
            _pipeOwner[cell] = player;
            _pipeCountByPlayer[player]++;
            _version++;
            return true;
        }

        public bool TryRemovePipe(int player, int cellX, int cellY)
        {
            ValidatePlayer(player);
            if (!_grid.InBounds(cellX, cellY))
            {
                return false;
            }

            int cell = _grid.IndexOf(cellX, cellY);
            if (_pipeOwner[cell] != player)
            {
                return false;
            }

            _pipeOwner[cell] = -1;
            _pipeCountByPlayer[player]--;
            _connected[cell] = false;
            _version++;
            return true;
        }

        public void Rebuild(
            World world,
            BuildingDefinitionCatalog buildingCatalog = null)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            Array.Clear(_anyBuilding, 0, _anyBuilding.Length);
            Array.Clear(_networkBuilding, 0, _networkBuilding.Length);
            for (int i = 0; i < _buildingOwner.Length; i++)
            {
                _buildingOwner[i] = -1;
            }

            ReadOnlySpan<BuildingState> buildings = world.Buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState building = buildings[i];
                if (!building.IsAlive
                    || !_grid.InBounds(building.CellX, building.CellY))
                {
                    continue;
                }

                BuildingDefinition definition = GetDefinition(
                    buildingCatalog,
                    building);
                bool isNetwork = building.Type == BuildingType.MainBase
                    || building.Type == BuildingType.Refinery
                    || building.Type == BuildingType.PumpStation;
                int footprintCount = definition != null
                    ? BuildingFootprint.GetCellCount(definition)
                    : 1;
                for (int footprintIndex = 0;
                    footprintIndex < footprintCount;
                    footprintIndex++)
                {
                    GetFootprintCell(
                        definition,
                        building,
                        footprintIndex,
                        out int footprintX,
                        out int footprintY);
                    if (!_grid.InBounds(footprintX, footprintY))
                    {
                        continue;
                    }

                    int cell = _grid.IndexOf(footprintX, footprintY);
                    _anyBuilding[cell] = true;
                    if (isNetwork)
                    {
                        _networkBuilding[cell] = true;
                        _buildingOwner[cell] = building.OwnerPlayer;
                    }
                }
            }

            Array.Clear(_connected, 0, _connected.Length);

            for (int player = 0; player < PlayerCapacity; player++)
            {
                Array.Clear(_visited, 0, _visited.Length);
                int head = 0;
                int tail = 0;

                for (int i = 0; i < buildings.Length; i++)
                {
                    BuildingState building = buildings[i];
                    if (!building.IsAlive
                        || building.OwnerPlayer != player
                        || building.Type != BuildingType.MainBase
                        || !_grid.InBounds(building.CellX, building.CellY))
                    {
                        continue;
                    }

                    BuildingDefinition definition = GetDefinition(
                        buildingCatalog,
                        building);
                    int footprintCount = definition != null
                        ? BuildingFootprint.GetCellCount(definition)
                        : 1;
                    for (int footprintIndex = 0;
                        footprintIndex < footprintCount;
                        footprintIndex++)
                    {
                        GetFootprintCell(
                            definition,
                            building,
                            footprintIndex,
                            out int footprintX,
                            out int footprintY);
                        if (!_grid.InBounds(footprintX, footprintY))
                        {
                            continue;
                        }

                        int cell = _grid.IndexOf(footprintX, footprintY);
                        if (_visited[cell])
                        {
                            continue;
                        }

                        _visited[cell] = true;
                        _connected[cell] = true;
                        _queue[tail++] = cell;
                    }
                }

                while (head < tail)
                {
                    int cell = _queue[head++];
                    int x = cell % _grid.Width;
                    int y = cell / _grid.Width;
                    for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
                    {
                        _grid.GetNeighbor(x, y, direction, out int nx, out int ny);
                        if (!_grid.InBounds(nx, ny))
                        {
                            continue;
                        }

                        int neighbor = _grid.IndexOf(nx, ny);
                        if (_visited[neighbor])
                        {
                            continue;
                        }

                        bool node = _pipeOwner[neighbor] == player
                            || (_networkBuilding[neighbor]
                                && _buildingOwner[neighbor] == player);
                        if (!node)
                        {
                            continue;
                        }

                        _visited[neighbor] = true;
                        _connected[neighbor] = true;
                        _queue[tail++] = neighbor;
                    }
                }
            }
        }

        private static BuildingDefinition GetDefinition(
            BuildingDefinitionCatalog catalog,
            BuildingState building)
        {
            if (catalog == null
                || (uint)building.DefinitionIndex >= (uint)catalog.Count)
            {
                return null;
            }

            return catalog.Get(building.DefinitionIndex);
        }

        private static void GetFootprintCell(
            BuildingDefinition definition,
            BuildingState building,
            int index,
            out int cellX,
            out int cellY)
        {
            if (definition == null)
            {
                cellX = building.CellX;
                cellY = building.CellY;
                return;
            }

            BuildingFootprint.GetCell(
                definition,
                building.CellX,
                building.CellY,
                index,
                out cellX,
                out cellY);
        }

        private static void ValidatePlayer(int player)
        {
            if (player < 0 || player >= PlayerCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(player));
            }
        }
    }
}

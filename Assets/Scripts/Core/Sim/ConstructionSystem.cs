using System;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Постановка зданий. Проверяет клетку, занятость и стоимость;
    /// прогресс строительства ведут рабочие через WorkerBuildSystem.
    public sealed class ConstructionSystem
    {
        private readonly TerrainGrid _grid;
        private readonly BuildingDefinitionCatalog _catalog;
        private readonly BuildingFactory _factory;

        public ConstructionSystem(
            TerrainGrid grid,
            BuildingDefinitionCatalog catalog,
            BuildingFactory factory)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public bool CanPlaceBuilding(
            World world,
            string definitionId,
            int player,
            int cellX,
            int cellY)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            int definitionIndex = _catalog.IndexOf(definitionId);
            if (definitionIndex < 0
                || !_grid.IsWalkable(cellX, cellY)
                || HasBuildingAt(world, cellX, cellY)
                || HasUnitAt(world, cellX, cellY)
                || (world.Pipes != null && world.Pipes.HasAnyPipe(cellX, cellY)))
            {
                return false;
            }

            BuildingDefinition definition = _catalog.Get(definitionIndex);
            return world.GetResource(player, ResourceType.Gold) >= definition.GoldCost
                && world.GetResource(player, ResourceType.Metal) >= definition.MetalCost;
        }

        public bool TryPlaceBuilding(
            World world,
            string definitionId,
            int player,
            int cellX,
            int cellY,
            out EntityId buildingId)
        {
            buildingId = EntityId.Invalid;

            if (!CanPlaceBuilding(world, definitionId, player, cellX, cellY))
            {
                return false;
            }

            int definitionIndex = _catalog.IndexOf(definitionId);
            BuildingDefinition definition = _catalog.Get(definitionIndex);
            if (!TrySpend(world, player, definition.GoldCost, definition.MetalCost))
            {
                return false;
            }

            buildingId = _factory.CreateBuilding(
                world,
                definitionId,
                player,
                cellX,
                cellY,
                definition.BuildSeconds <= 0f);
            return true;
        }

        private static bool HasBuildingAt(World world, int cellX, int cellY)
        {
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                if (building.CellX == cellX && building.CellY == cellY)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasUnitAt(World world, int cellX, int cellY)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].CellX == cellX && units[i].CellY == cellY)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TrySpend(World world, int player, int gold, int metal)
        {
            if (world.GetResource(player, ResourceType.Gold) < gold
                || world.GetResource(player, ResourceType.Metal) < metal)
            {
                return false;
            }

            if (gold > 0)
            {
                world.TrySpendResource(player, ResourceType.Gold, gold);
            }

            if (metal > 0)
            {
                world.TrySpendResource(player, ResourceType.Metal, metal);
            }

            return true;
        }
    }
}

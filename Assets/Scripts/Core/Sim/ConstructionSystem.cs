using System;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Постановка зданий и постепенное строительство.
    /// В текущем MVP строительство идёт по времени; рабочие-строители — следующий шаг.
    /// </summary>
    public sealed class ConstructionSystem : ISimSystem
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

        public bool TryPlaceBuilding(
            World world,
            string definitionId,
            int player,
            int cellX,
            int cellY,
            out EntityId buildingId)
        {
            buildingId = EntityId.Invalid;

            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            int definitionIndex = _catalog.IndexOf(definitionId);
            if (definitionIndex < 0
                || !_grid.IsWalkable(cellX, cellY)
                || HasBuildingAt(world, cellX, cellY)
                || HasUnitAt(world, cellX, cellY))
            {
                return false;
            }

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

        public void Tick(World world)
        {
            ReadOnlySpan<BuildingState> buildings = world.Buildings;

            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState snapshot = buildings[i];
                if (!snapshot.IsAlive || snapshot.IsConstructed)
                {
                    continue;
                }

                BuildingDefinition definition = _catalog.Get(snapshot.DefinitionIndex);
                ref BuildingState building = ref world.GetBuildingRef(snapshot.Id);

                if (definition.BuildSeconds <= 0f)
                {
                    building.IsConstructed = true;
                    building.ConstructionProgress = 1f;
                    continue;
                }

                building.ConstructionProgress += SimulationTime.TickSeconds
                    / definition.BuildSeconds;

                if (building.ConstructionProgress >= 1f)
                {
                    building.ConstructionProgress = 1f;
                    building.IsConstructed = true;
                }
            }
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

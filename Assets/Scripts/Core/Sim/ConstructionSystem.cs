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
            if (definitionIndex < 0)
            {
                return false;
            }

            BuildingDefinition definition = _catalog.Get(definitionIndex);
            int footprintCount = BuildingFootprint.GetCellCount(definition);
            for (int i = 0; i < footprintCount; i++)
            {
                BuildingFootprint.GetCell(
                    definition,
                    cellX,
                    cellY,
                    i,
                    out int footprintX,
                    out int footprintY);
                if (!_grid.IsWalkable(footprintX, footprintY)
                    || HasBuildingAt(world, footprintX, footprintY)
                    || HasUnitAt(world, footprintX, footprintY)
                    || (world.Pipes != null
                        && world.Pipes.HasAnyPipe(footprintX, footprintY)))
                {
                    return false;
                }
            }

            GetCosts(world, player, definition, out int goldCost, out int metalCost);
            return world.GetResource(player, ResourceType.Gold) >= goldCost
                && world.GetResource(player, ResourceType.Metal) >= metalCost;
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
            GetCosts(world, player, definition, out int goldCost, out int metalCost);
            if (!TrySpend(world, player, goldCost, metalCost))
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

        private bool HasBuildingAt(World world, int cellX, int cellY)
        {
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                if (!building.IsAlive)
                {
                    continue;
                }

                BuildingDefinition definition = _catalog.Get(building.DefinitionIndex);
                if (BuildingFootprint.ContainsCell(
                        definition,
                        building.CellX,
                        building.CellY,
                        cellX,
                        cellY))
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

        public const float DemolishRefundRate = 0.5f;

        public bool TryDemolishBuilding(
            World world,
            EntityId buildingId,
            int player,
            out int refundGold,
            out int refundMetal)
        {
            refundGold = 0;
            refundMetal = 0;
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (!world.TryGetBuilding(buildingId, out BuildingState building)
                || !building.IsAlive
                || building.OwnerPlayer != player
                || building.Type == BuildingType.MainBase
                || (uint)building.DefinitionIndex >= (uint)_catalog.Count)
            {
                return false;
            }

            BuildingDefinition definition = _catalog.Get(building.DefinitionIndex);
            refundGold = (int)Math.Round(
                definition.GoldCost * DemolishRefundRate);
            refundMetal = (int)Math.Round(
                definition.MetalCost * DemolishRefundRate);
            BuildingType type = building.Type;
            int cellX = building.CellX;
            int cellY = building.CellY;
            world.DestroyEntity(buildingId);
            if (refundGold > 0)
            {
                world.AddResource(player, ResourceType.Gold, refundGold);
            }

            if (refundMetal > 0)
            {
                world.AddResource(player, ResourceType.Metal, refundMetal);
            }

            world.Events.Publish(
                SimEvent.BuildingDestroyed(buildingId, type, cellX, cellY));
            return true;
        }

        private static void GetCosts(
            World world,
            int player,
            BuildingDefinition definition,
            out int gold,
            out int metal)
        {
            float multiplier = definition.Type == BuildingType.Refinery
                ? world.Modifiers.GetRefineryCostMultiplier(player)
                : 1f;
            gold = (int)Math.Round(definition.GoldCost * multiplier);
            metal = (int)Math.Round(definition.MetalCost * multiplier);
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

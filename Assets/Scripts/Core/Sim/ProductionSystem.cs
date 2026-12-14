using System;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Очередь производства юнитов в здании: главная база делает рабочих,
    /// казарма — пехоту. Стоимость списывается при постановке, юнит появляется по завершении.
    public sealed class ProductionSystem : ISimSystem
    {
        private const int MaxQueued = 5;

        private readonly TerrainGrid _grid;
        private readonly UnitDefinitionCatalog _units;
        private readonly UnitFactory _factory;
        private readonly int _unitCap;

        public ProductionSystem(
            TerrainGrid grid,
            UnitDefinitionCatalog units,
            UnitFactory factory,
            int unitCap = 100)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));

            if (unitCap <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(unitCap));
            }

            _unitCap = unitCap;
        }

        public int UnitCap
        {
            get { return _unitCap; }
        }

        public bool TryQueueWorker(
            World world,
            EntityId buildingId,
            int player,
            string unitDefinitionId)
        {
            return TryQueueUnit(world, buildingId, player, unitDefinitionId);
        }

        public bool TryQueueUnit(
            World world,
            EntityId buildingId,
            int player,
            string unitDefinitionId)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (!world.TryGetBuilding(buildingId, out BuildingState snapshot)
                || snapshot.OwnerPlayer != player
                || !buildingId.IsValid
                || !world.IsAlive(buildingId)
                || !snapshot.IsConstructed)
            {
                return false;
            }

            int unitIndex = _units.IndexOf(unitDefinitionId);
            if (unitIndex < 0)
            {
                return false;
            }

            UnitDefinition definition = _units.Get(unitIndex);
            if (!CanProduce(snapshot.Type, definition.Type))
            {
                return false;
            }

            int pending = CountPendingUnits(world, player);
            if (pending >= _unitCap)
            {
                return false;
            }

            ref BuildingState building = ref world.GetBuildingRef(buildingId);
            if (building.ProductionUnitDefinitionIndex >= 0
                && (building.ProductionUnitDefinitionIndex != unitIndex
                    || building.ProductionQueued >= MaxQueued))
            {
                return false;
            }

            if (!TrySpend(world, player, definition.GoldCost, definition.MetalCost))
            {
                return false;
            }

            if (building.ProductionUnitDefinitionIndex < 0)
            {
                building.ProductionUnitDefinitionIndex = unitIndex;
                building.ProductionProgress = 0f;
                building.ProductionQueued = 0;
            }
            else
            {
                building.ProductionQueued++;
            }

            return true;
        }

        public void Tick(World world)
        {
            ReadOnlySpan<BuildingState> buildings = world.Buildings;

            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState snapshot = buildings[i];
                if (!snapshot.IsAlive
                    || !snapshot.IsConstructed
                    || !snapshot.IsPowered
                    || snapshot.ProductionUnitDefinitionIndex < 0)
                {
                    continue;
                }

                if (world.CountUnits(snapshot.OwnerPlayer) >= _unitCap)
                {
                    continue;
                }

                UnitDefinition definition =
                    _units.Get(snapshot.ProductionUnitDefinitionIndex);
                ref BuildingState building = ref world.GetBuildingRef(snapshot.Id);

                if (definition.ProductionSeconds <= 0f)
                {
                    building.ProductionProgress = 1f;
                }
                else
                {
                    building.ProductionProgress += SimulationTime.TickSeconds
                        / definition.ProductionSeconds;
                }

                if (building.ProductionProgress < 1f)
                {
                    continue;
                }

                if (!TryFindSpawnCell(
                        world,
                        definition,
                        building,
                        out int cellX,
                        out int cellY))
                {
                    building.ProductionProgress = 1f;
                    continue;
                }

                EntityId unitId = _factory.CreateUnit(
                    world,
                    definition.Id,
                    building.OwnerPlayer,
                    cellX,
                    cellY);
                ref UnitState unit = ref world.GetUnitRef(unitId);
                unit.WorldX = _grid.CellToWorldX(cellX, cellY);
                unit.WorldZ = _grid.CellToWorldZ(cellX, cellY);
                if (world.Occupancy != null)
                {
                    world.Occupancy.Register(definition, cellX, cellY);
                }

                if (building.ProductionQueued > 0)
                {
                    building.ProductionQueued--;
                    building.ProductionProgress = 0f;
                }
                else
                {
                    building.ProductionUnitDefinitionIndex = -1;
                    building.ProductionProgress = 0f;
                }
            }
        }

        private static bool CanProduce(BuildingType buildingType, UnitType unitType)
        {
            return (buildingType == BuildingType.MainBase && unitType == UnitType.Worker)
                || (buildingType == BuildingType.Barracks
                    && (unitType == UnitType.Infantry
                        || unitType == UnitType.SteamLance
                        || unitType == UnitType.Shieldbearer
                        || unitType == UnitType.SteamRepeater
                        || unitType == UnitType.TunnelScout))
                || (buildingType == BuildingType.Hangar
                    && (unitType == UnitType.DrillingMachine
                        || unitType == UnitType.SteamWalker
                        || unitType == UnitType.SteamTank
                        || unitType == UnitType.SteamBorer
                        || unitType == UnitType.RivetCannon));
        }

        private int CountPendingUnits(World world, int player)
        {
            int pending = world.CountUnits(player);
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                if (building.OwnerPlayer == player
                    && building.ProductionUnitDefinitionIndex >= 0)
                {
                    pending += 1 + building.ProductionQueued;
                }
            }

            return pending;
        }

        private bool TryFindSpawnCell(
            World world,
            UnitDefinition definition,
            BuildingState building,
            out int cellX,
            out int cellY)
        {
            cellX = building.CellX;
            cellY = building.CellY;

            if (world.Occupancy != null)
            {
                if (building.HasRallyPoint
                    && world.Occupancy.FindNearestFreeCell(
                        definition,
                        building.RallyCellX,
                        building.RallyCellY,
                        6,
                        out cellX,
                        out cellY))
                {
                    return true;
                }

                if (world.Occupancy.FindNearestFreeCell(
                        definition,
                        building.CellX,
                        building.CellY,
                        5,
                        out cellX,
                        out cellY))
                {
                    return true;
                }

                return false;
            }

            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                _grid.GetNeighbor(
                    building.CellX,
                    building.CellY,
                    direction,
                    out int candidateX,
                    out int candidateY);
                if (_grid.IsWalkable(candidateX, candidateY))
                {
                    cellX = candidateX;
                    cellY = candidateY;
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

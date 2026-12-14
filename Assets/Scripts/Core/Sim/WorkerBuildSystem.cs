using System;
using System.Collections.Generic;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Рабочие-строители: идут к зданию, встают рядом и продвигают строительство.
    /// Прогресс идёт только от рабочих с приказом Build.
    public sealed class WorkerBuildSystem : ISimSystem
    {
        private readonly TerrainGrid _grid;
        private readonly TerrainPathfinder _pathfinder;
        private readonly UnitDefinitionCatalog _units;
        private readonly BuildingDefinitionCatalog _buildings;
        private readonly UnitPathStore _paths;
        private readonly List<TerrainPathStep> _pathBuffer = new List<TerrainPathStep>(64);

        public UnitPathStore Paths
        {
            get { return _paths; }
        }

        public WorkerBuildSystem(
            TerrainGrid grid,
            TerrainPathfinder pathfinder,
            UnitDefinitionCatalog units,
            BuildingDefinitionCatalog buildings,
            UnitPathStore paths = null)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            _paths = paths ?? new UnitPathStore();
        }

        public void Tick(World world)
        {
            ReadOnlySpan<UnitState> units = world.Units;

            for (int i = 0; i < units.Length; i++)
            {
                UnitState snapshot = units[i];
                if (!snapshot.IsAlive)
                {
                    continue;
                }

                if (snapshot.Order.Type != UnitOrderType.Build)
                {
                    if (snapshot.Activity == UnitActivity.MovingToBuild
                        || snapshot.Activity == UnitActivity.Building)
                    {
                        ref UnitState idle = ref world.GetUnitRef(snapshot.Id);
                        Cancel(ref idle, snapshot.Id);
                    }

                    continue;
                }

                if (!world.TryGetBuilding(snapshot.Order.Building, out BuildingState building)
                    || !building.IsAlive
                    || building.IsConstructed)
                {
                    if (!UnitOrderHelper.TryRestorePreviousOrder(
                            world,
                            _grid,
                            snapshot.Id))
                    {
                        ref UnitState idle = ref world.GetUnitRef(snapshot.Id);
                        Reset(ref idle, snapshot.Id);
                    }

                    continue;
                }

                BuildingDefinition buildingDefinition =
                    _buildings.Get(building.DefinitionIndex);
                if (BuildingFootprint.GetDistance(
                        buildingDefinition,
                        building.CellX,
                        building.CellY,
                        snapshot.CellX,
                        snapshot.CellY) <= 1)
                {
                    ref UnitState builder = ref world.GetUnitRef(snapshot.Id);
                    builder.Activity = UnitActivity.Building;
                    _paths.Clear(snapshot.Id);
                    AddProgress(world, ref builder, building);
                    continue;
                }

                List<TerrainPathStep> path = _paths.GetPath(snapshot.Id);
                bool needsPlan = snapshot.Activity != UnitActivity.MovingToBuild
                    || path.Count == 0
                    || snapshot.TargetCellX != building.CellX
                    || snapshot.TargetCellY != building.CellY;

                if (needsPlan && !TryPlanStand(world, snapshot.Id, building, path))
                {
                    ref UnitState blocked = ref world.GetUnitRef(snapshot.Id);
                    Reset(ref blocked, snapshot.Id);
                    continue;
                }

                AdvanceMovement(world, snapshot.Id, path, building);
            }
        }

        private bool TryPlanStand(
            World world,
            EntityId id,
            BuildingState building,
            List<TerrainPathStep> path)
        {
            ref UnitState unit = ref world.GetUnitRef(id);
            bool keepWorldPosition = unit.Activity != UnitActivity.Idle;
            UnitDefinition definition = _units.Get(unit.DefinitionIndex);
            bool[] blocked = world.Occupancy != null
                ? world.Occupancy.GetBlockedMask(definition.Size)
                : null;
            path.Clear();

            BuildingDefinition buildingDefinition =
                _buildings.Get(building.DefinitionIndex);
            int bestLength = int.MaxValue;
            int footprintCount = BuildingFootprint.GetCellCount(buildingDefinition);
            for (int footprintIndex = 0; footprintIndex < footprintCount; footprintIndex++)
            {
                BuildingFootprint.GetCell(
                    buildingDefinition,
                    building.CellX,
                    building.CellY,
                    footprintIndex,
                    out int footprintX,
                    out int footprintY);
                for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
                {
                    _grid.GetNeighbor(
                        footprintX,
                        footprintY,
                        direction,
                        out int standX,
                        out int standY);
                    if (!_grid.IsWalkable(standX, standY)
                        || BuildingFootprint.ContainsCell(
                            buildingDefinition,
                            building.CellX,
                            building.CellY,
                            standX,
                            standY))
                    {
                        continue;
                    }

                    if (!_pathfinder.FindPath(
                            unit.CellX,
                            unit.CellY,
                            standX,
                            standY,
                            _pathBuffer,
                            blocked))
                    {
                        continue;
                    }

                    if (_pathBuffer.Count >= bestLength)
                    {
                        continue;
                    }

                    bestLength = _pathBuffer.Count;
                    path.Clear();
                    path.AddRange(_pathBuffer);
                }
            }

            if (path.Count == 0)
            {
                return false;
            }

            unit.TargetCellX = building.CellX;
            unit.TargetCellY = building.CellY;
            unit.Activity = path.Count <= 1
                ? UnitActivity.Building
                : UnitActivity.MovingToBuild;
            UnitPathHelper.BeginPath(
                ref unit,
                _grid,
                path,
                keepWorldPosition);
            return true;
        }

        private void AdvanceMovement(
            World world,
            EntityId id,
            List<TerrainPathStep> path,
            BuildingState building)
        {
            ref UnitState unit = ref world.GetUnitRef(id);

            if (path.Count <= 1 || unit.PathIndex >= path.Count - 1)
            {
                unit.Activity = UnitActivity.Building;
                unit.MoveProgress = 0f;
                _paths.Clear(id);
                AddProgress(world, ref unit, building);
                return;
            }

            UnitDefinition definition = _units.Get(unit.DefinitionIndex);
            if (!UnitPathHelper.AdvanceAlongPath(
                    ref unit,
                    _grid,
                    path,
                    definition.MoveSpeedCellsPerSecond
                    * world.Modifiers.GetMoveSpeedMultiplier(
                        unit.OwnerPlayer,
                        definition.Type)))
            {
                return;
            }

            unit.MoveProgress = 0f;
            unit.Activity = UnitActivity.Building;
            _paths.Clear(id);
            AddProgress(world, ref unit, building);
        }

        private void AddProgress(
            World world,
            ref UnitState builder,
            BuildingState building)
        {
            UnitDefinition unitDefinition = _units.Get(builder.DefinitionIndex);
            if (unitDefinition.BuildPower <= 0f)
            {
                Reset(ref builder, builder.Id);
                return;
            }

            BuildingDefinition definition =
                _buildings.Get(building.DefinitionIndex);
            if (definition.BuildSeconds <= 0f)
            {
                Complete(world, building, ref builder);
                return;
            }

            float buildSeconds = definition.BuildSeconds;
            if (definition.Type == BuildingType.Refinery)
            {
                buildSeconds *= world.Modifiers.GetRefineryBuildTimeMultiplier(
                    builder.OwnerPlayer);
            }

            ref BuildingState buildingRef = ref world.GetBuildingRef(building.Id);
            buildingRef.ConstructionProgress += unitDefinition.BuildPower
                * world.Modifiers.GetBuildSpeedMultiplier(builder.OwnerPlayer)
                * SimulationTime.TickSeconds
                / buildSeconds;

            if (buildingRef.ConstructionProgress >= 1f)
            {
                buildingRef.ConstructionProgress = 1f;
                Complete(world, building, ref builder);
            }
        }

        private void Complete(
            World world,
            BuildingState building,
            ref UnitState builder)
        {
            ref BuildingState buildingRef = ref world.GetBuildingRef(building.Id);
            buildingRef.IsConstructed = true;
            buildingRef.ConstructionProgress = 1f;
            Reset(ref builder, builder.Id);
        }

        private static bool IsAdjacent(
            int unitX,
            int unitY,
            int buildingX,
            int buildingY)
        {
            return TerrainHex.Distance(unitX, unitY, buildingX, buildingY) <= 1;
        }

        private void Cancel(ref UnitState unit, EntityId id)
        {
            unit.Activity = UnitActivity.Idle;
            unit.PathIndex = 0;
            unit.MoveProgress = 0f;
            _paths.Clear(id);
            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, _paths.ReadOnlyPath(id));
        }

        private void Reset(ref UnitState unit, EntityId id)
        {
            unit.Activity = UnitActivity.Idle;
            unit.Order = UnitOrder.None;
            unit.PreviousOrder = UnitOrder.None;
            unit.PathIndex = 0;
            unit.MoveProgress = 0f;
            _paths.Clear(id);
            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, _paths.ReadOnlyPath(id));
        }
    }
}

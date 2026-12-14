using System;
using System.Collections.Generic;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Движение юнитов по приказу Move. Строит путь один раз на приказ,
    /// затем ведёт юнита по клеткам со скоростью из определения.
    public sealed class WorkerMovementSystem : ISimSystem
    {
        private readonly TerrainGrid _grid;
        private readonly TerrainPathfinder _pathfinder;
        private readonly UnitDefinitionCatalog _catalog;
        private readonly UnitPathStore _paths;

        public UnitPathStore Paths
        {
            get { return _paths; }
        }

        public WorkerMovementSystem(
            TerrainGrid grid,
            TerrainPathfinder pathfinder,
            UnitDefinitionCatalog catalog,
            UnitPathStore paths = null)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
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

                if (snapshot.Order.Type != UnitOrderType.Move)
                {
                    if (snapshot.Activity == UnitActivity.Moving)
                    {
                        ref UnitState idle = ref world.GetUnitRef(snapshot.Id);
                        Cancel(ref idle, snapshot.Id);
                    }

                    continue;
                }

                List<TerrainPathStep> path = _paths.GetPath(snapshot.Id);
                bool needsPlan = snapshot.Activity != UnitActivity.Moving
                    || snapshot.TargetCellX != snapshot.Order.CellX
                    || snapshot.TargetCellY != snapshot.Order.CellY
                    || path.Count == 0;

                if (needsPlan
                    && !TryPlan(world, snapshot.Id, snapshot.Order.CellX, snapshot.Order.CellY, path))
                {
                    continue;
                }

                Advance(world, snapshot.Id, path);
            }
        }

        private bool TryPlan(
            World world,
            EntityId id,
            int targetX,
            int targetY,
            List<TerrainPathStep> path)
        {
            ref UnitState unit = ref world.GetUnitRef(id);
            bool keepWorldPosition = unit.Activity != UnitActivity.Idle;
            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            int goalX = targetX;
            int goalY = targetY;

            if (world.Occupancy != null
                && !world.Occupancy.CanOccupyForUnit(
                    definition,
                    unit,
                    goalX,
                    goalY))
            {
                if (!world.Occupancy.FindNearestFreeCell(
                        definition,
                        goalX,
                        goalY,
                        5,
                        out goalX,
                        out goalY))
                {
                    Reset(ref unit, id);
                    return false;
                }
            }

            path.Clear();
            unit.TargetCellX = goalX;
            unit.TargetCellY = goalY;
            unit.DigCellX = -1;
            unit.DigCellY = -1;
            unit.DigProgress = 0f;
            unit.IsTunneling = false;

            bool[] blocked = world.Occupancy != null
                ? world.Occupancy.GetBlockedMask(definition.Size)
                : null;
            if (!_grid.InBounds(goalX, goalY)
                || !_grid.IsWalkable(goalX, goalY)
                || !_pathfinder.FindPath(
                    unit.CellX,
                    unit.CellY,
                    goalX,
                    goalY,
                    path,
                    blocked)
                || path.Count <= 1)
            {
                Reset(ref unit, id);
                return false;
            }

            unit.Activity = UnitActivity.Moving;
            UnitPathHelper.BeginPath(
                ref unit,
                _grid,
                path,
                keepWorldPosition);
            return true;
        }

        private void Advance(World world, EntityId id, List<TerrainPathStep> path)
        {
            ref UnitState unit = ref world.GetUnitRef(id);

            if (path.Count <= 1 || unit.PathIndex >= path.Count - 1)
            {
                Reset(ref unit, id);
                return;
            }

            int nextIndex = unit.PathIndex + 1;
            TerrainPathStep next = path[nextIndex];
            if (!_grid.IsWalkable(next.X, next.Y))
            {
                if (!TryPlan(world, id, unit.TargetCellX, unit.TargetCellY, path))
                {
                    return;
                }

                unit = ref world.GetUnitRef(id);
            }

            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            if (UnitPathHelper.AdvanceAlongPath(
                    ref unit,
                    _grid,
                    path,
                    definition.MoveSpeedCellsPerSecond
                    * world.Modifiers.GetMoveSpeedMultiplier(
                        unit.OwnerPlayer,
                        definition.Type)))
            {
                Reset(ref unit, id);
            }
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
            unit.IsTunneling = false;
            unit.DigCellX = -1;
            unit.DigCellY = -1;
            _paths.Clear(id);
            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, _paths.ReadOnlyPath(id));
        }
    }
}

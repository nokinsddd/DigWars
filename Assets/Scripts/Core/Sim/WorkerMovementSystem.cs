using System;
using System.Collections.Generic;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Движение юнитов по приказу Move. Строит путь один раз на приказ,
    /// затем ведёт юнита по клеткам со скоростью из определения.
    /// </summary>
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
            path.Clear();
            unit.TargetCellX = targetX;
            unit.TargetCellY = targetY;
            unit.DigCellX = -1;
            unit.DigCellY = -1;
            unit.PathIndex = 0;
            unit.MoveProgress = 0f;
            unit.DigProgress = 0f;
            unit.IsTunneling = false;

            if (!_grid.InBounds(targetX, targetY)
                || !_grid.IsWalkable(targetX, targetY)
                || !_pathfinder.FindPath(
                    unit.CellX,
                    unit.CellY,
                    targetX,
                    targetY,
                    path)
                || path.Count <= 1)
            {
                Reset(ref unit, id);
                return false;
            }

            unit.Activity = UnitActivity.Moving;
            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, path);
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
            unit.MoveProgress += definition.MoveSpeedCellsPerSecond
                * SimulationTime.TickSeconds;

            while (unit.MoveProgress >= 1f && unit.PathIndex < path.Count - 1)
            {
                unit.MoveProgress -= 1f;
                unit.PathIndex++;
                TerrainPathStep step = path[unit.PathIndex];
                unit.CellX = step.X;
                unit.CellY = step.Y;
            }

            if (unit.PathIndex >= path.Count - 1)
            {
                Reset(ref unit, id);
                return;
            }

            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, path);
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

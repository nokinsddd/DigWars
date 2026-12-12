using System;
using System.Collections.Generic;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Копание по приказу Dig: рабочий подходит к жиле, при необходимости
    /// прокладывает тоннель через грунт и выкапывает целевые клетки.
    /// </summary>
    public sealed class TerrainDigSystem : ISimSystem
    {
        private readonly TerrainGrid _grid;
        private readonly TerrainPathfinder _pathfinder;
        private readonly UnitDefinitionCatalog _catalog;
        private readonly UnitPathStore _paths;
        private readonly List<TerrainPathStep> _pathBuffer = new List<TerrainPathStep>(64);
        private readonly List<TerrainPathStep> _bestPath = new List<TerrainPathStep>(64);

        public UnitPathStore Paths
        {
            get { return _paths; }
        }

        public TerrainDigSystem(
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

                if (snapshot.Order.Type != UnitOrderType.Dig)
                {
                    if (snapshot.Activity == UnitActivity.MovingToDig
                        || snapshot.Activity == UnitActivity.Digging)
                    {
                        ref UnitState idle = ref world.GetUnitRef(snapshot.Id);
                        Reset(ref idle, snapshot.Id);
                    }

                    continue;
                }

                List<TerrainPathStep> path = _paths.GetPath(snapshot.Id);
                bool needsPlan = (snapshot.Activity != UnitActivity.MovingToDig
                        && snapshot.Activity != UnitActivity.Digging)
                    || snapshot.TargetCellX != snapshot.Order.CellX
                    || snapshot.TargetCellY != snapshot.Order.CellY
                    || path.Count == 0;

                if (needsPlan
                    && !TryPlanDig(world, snapshot.Id, snapshot.Order.CellX, snapshot.Order.CellY, path))
                {
                    continue;
                }

                if (world.GetUnitRef(snapshot.Id).Activity == UnitActivity.MovingToDig)
                {
                    AdvanceMovement(world, snapshot.Id, path);
                }

                if (world.GetUnitRef(snapshot.Id).Activity == UnitActivity.Digging)
                {
                    AdvanceDigging(world, snapshot.Id, path);
                }
            }
        }

        private bool TryPlanDig(
            World world,
            EntityId id,
            int targetX,
            int targetY,
            List<TerrainPathStep> path)
        {
            ref UnitState unit = ref world.GetUnitRef(id);
            path.Clear();

            if (!_grid.InBounds(targetX, targetY)
                || !_grid.IsDiggable(targetX, targetY))
            {
                Reset(ref unit, id);
                return false;
            }

            if (!TryFindDigStand(unit, targetX, targetY))
            {
                Reset(ref unit, id);
                return false;
            }

            path.AddRange(_bestPath);
            unit.TargetCellX = targetX;
            unit.TargetCellY = targetY;
            unit.DigCellX = targetX;
            unit.DigCellY = targetY;
            unit.PathIndex = 0;
            unit.MoveProgress = 0f;
            unit.DigProgress = 0f;
            unit.IsTunneling = false;
            unit.Activity = path.Count <= 1
                ? UnitActivity.Digging
                : UnitActivity.MovingToDig;
            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, path);
            return true;
        }

        private bool TryFindDigStand(UnitState unit, int targetX, int targetY)
        {
            _bestPath.Clear();
            int bestLength = int.MaxValue;

            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                _grid.GetNeighbor(targetX, targetY, direction, out int standX, out int standY);
                if (!_grid.IsWalkable(standX, standY))
                {
                    continue;
                }

                if (!_pathfinder.FindPath(
                        unit.CellX,
                        unit.CellY,
                        standX,
                        standY,
                        _pathBuffer))
                {
                    continue;
                }

                if (_pathBuffer.Count >= bestLength)
                {
                    continue;
                }

                bestLength = _pathBuffer.Count;
                _bestPath.Clear();
                _bestPath.AddRange(_pathBuffer);
            }

            if (bestLength != int.MaxValue)
            {
                return true;
            }

            if (!_pathfinder.FindPathAllowingDig(
                    unit.CellX,
                    unit.CellY,
                    targetX,
                    targetY,
                    _bestPath))
            {
                return false;
            }

            return _bestPath.Count > 0;
        }

        private void AdvanceMovement(World world, EntityId id, List<TerrainPathStep> path)
        {
            ref UnitState unit = ref world.GetUnitRef(id);

            if (path.Count <= 1 || unit.PathIndex >= path.Count - 1)
            {
                unit.Activity = UnitActivity.Digging;
                unit.MoveProgress = 0f;
                unit.DigProgress = 0f;
                unit.DigCellX = unit.TargetCellX;
                unit.DigCellY = unit.TargetCellY;
                UnitPathHelper.UpdateWorldPosition(ref unit, _grid, path);
                return;
            }

            int nextIndex = unit.PathIndex + 1;
            TerrainPathStep next = path[nextIndex];

            if (!_grid.IsWalkable(next.X, next.Y))
            {
                bool isFinalTarget = nextIndex == path.Count - 1;
                unit.DigCellX = next.X;
                unit.DigCellY = next.Y;
                unit.Activity = UnitActivity.Digging;
                unit.IsTunneling = !isFinalTarget;
                unit.DigProgress = 0f;
                unit.MoveProgress = 0f;
                return;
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
                unit.MoveProgress = 0f;
                unit.Activity = UnitActivity.Digging;
                unit.DigProgress = 0f;
                unit.DigCellX = unit.TargetCellX;
                unit.DigCellY = unit.TargetCellY;
            }

            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, path);
        }

        private void AdvanceDigging(World world, EntityId id, List<TerrainPathStep> path)
        {
            ref UnitState unit = ref world.GetUnitRef(id);
            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);

            if (definition.DigSeconds <= 0f)
            {
                Reset(ref unit, id);
                return;
            }

            unit.DigProgress += SimulationTime.TickSeconds / definition.DigSeconds;
            if (unit.DigProgress < 1f)
            {
                return;
            }

            unit.DigProgress = 0f;
            bool wasTunneling = unit.IsTunneling;
            unit.IsTunneling = false;
            int digX = unit.DigCellX;
            int digY = unit.DigCellY;

            if (_grid.TryDig(digX, digY, out TerrainCellType dugCell))
            {
                world.Events.Publish(SimEvent.CellDug(unit.Id, digX, digY, dugCell));
            }

            if (wasTunneling && unit.PathIndex + 1 < path.Count)
            {
                unit.PathIndex++;
                TerrainPathStep step = path[unit.PathIndex];
                unit.CellX = step.X;
                unit.CellY = step.Y;
                unit.MoveProgress = 0f;
                unit.Activity = UnitActivity.MovingToDig;
                unit.DigCellX = -1;
                unit.DigCellY = -1;
                UnitPathHelper.UpdateWorldPosition(ref unit, _grid, path);
                return;
            }

            Reset(ref unit, id);
        }

        private void Reset(ref UnitState unit, EntityId id)
        {
            unit.Activity = UnitActivity.Idle;
            unit.Order = UnitOrder.None;
            unit.PathIndex = 0;
            unit.MoveProgress = 0f;
            unit.DigProgress = 0f;
            unit.IsTunneling = false;
            unit.DigCellX = -1;
            unit.DigCellY = -1;
            _paths.Clear(id);
            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, _paths.ReadOnlyPath(id));
        }
    }
}

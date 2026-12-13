using System;
using System.Collections.Generic;
using PvpRts.Core.Economy;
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
        private readonly TerrainDigPlanner _planner;
        private readonly UnitDefinitionCatalog _catalog;
        private readonly ResourceYield _yield;
        private readonly UnitPathStore _paths;
        private readonly float[] _digProgressByCell;

        public UnitPathStore Paths
        {
            get { return _paths; }
        }

        public TerrainDigSystem(
            TerrainGrid grid,
            TerrainPathfinder pathfinder,
            UnitDefinitionCatalog catalog,
            ResourceYield resourceYield,
            UnitPathStore paths = null)
            : this(
                grid,
                new TerrainDigPlanner(
                    grid ?? throw new ArgumentNullException(nameof(grid)),
                    pathfinder ?? throw new ArgumentNullException(nameof(pathfinder))),
                catalog,
                resourceYield,
                paths)
        {
        }

        public TerrainDigSystem(
            TerrainGrid grid,
            TerrainDigPlanner planner,
            UnitDefinitionCatalog catalog,
            ResourceYield resourceYield,
            UnitPathStore paths = null)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _yield = resourceYield ?? throw new ArgumentNullException(nameof(resourceYield));
            _paths = paths ?? new UnitPathStore();
            _digProgressByCell = new float[grid.CellCount];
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
                        Cancel(ref idle, snapshot.Id);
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
                    AdvanceDigging(world, snapshot.Id);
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

            if (!_planner.TryPlan(unit, targetX, targetY, path))
            {
                Reset(ref unit, id);
                return false;
            }

            unit.TargetCellX = targetX;
            unit.TargetCellY = targetY;
            unit.DigCellX = targetX;
            unit.DigCellY = targetY;
            unit.DigTargetType = _grid.GetCell(targetX, targetY);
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

        private void AdvanceDigging(World world, EntityId id)
        {
            ref UnitState unit = ref world.GetUnitRef(id);
            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);

            if (definition.DigSeconds <= 0f)
            {
                Reset(ref unit, id);
                return;
            }

            int digX = unit.DigCellX;
            int digY = unit.DigCellY;
            if (!_grid.InBounds(digX, digY) || !_grid.IsDiggable(digX, digY))
            {
                Reset(ref unit, id);
                return;
            }

            TerrainCellType targetType = _grid.GetCell(digX, digY);
            ResourceType targetResource = _yield.GetResource(targetType);
            if (targetResource != ResourceType.None)
            {
                int yield = _yield.GetAmount(targetResource);
                if ((unit.CargoAmount > 0 && unit.CargoType != targetResource)
                    || unit.CargoAmount + yield > definition.CargoCapacity)
                {
                    Reset(ref unit, id);
                    return;
                }
            }

            int cell = _grid.IndexOf(digX, digY);
            int maxHealth = _grid.GetCellMaxHealth(digX, digY);
            float healthScale = maxHealth > 0
                ? TerrainCellHealth.Earth / (float)maxHealth
                : 1f;
            float progress = _digProgressByCell[cell]
                + SimulationTime.TickSeconds / definition.DigSeconds
                    * healthScale;
            unit.DigProgress = progress;
            int remainingHealth = (int)(maxHealth * (1f - progress) + 0.5f);
            _grid.SetCellHealth(digX, digY, remainingHealth);
            if (progress < 1f)
            {
                _digProgressByCell[cell] = progress;
                return;
            }

            _digProgressByCell[cell] = 0f;
            unit.DigProgress = 0f;
            _grid.SetCellHealth(digX, digY, 0);

            if (_grid.TryDig(digX, digY, out TerrainCellType dugCell))
            {
                ResourceType mined = _yield.GetResource(dugCell);
                if (mined != ResourceType.None)
                {
                    unit.CargoType = mined;
                    unit.CargoAmount += _yield.GetAmount(mined);
                }

                world.Events.Publish(SimEvent.CellDug(unit.Id, digX, digY, dugCell));
            }

            CompleteDiggers(world, digX, digY);
        }

        private void CompleteDiggers(World world, int cellX, int cellY)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || unit.Order.Type != UnitOrderType.Dig
                    || unit.DigCellX != cellX
                    || unit.DigCellY != cellY)
                {
                    continue;
                }

                ref UnitState unitRef = ref world.GetUnitRef(unit.Id);
                if (unit.IsTunneling)
                {
                    List<TerrainPathStep> path = _paths.GetPath(unit.Id);
                    if (unit.PathIndex + 1 < path.Count)
                    {
                        unitRef.PathIndex++;
                        TerrainPathStep step = path[unitRef.PathIndex];
                        unitRef.CellX = step.X;
                        unitRef.CellY = step.Y;
                        unitRef.MoveProgress = 0f;
                        unitRef.Activity = UnitActivity.MovingToDig;
                        unitRef.DigProgress = 0f;
                        unitRef.IsTunneling = false;
                        unitRef.DigCellX = -1;
                        unitRef.DigCellY = -1;
                        UnitPathHelper.UpdateWorldPosition(ref unitRef, _grid, path);
                        continue;
                    }
                }

                Reset(ref unitRef, unit.Id);
            }
        }

        private void Cancel(ref UnitState unit, EntityId id)
        {
            unit.Activity = UnitActivity.Idle;
            unit.PathIndex = 0;
            unit.MoveProgress = 0f;
            unit.DigProgress = 0f;
            unit.IsTunneling = false;
            unit.DigCellX = -1;
            unit.DigCellY = -1;
            unit.DigTargetType = TerrainCellType.Empty;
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
            unit.DigProgress = 0f;
            unit.IsTunneling = false;
            unit.DigCellX = -1;
            unit.DigCellY = -1;
            unit.DigTargetType = TerrainCellType.Empty;
            _paths.Clear(id);
            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, _paths.ReadOnlyPath(id));
        }
    }
}

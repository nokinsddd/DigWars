using System;
using System.Collections.Generic;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Копание по приказу Dig: рабочий подходит к жиле, при необходимости
    /// прокладывает тоннель через грунт и выкапывает целевые клетки.
    public sealed class TerrainDigSystem : ISimSystem
    {
        private readonly TerrainGrid _grid;
        private readonly TerrainDigPlanner _planner;
        private readonly UnitDefinitionCatalog _catalog;
        private readonly MiningRates _miningRates;
        private readonly UnitPathStore _paths;
        private readonly float[] _extractionRemainderByCell;
        private readonly float[] _yieldRemainderByCell;

        public UnitPathStore Paths
        {
            get { return _paths; }
        }

        public TerrainDigSystem(
            TerrainGrid grid,
            TerrainPathfinder pathfinder,
            UnitDefinitionCatalog catalog,
            MiningRates miningRates,
            UnitPathStore paths = null)
            : this(
                grid,
                new TerrainDigPlanner(
                    grid ?? throw new ArgumentNullException(nameof(grid)),
                    pathfinder ?? throw new ArgumentNullException(nameof(pathfinder))),
                catalog,
                miningRates,
                paths)
        {
        }

        public TerrainDigSystem(
            TerrainGrid grid,
            TerrainDigPlanner planner,
            UnitDefinitionCatalog catalog,
            MiningRates miningRates,
            UnitPathStore paths = null)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _miningRates = miningRates ?? throw new ArgumentNullException(nameof(miningRates));
            _paths = paths ?? new UnitPathStore();
            _extractionRemainderByCell = new float[grid.CellCount];
            _yieldRemainderByCell = new float[grid.CellCount];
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
            bool keepWorldPosition = unit.Activity != UnitActivity.Idle;
            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            bool[] blocked = world.Occupancy != null
                ? world.Occupancy.GetBlockedMask(definition.Size)
                : null;

            if (!_planner.TryPlan(unit, targetX, targetY, path, blocked))
            {
                Reset(ref unit, id);
                return false;
            }

            if (path.Count <= 1
                && TerrainHex.Distance(
                    unit.CellX,
                    unit.CellY,
                    targetX,
                    targetY) > 1)
            {
                Reset(ref unit, id);
                return false;
            }

            unit.TargetCellX = targetX;
            unit.TargetCellY = targetY;
            unit.DigCellX = targetX;
            unit.DigCellY = targetY;
            unit.DigTargetType = _grid.GetCell(targetX, targetY);
            unit.DigProgress = 0f;
            unit.IsTunneling = false;
            unit.Activity = path.Count <= 1
                ? UnitActivity.Digging
                : UnitActivity.MovingToDig;
            UnitPathHelper.BeginPath(
                ref unit,
                _grid,
                path,
                keepWorldPosition);
            return true;
        }

        private void AdvanceMovement(World world, EntityId id, List<TerrainPathStep> path)
        {
            ref UnitState unit = ref world.GetUnitRef(id);

            if (path.Count <= 1 || unit.PathIndex >= path.Count - 1)
            {
                if (TerrainHex.Distance(
                        unit.CellX,
                        unit.CellY,
                        unit.TargetCellX,
                        unit.TargetCellY) > 1)
                {
                    Reset(ref unit, id);
                    return;
                }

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
            unit.Activity = UnitActivity.Digging;
            unit.DigProgress = 0f;
            unit.DigCellX = unit.TargetCellX;
            unit.DigCellY = unit.TargetCellY;
        }

        private void AdvanceDigging(World world, EntityId id)
        {
            ref UnitState unit = ref world.GetUnitRef(id);
            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);

            if (!definition.CanDig)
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

            // Рабочий может повредить только соседнюю клетку. Если цель оказалась
            // далеко (устаревший путь, занятый вход), задача перепланируется
            // следующим тиком, но урон на расстоянии не проходит.
            if (TerrainHex.Distance(unit.CellX, unit.CellY, digX, digY) > 1)
            {
                unit.Activity = UnitActivity.Idle;
                unit.IsTunneling = false;
                unit.DigProgress = 0f;
                unit.DigCellX = -1;
                unit.DigCellY = -1;
                return;
            }

            int cargoCapacity = world.Modifiers.GetCargoCapacity(
                unit.OwnerPlayer,
                definition.CargoCapacity);
            if (unit.CargoAmount >= cargoCapacity)
            {
                Reset(ref unit, id);
                return;
            }

            TerrainCellType targetType = _grid.GetCell(digX, digY);
            ResourceType targetResource = _miningRates.GetResource(targetType);
            if (targetResource != ResourceType.None
                && unit.CargoAmount > 0
                && unit.CargoType != targetResource)
            {
                Reset(ref unit, id);
                return;
            }

            int cellIndex = _grid.IndexOf(digX, digY);
            int health = _grid.GetCellHealth(digX, digY);
            if (health <= 0)
            {
                DestroyCell(world, unit.Id, digX, digY);
                return;
            }

            float damagePerSecond = _miningRates.GetCellDamagePerSecond(targetType)
                * definition.DigSpeedMultiplier
                * world.Modifiers.GetMiningSpeedMultiplier(unit.OwnerPlayer);
            if (damagePerSecond <= 0f)
            {
                Reset(ref unit, id);
                return;
            }

            float accumulated = _extractionRemainderByCell[cellIndex]
                + damagePerSecond * SimulationTime.TickSeconds;
            int wholeUnits = (int)accumulated;
            if (wholeUnits <= 0)
            {
                _extractionRemainderByCell[cellIndex] = accumulated;
                unit.DigProgress = 1f
                    - health / (float)_grid.GetCellMaxHealth(digX, digY);
                return;
            }

            float remainder = accumulated - wholeUnits;
            int capacityLeft = cargoCapacity - unit.CargoAmount;
            int applied = targetResource == ResourceType.None
                ? Math.Min(wholeUnits, health)
                : Math.Min(Math.Min(wholeUnits, health), capacityLeft);

            if (applied <= 0)
            {
                _extractionRemainderByCell[cellIndex] = remainder;
                Reset(ref unit, id);
                return;
            }

            if (applied < wholeUnits)
            {
                remainder += wholeUnits - applied;
            }

            int newHealth = health - applied;
            _grid.SetCellHealth(digX, digY, newHealth);
            if (targetResource != ResourceType.None)
            {
                float yieldAccumulated = _yieldRemainderByCell[cellIndex]
                    + applied * world.Modifiers.GetVeinYieldMultiplier(
                        unit.OwnerPlayer);
                int cargoGain = (int)(yieldAccumulated + 0.0001f);
                if (cargoGain > capacityLeft)
                {
                    cargoGain = capacityLeft;
                }

                _yieldRemainderByCell[cellIndex] = Math.Max(
                    0f,
                    yieldAccumulated - cargoGain);
                if (cargoGain > 0)
                {
                    unit.CargoType = targetResource;
                    unit.CargoAmount += cargoGain;
                }
            }

            int maxHealth = _grid.GetCellMaxHealth(digX, digY);
            unit.DigProgress = maxHealth > 0
                ? 1f - newHealth / (float)maxHealth
                : 1f;

            if (newHealth <= 0)
            {
                _extractionRemainderByCell[cellIndex] = 0f;
                DestroyCell(world, unit.Id, digX, digY);
                return;
            }

            _extractionRemainderByCell[cellIndex] = remainder;

            if (targetResource != ResourceType.None
                && unit.CargoAmount >= cargoCapacity)
            {
                Reset(ref unit, id);
            }
        }

        private void DestroyCell(World world, EntityId digger, int cellX, int cellY)
        {
            int cell = _grid.IndexOf(cellX, cellY);
            _extractionRemainderByCell[cell] = 0f;
            _yieldRemainderByCell[cell] = 0f;

            if (!_grid.TryDig(cellX, cellY, out TerrainCellType dugCell))
            {
                return;
            }

            world.Events.Publish(SimEvent.CellDug(digger, cellX, cellY, dugCell));
            CompleteDiggers(world, digger, cellX, cellY);
        }

        private void CompleteDiggers(
            World world,
            EntityId digger,
            int cellX,
            int cellY)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (unit.Id != digger
                    || !unit.IsAlive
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
                        UnitPathHelper.BeginPath(
                            ref unitRef,
                            _grid,
                            path,
                            keepWorldPosition: true,
                            resetIndex: false);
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

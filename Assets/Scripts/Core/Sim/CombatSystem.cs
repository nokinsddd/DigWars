using System;
using System.Collections.Generic;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Бой: подход к цели, автоматическая атака в радиусе, урон, смерть и победа.
    public sealed class CombatSystem : ISimSystem
    {
        private const int MaxAutoAcquireRange = 6;
        private const float AutoAttackRetrySeconds = 1f;

        private readonly TerrainGrid _grid;
        private readonly TerrainPathfinder _pathfinder;
        private readonly UnitDefinitionCatalog _units;
        private readonly BuildingDefinitionCatalog _buildings;
        private readonly UnitPathStore _paths;
        private readonly List<EntityId> _unitIds = new List<EntityId>(256);
        private readonly List<TerrainPathStep> _pathBuffer = new List<TerrainPathStep>(64);

        private struct TargetInfo
        {
            public int CellX;
            public int CellY;
            public int OwnerPlayer;
            public bool IsBuilding;
        }

        public CombatSystem(
            TerrainGrid grid,
            TerrainPathfinder pathfinder,
            UnitDefinitionCatalog units,
            UnitPathStore paths = null,
            BuildingDefinitionCatalog buildings = null)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _buildings = buildings;
            _paths = paths ?? new UnitPathStore();
        }

        public UnitPathStore Paths
        {
            get { return _paths; }
        }

        public void Tick(World world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (world.IsMatchOver)
            {
                return;
            }

            _unitIds.Clear();
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].IsAlive)
                {
                    _unitIds.Add(units[i].Id);
                }
            }

            for (int i = 0; i < _unitIds.Count; i++)
            {
                if (!world.TryGetUnit(_unitIds[i], out UnitState unit))
                {
                    continue;
                }

                if (unit.AttackCooldown > 0f || unit.AutoAttackRetry > 0f)
                {
                    ref UnitState cooling = ref world.GetUnitRef(unit.Id);
                    if (cooling.AttackCooldown > 0f)
                    {
                        cooling.AttackCooldown -= SimulationTime.TickSeconds;
                    }

                    if (cooling.AutoAttackRetry > 0f)
                    {
                        cooling.AutoAttackRetry = Math.Max(
                            0f,
                            cooling.AutoAttackRetry - SimulationTime.TickSeconds);
                    }
                }
            }

            for (int i = 0; i < _unitIds.Count; i++)
            {
                if (!world.TryGetUnit(_unitIds[i], out UnitState unit) || !unit.IsAlive)
                {
                    continue;
                }

                UnitDefinition definition = _units.Get(unit.DefinitionIndex);
                if (definition.AttackDamage <= 0)
                {
                    continue;
                }

                if (unit.Order.Type == UnitOrderType.Attack)
                {
                    ProcessAttackOrder(world, unit, definition);
                    continue;
                }

                if (unit.Activity == UnitActivity.MovingToAttack
                    || unit.Activity == UnitActivity.Attacking)
                {
                    ResetCombatActivity(world, unit.Id);
                    unit = world.GetUnitRef(unit.Id);
                }

                if (unit.Order.Type == UnitOrderType.None)
                {
                    TryAutoAttack(world, unit, definition);
                }
            }
        }

        private void ProcessAttackOrder(
            World world,
            UnitState unit,
            UnitDefinition definition)
        {
            if (!TryGetTargetInfo(world, unit.Order.Target, out TargetInfo target)
                || target.OwnerPlayer == unit.OwnerPlayer)
            {
                ClearAttackOrder(world, unit.Id);
                return;
            }

            int attackRange = world.Modifiers.GetAttackRange(
                unit.OwnerPlayer,
                definition.AttackRangeCells);
            int attackDamage = GetAttackDamage(world, unit, definition);
            int distance = GetDistanceToTarget(
                world,
                unit,
                unit.Order.Target,
                target.CellX,
                target.CellY);
            if (distance <= attackRange)
            {
                ref UnitState attacker = ref world.GetUnitRef(unit.Id);
                attacker.Activity = UnitActivity.Attacking;
                attacker.TargetCellX = target.CellX;
                attacker.TargetCellY = target.CellY;
                attacker.MoveProgress = 0f;
                _paths.Clear(unit.Id);

                if (unit.AttackCooldown <= 0f)
                {
                    DealDamage(world, unit, unit.Order.Target, attackDamage);
                    attacker.AttackCooldown = definition.AttackCooldownSeconds;
                }

                return;
            }

            List<TerrainPathStep> path = _paths.GetPath(unit.Id);
            bool needsPlan = unit.Activity != UnitActivity.MovingToAttack
                || path.Count == 0
                || unit.TargetCellX != target.CellX
                || unit.TargetCellY != target.CellY;

            if (needsPlan
                && !TryPlanApproach(
                    world,
                    unit.Id,
                    unit.Order.Target,
                    target.CellX,
                    target.CellY,
                    path))
            {
                ClearAttackOrder(world, unit.Id);
                return;
            }

            AdvanceMovement(
                world,
                unit.Id,
                unit.Order.Target,
                path,
                target.CellX,
                target.CellY,
                definition);
        }

        private bool TryPlanApproach(
            World world,
            EntityId id,
            EntityId targetId,
            int targetX,
            int targetY,
            List<TerrainPathStep> path)
        {
            ref UnitState unit = ref world.GetUnitRef(id);
            bool keepWorldPosition = unit.Activity != UnitActivity.Idle;
            UnitDefinition definition = _units.Get(unit.DefinitionIndex);
            bool[] blocked = world.Occupancy != null
                ? world.Occupancy.GetBlockedMask(definition.Size)
                : null;
            path.Clear();

            BuildingDefinition targetBuildingDefinition = null;
            BuildingState targetBuilding = default;
            if (_buildings != null
                && world.TryGetBuilding(targetId, out targetBuilding)
                && targetBuilding.IsAlive)
            {
                targetBuildingDefinition = _buildings.Get(
                    targetBuilding.DefinitionIndex);
            }

            int bestLength = int.MaxValue;
            if ((targetBuildingDefinition == null
                    || targetBuildingDefinition.FootprintCellCount <= 1)
                && _pathfinder.FindPath(
                    unit.CellX,
                    unit.CellY,
                    targetX,
                    targetY,
                    _pathBuffer,
                    blocked)
                && _pathBuffer.Count > 1)
            {
                bestLength = _pathBuffer.Count;
                path.Clear();
                path.AddRange(_pathBuffer);
            }

            if (targetBuildingDefinition != null
                && targetBuildingDefinition.FootprintCellCount > 1)
            {
                int footprintCount = BuildingFootprint.GetCellCount(
                    targetBuildingDefinition);
                for (int footprintIndex = 0;
                    footprintIndex < footprintCount;
                    footprintIndex++)
                {
                    BuildingFootprint.GetCell(
                        targetBuildingDefinition,
                        targetBuilding.CellX,
                        targetBuilding.CellY,
                        footprintIndex,
                        out int footprintX,
                        out int footprintY);
                    TryPlanStandAround(
                        ref unit,
                        footprintX,
                        footprintY,
                        targetBuildingDefinition,
                        targetBuilding,
                        blocked,
                        path,
                        ref bestLength);
                }
            }
            else
            {
                TryPlanStandAround(
                    ref unit,
                    targetX,
                    targetY,
                    null,
                    default,
                    blocked,
                    path,
                    ref bestLength);
            }

            if (path.Count <= 1)
            {
                return false;
            }

            unit.TargetCellX = targetX;
            unit.TargetCellY = targetY;
            unit.Activity = UnitActivity.MovingToAttack;
            UnitPathHelper.BeginPath(
                ref unit,
                _grid,
                path,
                keepWorldPosition);
            return true;
        }

        private void TryPlanStandAround(
            ref UnitState unit,
            int aroundX,
            int aroundY,
            BuildingDefinition footprintDefinition,
            in BuildingState footprintBuilding,
            bool[] blocked,
            List<TerrainPathStep> path,
            ref int bestLength)
        {
            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                _grid.GetNeighbor(
                    aroundX,
                    aroundY,
                    direction,
                    out int standX,
                    out int standY);
                if (!_grid.IsWalkable(standX, standY))
                {
                    continue;
                }

                if (footprintDefinition != null
                    && BuildingFootprint.ContainsCell(
                        footprintDefinition,
                        footprintBuilding.CellX,
                        footprintBuilding.CellY,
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
                        blocked)
                    || _pathBuffer.Count <= 1
                    || _pathBuffer.Count >= bestLength)
                {
                    continue;
                }

                bestLength = _pathBuffer.Count;
                path.Clear();
                path.AddRange(_pathBuffer);
            }
        }

        private void AdvanceMovement(
            World world,
            EntityId id,
            EntityId targetId,
            List<TerrainPathStep> path,
            int targetX,
            int targetY,
            UnitDefinition definition)
        {
            ref UnitState unit = ref world.GetUnitRef(id);

            if (path.Count <= 1 || unit.PathIndex >= path.Count - 1)
            {
                ClearAttackOrder(world, id);
                return;
            }

            bool arrived = UnitPathHelper.AdvanceAlongPath(
                ref unit,
                _grid,
                path,
                definition.MoveSpeedCellsPerSecond
                    * world.Modifiers.GetMoveSpeedMultiplier(
                        unit.OwnerPlayer,
                        definition.Type));

            int attackRange = world.Modifiers.GetAttackRange(
                unit.OwnerPlayer,
                definition.AttackRangeCells);
            int distance = GetDistanceToTarget(
                world,
                unit,
                targetId,
                targetX,
                targetY);
            if (distance <= attackRange)
            {
                unit.Activity = UnitActivity.Attacking;
                unit.MoveProgress = 0f;
                _paths.Clear(id);
                return;
            }

            if (arrived)
            {
                ClearAttackOrder(world, id);
            }
        }

        private void TryAutoAttack(
            World world,
            UnitState unit,
            UnitDefinition definition)
        {
            if (unit.AutoAttackRetry > 0f)
            {
                if (unit.Activity == UnitActivity.Attacking)
                {
                    ResetCombatActivity(world, unit.Id);
                }

                return;
            }

            int attackRange = world.Modifiers.GetAttackRange(
                unit.OwnerPlayer,
                definition.AttackRangeCells);
            if (!TryFindNearestEnemyInRange(
                    world,
                    unit,
                    attackRange,
                    out EntityId target))
            {
                int sightRange = (int)Math.Ceiling(
                    definition.SightRadiusCells
                    + world.Modifiers.GetSightRadiusBonus(unit.OwnerPlayer));
                int acquireRange = Math.Max(
                    attackRange + 1,
                    Math.Min(MaxAutoAcquireRange, sightRange));
                if (!TryFindNearestEnemyInRange(
                        world,
                        unit,
                        acquireRange,
                        out EntityId acquireTarget)
                    || !TryGetTargetInfo(
                        world,
                        acquireTarget,
                        out TargetInfo acquireInfo))
                {
                    if (unit.Activity == UnitActivity.Attacking)
                    {
                        ResetCombatActivity(world, unit.Id);
                    }

                    return;
                }

                ref UnitState attackerRef = ref world.GetUnitRef(unit.Id);
                attackerRef.Order = new UnitOrder(
                    UnitOrderType.Attack,
                    acquireInfo.CellX,
                    acquireInfo.CellY,
                    default,
                    acquireTarget);
                attackerRef.Activity = UnitActivity.Idle;
                attackerRef.TargetCellX = acquireInfo.CellX;
                attackerRef.TargetCellY = acquireInfo.CellY;
                return;
            }

            if (!TryGetTargetInfo(world, target, out TargetInfo targetInfo))
            {
                return;
            }

            ref UnitState attacker = ref world.GetUnitRef(unit.Id);
            attacker.Activity = UnitActivity.Attacking;
            attacker.TargetCellX = targetInfo.CellX;
            attacker.TargetCellY = targetInfo.CellY;

            if (unit.AttackCooldown > 0f)
            {
                return;
            }

            int attackDamage = GetAttackDamage(world, unit, definition);
            DealDamage(world, unit, target, attackDamage);
            attacker.AttackCooldown = definition.AttackCooldownSeconds;
        }

        private bool TryFindNearestEnemyInRange(
            World world,
            UnitState unit,
            int range,
            out EntityId target)
        {
            target = EntityId.Invalid;
            int bestDistance = int.MaxValue;

            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState candidate = units[i];
                if (!candidate.IsAlive || candidate.OwnerPlayer == unit.OwnerPlayer)
                {
                    continue;
                }

                int distance = GetDistanceToTarget(
                    world,
                    unit,
                    candidate.Id,
                    candidate.CellX,
                    candidate.CellY);
                if (distance <= range
                    && (distance < bestDistance
                        || (distance == bestDistance
                            && (!target.IsValid || candidate.Id.Index < target.Index))))
                {
                    bestDistance = distance;
                    target = candidate.Id;
                }
            }

            ReadOnlySpan<BuildingState> buildings = world.Buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState candidate = buildings[i];
                if (!candidate.IsAlive || candidate.OwnerPlayer == unit.OwnerPlayer)
                {
                    continue;
                }

                int distance = TerrainHex.Distance(
                    unit.CellX,
                    unit.CellY,
                    candidate.CellX,
                    candidate.CellY);
                if (distance <= range
                    && (distance < bestDistance
                        || (distance == bestDistance
                            && (!target.IsValid || candidate.Id.Index < target.Index))))
                {
                    bestDistance = distance;
                    target = candidate.Id;
                }
            }

            return target.IsValid;
        }

        private int GetDistanceToTarget(
            World world,
            in UnitState unit,
            EntityId targetId,
            int targetX,
            int targetY)
        {
            if (_buildings != null
                && world.TryGetBuilding(targetId, out BuildingState building)
                && building.IsAlive
                && (uint)building.DefinitionIndex < (uint)_buildings.Count)
            {
                BuildingDefinition definition = _buildings.Get(
                    building.DefinitionIndex);
                return BuildingFootprint.GetDistance(
                    definition,
                    building.CellX,
                    building.CellY,
                    unit.CellX,
                    unit.CellY);
            }

            return TerrainHex.Distance(
                unit.CellX,
                unit.CellY,
                targetX,
                targetY);
        }

        private int GetAttackDamage(
            World world,
            UnitState unit,
            UnitDefinition definition)
        {
            int damage = world.Modifiers.GetAttackDamage(
                unit.OwnerPlayer,
                definition.AttackDamage);
            if (definition.Type == UnitType.SteamLance)
            {
                damage += world.Modifiers.GetSteamLanceDamageBonus(
                    unit.OwnerPlayer);
            }

            return damage;
        }

        private void DealDamage(
            World world,
            UnitState attacker,
            EntityId targetId,
            int damage)
        {
            if (world.TryGetUnit(targetId, out UnitState targetUnit)
                && targetUnit.IsAlive)
            {
                UnitDefinition targetDefinition = _units.Get(
                    targetUnit.DefinitionIndex);
                damage = (int)Math.Round(
                    damage * world.Modifiers.GetDamageTakenMultiplier(
                        targetUnit.OwnerPlayer,
                        targetDefinition.Type));
                ref UnitState target = ref world.GetUnitRef(targetId);
                target.Health -= damage;
                world.Events.Publish(SimEvent.UnitDamaged(targetId, damage));

                if (target.Health <= 0f)
                {
                    int owner = target.OwnerPlayer;
                    int cellX = target.CellX;
                    int cellY = target.CellY;
                    world.DestroyEntity(targetId);
                    world.Events.Publish(
                        SimEvent.UnitDied(targetId, owner, cellX, cellY));
                }

                return;
            }

            if (world.TryGetBuilding(targetId, out BuildingState targetBuilding)
                && targetBuilding.IsAlive)
            {
                damage = (int)Math.Round(
                    damage * world.Modifiers.GetBuildingDamageMultiplier(
                        attacker.OwnerPlayer));
                ref BuildingState target = ref world.GetBuildingRef(targetId);
                target.Health -= damage;
                world.Events.Publish(SimEvent.BuildingDamaged(targetId, damage));

                if (target.Health > 0f)
                {
                    return;
                }

                BuildingType type = target.Type;
                int definitionIndex = target.DefinitionIndex;
                int cellX = target.CellX;
                int cellY = target.CellY;
                world.DestroyEntity(targetId);
                world.Events.Publish(
                    SimEvent.BuildingDestroyed(targetId, type, cellX, cellY));
                ApplySalvage(world, attacker.OwnerPlayer, definitionIndex);

                if (type == BuildingType.MainBase)
                {
                    world.EndMatch(attacker.OwnerPlayer);
                    world.Events.Publish(
                        SimEvent.MatchEnded(attacker.OwnerPlayer));
                }
            }
        }

        private void ApplySalvage(World world, int attackerPlayer, int definitionIndex)
        {
            if (_buildings == null
                || (uint)definitionIndex >= (uint)_buildings.Count)
            {
                return;
            }

            float refund = world.Modifiers.GetSalvageRefundMultiplier(attackerPlayer);
            if (refund <= 0f)
            {
                return;
            }

            BuildingDefinition definition = _buildings.Get(definitionIndex);
            int gold = (int)Math.Round(definition.GoldCost * refund);
            int metal = (int)Math.Round(definition.MetalCost * refund);
            if (gold > 0)
            {
                world.AddResource(attackerPlayer, ResourceType.Gold, gold);
            }

            if (metal > 0)
            {
                world.AddResource(attackerPlayer, ResourceType.Metal, metal);
            }
        }

        private bool TryGetTargetInfo(
            World world,
            EntityId targetId,
            out TargetInfo target)
        {
            target = default;

            if (world.TryGetUnit(targetId, out UnitState unit) && unit.IsAlive)
            {
                target.CellX = unit.CellX;
                target.CellY = unit.CellY;
                target.OwnerPlayer = unit.OwnerPlayer;
                target.IsBuilding = false;
                return true;
            }

            if (world.TryGetBuilding(targetId, out BuildingState building)
                && building.IsAlive)
            {
                target.CellX = building.CellX;
                target.CellY = building.CellY;
                target.OwnerPlayer = building.OwnerPlayer;
                target.IsBuilding = true;
                return true;
            }

            return false;
        }

        private void ClearAttackOrder(World world, EntityId id)
        {
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.Order = UnitOrder.None;
            unit.PreviousOrder = UnitOrder.None;
            unit.Activity = UnitActivity.Idle;
            unit.TargetCellX = 0;
            unit.TargetCellY = 0;
            unit.MoveProgress = 0f;
            unit.AttackCooldown = 0f;
            unit.AutoAttackRetry = AutoAttackRetrySeconds;
            _paths.Clear(id);
            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, _paths.ReadOnlyPath(id));
        }

        private void ResetCombatActivity(World world, EntityId id)
        {
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.Activity = UnitActivity.Idle;
            unit.TargetCellX = 0;
            unit.TargetCellY = 0;
            unit.MoveProgress = 0f;
            _paths.Clear(id);
            UnitPathHelper.UpdateWorldPosition(ref unit, _grid, _paths.ReadOnlyPath(id));
        }
    }
}

using System;
using System.Collections.Generic;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Ai
{
    /// Простой скирмиш-AI для дворфов: экономика, казарма, пехота, тоннель к
    /// базе противника и атака, когда путь открыт. Работает только через
    /// существующие системы и приказы, без собственных правил симуляции.
    public sealed class DwarfSkirmishAi : ISimSystem
    {
        private const float DecisionInterval = 0.75f;
        private const int WorkerTarget = 5;
        private const int EconomyWorkerTarget = 2;
        private const int TunnelWorkerTarget = 2;
        private const int ArmyTarget = 5;
        private const int AttackArmySize = 5;
        private const int VeinSearchRadius = 16;
        private const float TunnelUnlockSeconds = 18f;
        private const float DefaultAttackUnlockSeconds = 300f;

        private readonly TerrainGrid _grid;
        private readonly TerrainPathfinder _pathfinder;
        private readonly UnitDefinitionCatalog _units;
        private readonly BuildingDefinitionCatalog _buildings;
        private readonly ConstructionSystem _construction;
        private readonly ProductionSystem _production;
        private readonly SimCommandQueue _commands;
        private readonly int _aiPlayer;
        private readonly int _enemyPlayer;
        private readonly string _workerId;
        private readonly string _infantryId;
        private readonly string _barracksId;
        private readonly int[] _targetCounts;
        private readonly float _attackUnlockSeconds;
        private readonly List<TerrainPathStep> _pathBuffer =
            new List<TerrainPathStep>(256);

        private float _timer;
        private float _elapsedSeconds;
        private bool _tunnelUnlocked;

        public DwarfSkirmishAi(
            TerrainGrid grid,
            TerrainPathfinder pathfinder,
            UnitDefinitionCatalog units,
            BuildingDefinitionCatalog buildings,
            ConstructionSystem construction,
            ProductionSystem production,
            SimCommandQueue commands,
            string workerId,
            string infantryId,
            string barracksId,
            int aiPlayer = 1,
            int enemyPlayer = 0,
            float attackUnlockSeconds = DefaultAttackUnlockSeconds)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            _construction = construction ?? throw new ArgumentNullException(nameof(construction));
            _production = production ?? throw new ArgumentNullException(nameof(production));
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));

            if (string.IsNullOrEmpty(workerId))
            {
                throw new ArgumentException("Worker id is required.", nameof(workerId));
            }

            if (string.IsNullOrEmpty(infantryId))
            {
                throw new ArgumentException("Infantry id is required.", nameof(infantryId));
            }

            if (string.IsNullOrEmpty(barracksId))
            {
                throw new ArgumentException("Barracks id is required.", nameof(barracksId));
            }

            if (aiPlayer == enemyPlayer)
            {
                throw new ArgumentException("AI and enemy player must differ.");
            }

            if (attackUnlockSeconds < 0f
                || float.IsNaN(attackUnlockSeconds)
                || float.IsInfinity(attackUnlockSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(attackUnlockSeconds));
            }

            if (units.IndexOf(workerId) < 0)
            {
                throw new ArgumentException(
                    $"Worker definition '{workerId}' was not found.",
                    nameof(workerId));
            }

            if (units.IndexOf(infantryId) < 0)
            {
                throw new ArgumentException(
                    $"Infantry definition '{infantryId}' was not found.",
                    nameof(infantryId));
            }

            if (buildings.IndexOf(barracksId) < 0)
            {
                throw new ArgumentException(
                    $"Barracks definition '{barracksId}' was not found.",
                    nameof(barracksId));
            }

            _aiPlayer = aiPlayer;
            _enemyPlayer = enemyPlayer;
            _workerId = workerId;
            _infantryId = infantryId;
            _barracksId = barracksId;
            _attackUnlockSeconds = attackUnlockSeconds;
            _targetCounts = new int[grid.CellCount];
        }

        public void Tick(World world)
        {
            if (world == null || world.IsMatchOver)
            {
                return;
            }

            _elapsedSeconds += SimulationTime.TickSeconds;
            _timer -= SimulationTime.TickSeconds;
            if (_timer > 0f)
            {
                return;
            }

            _timer = DecisionInterval;
            Run(world);
        }

        private void Run(World world)
        {
            if (!TryFindOwnBuilding(world, BuildingType.MainBase, out BuildingState mainBase)
                || !mainBase.IsConstructed)
            {
                return;
            }

            int workers = CountUnits(world, _aiPlayer, UnitType.Worker);
            EnsureBarracks(world, mainBase);
            EnsureWorkerProduction(world, mainBase, workers);
            AssignIdleWorkers(world, mainBase);

            if (!_tunnelUnlocked
                && _elapsedSeconds >= TunnelUnlockSeconds
                && TryFindOwnBuilding(world, BuildingType.Barracks, out BuildingState barracks)
                && barracks.IsConstructed)
            {
                _tunnelUnlocked = true;
            }

            EnsureArmyProduction(world);
            TryAttack(world);
        }

        private void EnsureBarracks(World world, BuildingState mainBase)
        {
            if (TryFindOwnBuilding(world, BuildingType.Barracks, out BuildingState existing))
            {
                if (!existing.IsConstructed)
                {
                    EnsureBuilder(world, existing);
                }

                return;
            }

            BuildingDefinition definition = _buildings.Get(
                _buildings.IndexOf(_barracksId));
            if (world.GetResource(_aiPlayer, ResourceType.Gold) < definition.GoldCost
                || world.GetResource(_aiPlayer, ResourceType.Metal) < definition.MetalCost)
            {
                return;
            }

            if (!TryFindBuildCell(world, mainBase, out int cellX, out int cellY))
            {
                return;
            }

            if (!_construction.TryPlaceBuilding(
                    world,
                    _barracksId,
                    _aiPlayer,
                    cellX,
                    cellY,
                    out EntityId buildingId))
            {
                return;
            }

            if (world.TryGetBuilding(buildingId, out BuildingState foundation))
            {
                EnsureBuilder(world, foundation);
            }
        }

        private bool TryFindBuildCell(
            World world,
            BuildingState mainBase,
            out int cellX,
            out int cellY)
        {
            for (int radius = 2; radius <= 6; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (TerrainHex.Distance(0, 0, dx, dy) != radius)
                        {
                            continue;
                        }

                        int x = mainBase.CellX + dx;
                        int y = mainBase.CellY + dy;
                        if (!_grid.InBounds(x, y)
                            || !_grid.IsWalkable(x, y))
                        {
                            continue;
                        }

                        if (!_construction.CanPlaceBuilding(
                                world,
                                _barracksId,
                                _aiPlayer,
                                x,
                                y))
                        {
                            continue;
                        }

                        cellX = x;
                        cellY = y;
                        return true;
                    }
                }
            }

            cellX = -1;
            cellY = -1;
            return false;
        }

        private void EnsureBuilder(World world, BuildingState building)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (unit.IsAlive
                    && unit.OwnerPlayer == _aiPlayer
                    && unit.Order.Type == UnitOrderType.Build
                    && unit.Order.Building == building.Id)
                {
                    return;
                }
            }

            EntityId builderId = EntityId.Invalid;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || unit.OwnerPlayer != _aiPlayer
                    || unit.IsHauling
                    || unit.CargoAmount > 0
                    || unit.Order.HasOrder)
                {
                    continue;
                }

                UnitDefinition definition = _units.Get(unit.DefinitionIndex);
                if (definition.BuildPower > 0f)
                {
                    builderId = unit.Id;
                    break;
                }
            }

            if (!builderId.IsValid)
            {
                for (int i = 0; i < units.Length; i++)
                {
                    UnitState unit = units[i];
                    if (!unit.IsAlive
                        || unit.OwnerPlayer != _aiPlayer
                        || unit.IsHauling
                        || unit.Order.HasOrder)
                    {
                        continue;
                    }

                    UnitDefinition definition = _units.Get(unit.DefinitionIndex);
                    if (definition.BuildPower > 0f)
                    {
                        builderId = unit.Id;
                        break;
                    }
                }
            }

            if (!builderId.IsValid)
            {
                return;
            }

            ref UnitState builder = ref world.GetUnitRef(builderId);
            builder.Order = new UnitOrder(
                UnitOrderType.Build,
                building.CellX,
                building.CellY,
                building.Id);
            builder.PreviousOrder = UnitOrder.None;
            builder.AssignedDigOrder = UnitOrder.None;
            builder.Activity = UnitActivity.Idle;
            builder.TargetCellX = building.CellX;
            builder.TargetCellY = building.CellY;
            builder.PathIndex = 0;
            builder.MoveProgress = 0f;
            builder.DigProgress = 0f;
            builder.IsTunneling = false;
            builder.DigCellX = -1;
            builder.DigCellY = -1;
        }

        private void EnsureWorkerProduction(
            World world,
            BuildingState mainBase,
            int workers)
        {
            if (workers >= WorkerTarget
                || mainBase.ProductionUnitDefinitionIndex >= 0)
            {
                return;
            }

            _production.TryQueueUnit(
                world,
                mainBase.Id,
                _aiPlayer,
                _workerId);
        }

        private void AssignIdleWorkers(World world, BuildingState mainBase)
        {
            Array.Clear(_targetCounts, 0, _targetCounts.Length);
            ReadOnlySpan<UnitState> units = world.Units;
            int economyWorkers = 0;
            int tunnelWorkers = 0;

            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || unit.OwnerPlayer != _aiPlayer
                    || unit.Order.Type != UnitOrderType.Dig)
                {
                    continue;
                }

                int cell = _grid.IndexOf(unit.Order.CellX, unit.Order.CellY);
                if (cell < 0)
                {
                    continue;
                }

                _targetCounts[cell]++;
                TerrainCellType type = _grid.GetCell(
                    unit.Order.CellX,
                    unit.Order.CellY);
                if (type == TerrainCellType.GoldVein
                    || type == TerrainCellType.MetalVein)
                {
                    economyWorkers++;
                }
                else
                {
                    tunnelWorkers++;
                }
            }

            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || unit.OwnerPlayer != _aiPlayer
                    || unit.IsHauling
                    || unit.CargoAmount > 0
                    || unit.Order.HasOrder)
                {
                    continue;
                }

                UnitDefinition definition = _units.Get(unit.DefinitionIndex);
                if (definition.BuildPower <= 0f)
                {
                    continue;
                }

                if (_tunnelUnlocked
                    && tunnelWorkers < TunnelWorkerTarget
                    && TryFindTunnelTarget(world, mainBase, out int tunnelX, out int tunnelY))
                {
                    AssignDig(world, unit.Id, tunnelX, tunnelY);
                    tunnelWorkers++;
                    continue;
                }

                if (economyWorkers < EconomyWorkerTarget
                    || !_tunnelUnlocked)
                {
                    if (TryFindVeinTarget(world, mainBase, unit, out int veinX, out int veinY))
                    {
                        AssignDig(world, unit.Id, veinX, veinY);
                        economyWorkers++;
                        continue;
                    }
                }

                if (_tunnelUnlocked
                    && tunnelWorkers < TunnelWorkerTarget
                    && TryFindTunnelTarget(world, mainBase, out int nextX, out int nextY))
                {
                    AssignDig(world, unit.Id, nextX, nextY);
                    tunnelWorkers++;
                }
            }
        }

        private bool TryFindVeinTarget(
            World world,
            BuildingState mainBase,
            UnitState worker,
            out int cellX,
            out int cellY)
        {
            TerrainCellType preferred = TerrainCellType.Empty;
            if (world.GetResource(_aiPlayer, ResourceType.Metal) < 40)
            {
                preferred = TerrainCellType.MetalVein;
            }
            else if (world.GetResource(_aiPlayer, ResourceType.Gold) < 80)
            {
                preferred = TerrainCellType.GoldVein;
            }
            else if (world.GetResource(_aiPlayer, ResourceType.Metal) < 80)
            {
                preferred = TerrainCellType.MetalVein;
            }

            if (preferred != TerrainCellType.Empty
                && FindNearestVein(
                    mainBase,
                    worker,
                    preferred,
                    out cellX,
                    out cellY))
            {
                return true;
            }

            return FindNearestVein(
                mainBase,
                worker,
                TerrainCellType.Empty,
                out cellX,
                out cellY);
        }

        private bool FindNearestVein(
            BuildingState mainBase,
            UnitState worker,
            TerrainCellType requiredType,
            out int cellX,
            out int cellY)
        {
            int bestCell = -1;
            int bestDistance = int.MaxValue;

            int minX = Math.Max(0, mainBase.CellX - VeinSearchRadius);
            int maxX = Math.Min(_grid.Width - 1, mainBase.CellX + VeinSearchRadius);
            int minY = Math.Max(0, mainBase.CellY - VeinSearchRadius);
            int maxY = Math.Min(_grid.Height - 1, mainBase.CellY + VeinSearchRadius);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (TerrainHex.Distance(mainBase.CellX, mainBase.CellY, x, y)
                        > VeinSearchRadius)
                    {
                        continue;
                    }

                    TerrainCellType type = _grid.GetCell(x, y);
                    if (type != TerrainCellType.GoldVein
                        && type != TerrainCellType.MetalVein)
                    {
                        continue;
                    }

                    if (requiredType != TerrainCellType.Empty
                        && type != requiredType)
                    {
                        continue;
                    }

                    int cell = _grid.IndexOf(x, y);
                    if (_targetCounts[cell] > 0)
                    {
                        continue;
                    }

                    int distance = TerrainHex.Distance(
                        worker.CellX,
                        worker.CellY,
                        x,
                        y);
                    if (distance < bestDistance
                        || (distance == bestDistance && cell < bestCell))
                    {
                        bestDistance = distance;
                        bestCell = cell;
                    }
                }
            }

            if (bestCell < 0)
            {
                cellX = -1;
                cellY = -1;
                return false;
            }

            cellX = bestCell % _grid.Width;
            cellY = bestCell / _grid.Width;
            return true;
        }

        private bool TryFindTunnelTarget(
            World world,
            BuildingState mainBase,
            out int cellX,
            out int cellY)
        {
            cellX = -1;
            cellY = -1;

            if (!TryFindMainBase(world, _enemyPlayer, out BuildingState enemyBase))
            {
                return false;
            }

            if (!_pathfinder.FindPathAllowingDig(
                    mainBase.CellX,
                    mainBase.CellY,
                    enemyBase.CellX,
                    enemyBase.CellY,
                    _pathBuffer))
            {
                return false;
            }

            for (int i = 0; i < _pathBuffer.Count; i++)
            {
                TerrainPathStep step = _pathBuffer[i];
                if (!_grid.IsDiggable(step.X, step.Y))
                {
                    continue;
                }

                int cell = _grid.IndexOf(step.X, step.Y);
                if (_targetCounts[cell] >= TunnelWorkerTarget)
                {
                    return false;
                }

                cellX = step.X;
                cellY = step.Y;
                return true;
            }

            return false;
        }

        private void EnsureArmyProduction(World world)
        {
            if (!TryFindOwnBuilding(world, BuildingType.Barracks, out BuildingState barracks)
                || !barracks.IsConstructed
                || !barracks.IsPowered)
            {
                return;
            }

            int infantry = CountUnits(world, _aiPlayer, UnitType.Infantry);
            int infantryIndex = _units.IndexOf(_infantryId);
            int pending = barracks.ProductionUnitDefinitionIndex == infantryIndex
                ? 1 + barracks.ProductionQueued
                : 0;
            if (infantry + pending >= ArmyTarget)
            {
                return;
            }

            _production.TryQueueUnit(
                world,
                barracks.Id,
                _aiPlayer,
                _infantryId);
        }

        private void TryAttack(World world)
        {
            if (_elapsedSeconds < _attackUnlockSeconds
                || CountCombatUnits(world) < AttackArmySize)
            {
                return;
            }

            EntityId targetId = EntityId.Invalid;
            int targetX = 0;
            int targetY = 0;

            if (TryFindMainBase(world, _enemyPlayer, out BuildingState enemyBase))
            {
                targetId = enemyBase.Id;
                targetX = enemyBase.CellX;
                targetY = enemyBase.CellY;
            }
            else if (TryFindAnyEnemyBuilding(world, out BuildingState building))
            {
                targetId = building.Id;
                targetX = building.CellX;
                targetY = building.CellY;
            }
            else if (TryFindAnyEnemyUnit(world, out UnitState enemyUnit))
            {
                targetId = enemyUnit.Id;
                targetX = enemyUnit.CellX;
                targetY = enemyUnit.CellY;
            }

            if (!targetId.IsValid)
            {
                return;
            }

            if (!HasRouteTo(world, targetX, targetY))
            {
                return;
            }

            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || unit.OwnerPlayer != _aiPlayer
                    || unit.Order.HasOrder)
                {
                    continue;
                }

                UnitDefinition definition = _units.Get(unit.DefinitionIndex);
                if (definition.AttackDamage <= 0)
                {
                    continue;
                }

                _commands.Enqueue(SimCommand.Attack(
                    unit.Id,
                    _aiPlayer,
                    targetId,
                    targetX,
                    targetY));
            }
        }

        private bool HasRouteTo(World world, int targetX, int targetY)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || unit.OwnerPlayer != _aiPlayer)
                {
                    continue;
                }

                UnitDefinition definition = _units.Get(unit.DefinitionIndex);
                if (definition.AttackDamage <= 0)
                {
                    continue;
                }

                if (_pathfinder.FindPath(
                        unit.CellX,
                        unit.CellY,
                        targetX,
                        targetY,
                        _pathBuffer))
                {
                    return true;
                }
            }

            return false;
        }

        private int CountCombatUnits(World world)
        {
            int count = 0;
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive || unit.OwnerPlayer != _aiPlayer)
                {
                    continue;
                }

                if (_units.Get(unit.DefinitionIndex).AttackDamage > 0)
                {
                    count++;
                }
            }

            return count;
        }

        private int CountUnits(World world, int player, UnitType type)
        {
            int count = 0;
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive || unit.OwnerPlayer != player)
                {
                    continue;
                }

                if (_units.Get(unit.DefinitionIndex).Type == type)
                {
                    count++;
                }
            }

            return count;
        }

        private void AssignDig(World world, EntityId unitId, int cellX, int cellY)
        {
            ref UnitState unit = ref world.GetUnitRef(unitId);
            unit.Order = new UnitOrder(UnitOrderType.Dig, cellX, cellY);
            unit.PreviousOrder = UnitOrder.None;
            unit.AssignedDigOrder = unit.Order;
            unit.Activity = UnitActivity.Idle;
            unit.TargetCellX = cellX;
            unit.TargetCellY = cellY;
            unit.PathIndex = 0;
            unit.MoveProgress = 0f;
            unit.DigProgress = 0f;
            unit.IsTunneling = false;
            unit.DigCellX = -1;
            unit.DigCellY = -1;
            unit.DigTargetType = _grid.GetCell(cellX, cellY);
            unit.IsHauling = false;

            int cell = _grid.IndexOf(cellX, cellY);
            if (cell >= 0)
            {
                _targetCounts[cell]++;
            }
        }

        private bool TryFindOwnBuilding(
            World world,
            BuildingType type,
            out BuildingState building)
        {
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState candidate = world.GetBuildingAt(i);
                if (candidate.IsAlive
                    && candidate.OwnerPlayer == _aiPlayer
                    && candidate.Type == type)
                {
                    building = candidate;
                    return true;
                }
            }

            building = default;
            return false;
        }

        private bool TryFindMainBase(
            World world,
            int player,
            out BuildingState building)
        {
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState candidate = world.GetBuildingAt(i);
                if (candidate.IsAlive
                    && candidate.OwnerPlayer == player
                    && candidate.Type == BuildingType.MainBase)
                {
                    building = candidate;
                    return true;
                }
            }

            building = default;
            return false;
        }

        private bool TryFindAnyEnemyBuilding(
            World world,
            out BuildingState building)
        {
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState candidate = world.GetBuildingAt(i);
                if (candidate.IsAlive && candidate.OwnerPlayer == _enemyPlayer)
                {
                    building = candidate;
                    return true;
                }
            }

            building = default;
            return false;
        }

        private bool TryFindAnyEnemyUnit(World world, out UnitState unit)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState candidate = units[i];
                if (candidate.IsAlive && candidate.OwnerPlayer == _enemyPlayer)
                {
                    unit = candidate;
                    return true;
                }
            }

            unit = default;
            return false;
        }
    }
}

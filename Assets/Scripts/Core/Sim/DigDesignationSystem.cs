using System;
using System.Collections.Generic;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;

namespace PvpRts.Core.Sim
{
    /// Назначения на раскопку и авто-распределение свободных рабочих.
    /// Игрок задаёт область, система резервирует клетки за ближайшими рабочими.
    public sealed class DigDesignationSystem : ISimSystem
    {
        private const int MaxAssignAttempts = 8;

        private readonly TerrainGrid _grid;
        private readonly TerrainDigPlanner _planner;
        private readonly UnitDefinitionCatalog _catalog;
        private readonly MiningRates _miningRates;
        private readonly bool[] _designated;
        private readonly int[] _ownerByCell;
        private readonly int[] _listIndexByCell;
        private readonly int[] _diggerCountByCell;
        private readonly bool[] _veinVisited;
        private readonly bool[] _pendingUnknown;
        private readonly List<int> _designatedCells = new List<int>();
        private readonly List<int> _attemptedCells = new List<int>(MaxAssignAttempts);
        private readonly List<int> _veinQueue = new List<int>(256);
        private readonly List<TerrainPathStep> _scratchPath = new List<TerrainPathStep>(64);
        private int _version;
        private FogOfWar _fog;

        public int DesignationCount
        {
            get { return _designatedCells.Count; }
        }

        public int Version
        {
            get { return _version; }
        }

        /// Подключает туман войны: клетки в тумане можно размечать, но разметка
        /// на пустой/неразрушимой клетке снимается, как только она разведана.
        public void SetFog(FogOfWar fog)
        {
            _fog = fog;
        }

        public bool IsDesignated(int cellX, int cellY)
        {
            if (!_grid.InBounds(cellX, cellY))
            {
                return false;
            }

            return _designated[_grid.IndexOf(cellX, cellY)];
        }

        public int GetDiggerCount(int cellX, int cellY)
        {
            if (!_grid.InBounds(cellX, cellY))
            {
                return 0;
            }

            return _diggerCountByCell[_grid.IndexOf(cellX, cellY)];
        }

        public bool TryAssignUnit(
            World world,
            EntityId unitId,
            int cellX,
            int cellY)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (!world.TryGetUnit(unitId, out UnitState unit)
                || !unit.IsAlive
                || !_grid.InBounds(cellX, cellY))
            {
                return false;
            }

            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            if (!definition.CanDig)
            {
                return false;
            }

            int cell = _grid.IndexOf(cellX, cellY);
            if (!_designated[cell] || _ownerByCell[cell] != unit.OwnerPlayer)
            {
                return false;
            }

            if (unit.Order.Type == UnitOrderType.Dig
                && unit.Order.CellX == cellX
                && unit.Order.CellY == cellY)
            {
                ref UnitState sameTask = ref world.GetUnitRef(unitId);
                sameTask.AssignedDigOrder = unit.Order;
                return true;
            }

            ref UnitState unitRef = ref world.GetUnitRef(unitId);
            unitRef.Order = new UnitOrder(UnitOrderType.Dig, cellX, cellY);
            unitRef.AssignedDigOrder = unitRef.Order;
            unitRef.Activity = UnitActivity.Idle;
            unitRef.TargetCellX = cellX;
            unitRef.TargetCellY = cellY;
            unitRef.PathIndex = 0;
            unitRef.MoveProgress = 0f;
            unitRef.DigProgress = 0f;
            unitRef.IsTunneling = false;
            unitRef.DigCellX = -1;
            unitRef.DigCellY = -1;
            unitRef.DigTargetType = _grid.GetCell(cellX, cellY);
            unitRef.IsHauling = false;
            return true;
        }

        public DigDesignationSystem(
            TerrainGrid grid,
            TerrainDigPlanner planner,
            UnitDefinitionCatalog catalog,
            MiningRates miningRates)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _miningRates = miningRates ?? throw new ArgumentNullException(nameof(miningRates));

            _designated = new bool[grid.CellCount];
            _ownerByCell = new int[grid.CellCount];
            _listIndexByCell = new int[grid.CellCount];
            _diggerCountByCell = new int[grid.CellCount];
            _veinVisited = new bool[grid.CellCount];
            _pendingUnknown = new bool[grid.CellCount];

            for (int i = 0; i < _ownerByCell.Length; i++)
            {
                _ownerByCell[i] = -1;
                _listIndexByCell[i] = -1;
            }
        }

        public int DesignateCells(int ownerPlayer, IReadOnlyList<int> cells)
        {
            if (ownerPlayer < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ownerPlayer));
            }

            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            int added = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int cell = cells[i];
                if (cell < 0 || cell >= _grid.CellCount || _designated[cell])
                {
                    continue;
                }

                int x = cell % _grid.Width;
                int y = cell / _grid.Width;
                bool diggable = _grid.IsDiggable(x, y);
                if (!diggable && IsRevealed(ownerPlayer, x, y))
                {
                    continue;
                }

                AddDesignation(ownerPlayer, cell, !diggable);
                added++;
            }

            if (added > 0)
            {
                _version++;
            }

            return added;
        }

        public int CancelCells(World world, IReadOnlyList<int> cells)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            int removed = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int cell = cells[i];
                if (cell < 0 || cell >= _grid.CellCount || !_designated[cell])
                {
                    continue;
                }

                int listIndex = _listIndexByCell[cell];
                if (listIndex < 0)
                {
                    continue;
                }

                RemoveDesignationAt(world, listIndex);
                removed++;
            }

            return removed;
        }

        public void CopyDesignatedCellsIn(IReadOnlyList<int> cells, List<int> buffer)
        {
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            buffer.Clear();
            for (int i = 0; i < cells.Count; i++)
            {
                int cell = cells[i];
                if (cell >= 0 && cell < _grid.CellCount && _designated[cell])
                {
                    buffer.Add(cell);
                }
            }
        }

        public int DesignateArea(int ownerPlayer, int minX, int minY, int maxX, int maxY)
        {
            if (ownerPlayer < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ownerPlayer));
            }

            NormalizeArea(ref minX, ref minY, ref maxX, ref maxY);
            int added = 0;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int cell = _grid.IndexOf(x, y);
                    if (_designated[cell])
                    {
                        continue;
                    }

                    bool diggable = _grid.IsDiggable(x, y);
                    if (!diggable && IsRevealed(ownerPlayer, x, y))
                    {
                        continue;
                    }

                    AddDesignation(ownerPlayer, cell, !diggable);
                    added++;
                }
            }

            if (added > 0)
            {
                _version++;
            }

            return added;
        }

        public int CancelArea(World world, int minX, int minY, int maxX, int maxY)
        {
            NormalizeArea(ref minX, ref minY, ref maxX, ref maxY);
            int removed = 0;

            for (int i = _designatedCells.Count - 1; i >= 0; i--)
            {
                int cell = _designatedCells[i];
                int x = cell % _grid.Width;
                int y = cell / _grid.Width;
                if (x < minX || x > maxX || y < minY || y > maxY)
                {
                    continue;
                }

                RemoveDesignationAt(world, i);
                removed++;
            }

            return removed;
        }

        public int CancelAll(World world)
        {
            int removed = 0;

            for (int i = _designatedCells.Count - 1; i >= 0; i--)
            {
                RemoveDesignationAt(world, i);
                removed++;
            }

            return removed;
        }

        public void CopyDesignatedCells(List<int> buffer)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            buffer.Clear();
            buffer.AddRange(_designatedCells);
        }

        /// Назначает свободному рабочему ближайшую доступную задачу.
        public bool TryAssignNearestTask(World world, EntityId unitId)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (!world.TryGetUnit(unitId, out UnitState unit)
                || !unit.IsAlive
                || unit.Order.HasOrder
                || unit.CargoAmount > 0
                || unit.BehaviorMode == WorkerBehaviorMode.Manual)
            {
                return false;
            }

            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            if (!definition.CanDig)
            {
                return false;
            }

            return TryAssignNearest(world, unit);
        }

        public bool HasCompatibleDesignation(World world, UnitState unit)
        {
            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            int cargoCapacity = world.Modifiers.GetCargoCapacity(
                unit.OwnerPlayer,
                definition.CargoCapacity);
            if (!definition.CanDig
                || unit.CargoAmount >= cargoCapacity
                || unit.BehaviorMode == WorkerBehaviorMode.Manual)
            {
                return false;
            }

            for (int i = 0; i < _designatedCells.Count; i++)
            {
                int cell = _designatedCells[i];
                if (_ownerByCell[cell] != unit.OwnerPlayer
                    || _diggerCountByCell[cell] > 0)
                {
                    continue;
                }

                int x = cell % _grid.Width;
                int y = cell / _grid.Width;
                bool[] blocked = world.Occupancy != null
                    ? world.Occupancy.GetBlockedMask(definition.Size)
                    : null;
                if (IsCargoCompatible(unit, x, y)
                    && _planner.TryPlan(unit, x, y, _scratchPath, blocked))
                {
                    return true;
                }
            }

            return false;
        }

        public void Tick(World world)
        {
            HandleLostDigTargets(world);
            CleanupAssignments(world);

            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || unit.Order.HasOrder
                    || unit.BehaviorMode == WorkerBehaviorMode.Manual
                    || !_catalog.Get(unit.DefinitionIndex).CanDig)
                {
                    continue;
                }

                TryAssignNearest(world, unit);
            }
        }

        private void HandleLostDigTargets(World world)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive || unit.Order.Type != UnitOrderType.Dig)
                {
                    continue;
                }

                if (_grid.InBounds(unit.Order.CellX, unit.Order.CellY)
                    && _grid.IsDiggable(unit.Order.CellX, unit.Order.CellY))
                {
                    continue;
                }

                HandleLostDigTarget(world, unit);
            }
        }

        private void HandleLostDigTarget(World world, UnitState unit)
        {
            if (unit.BehaviorMode == WorkerBehaviorMode.Manual)
            {
                ref UnitState manual = ref world.GetUnitRef(unit.Id);
                manual.Order = UnitOrder.None;
                manual.PreviousOrder = UnitOrder.None;
                manual.AssignedDigOrder = UnitOrder.None;
                manual.Activity = UnitActivity.Idle;
                manual.DigTargetType = TerrainCellType.Empty;
                manual.DigCellX = -1;
                manual.DigCellY = -1;
                return;
            }

            if (TryFindNearestDesignatedVeinCell(unit, out int targetX, out int targetY)
                && TryAssignUnit(world, unit.Id, targetX, targetY))
            {
                return;
            }

            if (UnitOrderHelper.TryRestorePreviousOrder(world, _grid, unit.Id))
            {
                return;
            }

            ref UnitState unitRef = ref world.GetUnitRef(unit.Id);
            unitRef.Order = UnitOrder.None;
            unitRef.PreviousOrder = UnitOrder.None;
            unitRef.AssignedDigOrder = UnitOrder.None;
            unitRef.Activity = UnitActivity.Idle;
            unitRef.DigTargetType = TerrainCellType.Empty;
            unitRef.DigCellX = -1;
            unitRef.DigCellY = -1;
        }

        private bool TryFindNearestDesignatedVeinCell(
            UnitState unit,
            out int targetX,
            out int targetY)
        {
            targetX = -1;
            targetY = -1;

            TerrainCellType veinType = unit.DigTargetType;
            if (veinType != TerrainCellType.GoldVein
                && veinType != TerrainCellType.MetalVein)
            {
                return false;
            }

            _veinQueue.Clear();
            EnqueueVeinNeighbors(unit.Order.CellX, unit.Order.CellY, veinType);

            int bestDistance = int.MaxValue;
            int bestCell = -1;
            for (int i = 0; i < _veinQueue.Count; i++)
            {
                int cell = _veinQueue[i];
                int x = cell % _grid.Width;
                int y = cell / _grid.Width;

                if (_designated[cell] && _ownerByCell[cell] == unit.OwnerPlayer)
                {
                    int distance = TerrainHex.Distance(unit.CellX, unit.CellY, x, y);
                    if (distance < bestDistance
                        || (distance == bestDistance && (bestCell < 0 || cell < bestCell)))
                    {
                        bestDistance = distance;
                        bestCell = cell;
                    }
                }

                EnqueueVeinNeighbors(x, y, veinType);
            }

            for (int i = 0; i < _veinQueue.Count; i++)
            {
                _veinVisited[_veinQueue[i]] = false;
            }

            if (bestCell < 0)
            {
                return false;
            }

            targetX = bestCell % _grid.Width;
            targetY = bestCell / _grid.Width;
            return true;
        }

        private void EnqueueVeinNeighbors(int cellX, int cellY, TerrainCellType veinType)
        {
            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                _grid.GetNeighbor(cellX, cellY, direction, out int x, out int y);
                if (!_grid.InBounds(x, y) || _grid.GetCell(x, y) != veinType)
                {
                    continue;
                }

                int cell = _grid.IndexOf(x, y);
                if (_veinVisited[cell])
                {
                    continue;
                }

                _veinVisited[cell] = true;
                _veinQueue.Add(cell);
            }
        }

        private void CleanupAssignments(World world)
        {
            for (int i = _designatedCells.Count - 1; i >= 0; i--)
            {
                int cell = _designatedCells[i];
                int x = cell % _grid.Width;
                int y = cell / _grid.Width;

                if (!_grid.IsDiggable(x, y)
                    && (!_pendingUnknown[cell] || IsRevealed(_ownerByCell[cell], x, y)))
                {
                    RemoveDesignationAt(world, i);
                }
            }

            for (int i = 0; i < _designatedCells.Count; i++)
            {
                _diggerCountByCell[_designatedCells[i]] = 0;
            }

            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || unit.Order.Type != UnitOrderType.Dig
                    || !_grid.InBounds(unit.Order.CellX, unit.Order.CellY))
                {
                    continue;
                }

                int cell = _grid.IndexOf(unit.Order.CellX, unit.Order.CellY);
                if (_designated[cell] && _ownerByCell[cell] == unit.OwnerPlayer)
                {
                    _diggerCountByCell[cell]++;
                }
            }
        }

        private bool TryAssignNearest(World world, UnitState unit)
        {
            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            int cargoCapacity = world.Modifiers.GetCargoCapacity(
                unit.OwnerPlayer,
                definition.CargoCapacity);
            if (unit.CargoAmount >= cargoCapacity)
            {
                return false;
            }

            _attemptedCells.Clear();
            int maxAttempts = Math.Min(MaxAssignAttempts, _designatedCells.Count);

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                int bestCell = -1;
                int bestDistance = int.MaxValue;

                for (int i = 0; i < _designatedCells.Count; i++)
                {
                    int cell = _designatedCells[i];
                    if (_diggerCountByCell[cell] > 0
                        || _ownerByCell[cell] != unit.OwnerPlayer
                        || _attemptedCells.Contains(cell))
                    {
                        continue;
                    }

                    int x = cell % _grid.Width;
                    int y = cell / _grid.Width;
                    if (!IsCargoCompatible(unit, x, y))
                    {
                        continue;
                    }

                    int distance = TerrainHex.Distance(unit.CellX, unit.CellY, x, y);

                    if (distance < bestDistance
                        || (distance == bestDistance && (bestCell < 0 || cell < bestCell)))
                    {
                        bestDistance = distance;
                        bestCell = cell;
                    }
                }

                if (bestCell < 0)
                {
                    return false;
                }

                _attemptedCells.Add(bestCell);
                int targetX = bestCell % _grid.Width;
                int targetY = bestCell / _grid.Width;

                bool[] blocked = world.Occupancy != null
                    ? world.Occupancy.GetBlockedMask(definition.Size)
                    : null;
                if (!_planner.TryPlan(
                        unit,
                        targetX,
                        targetY,
                        _scratchPath,
                        blocked))
                {
                    continue;
                }

                if (!TryAssignUnit(world, unit.Id, targetX, targetY))
                {
                    continue;
                }

                world.GetUnitRef(unit.Id).PreviousOrder = UnitOrder.None;
                _diggerCountByCell[bestCell]++;
                return true;
            }

            return false;
        }

        private bool IsCargoCompatible(
            UnitState unit,
            int cellX,
            int cellY)
        {
            if (unit.CargoAmount == 0)
            {
                return true;
            }

            ResourceType target = _miningRates.GetResource(
                _grid.GetCell(cellX, cellY));
            return target == unit.CargoType;
        }

        private bool IsRevealed(int ownerPlayer, int cellX, int cellY)
        {
            return _fog == null || _fog.IsExplored(ownerPlayer, cellX, cellY);
        }

        private void AddDesignation(int ownerPlayer, int cell, bool pendingUnknown)
        {
            _designated[cell] = true;
            _ownerByCell[cell] = ownerPlayer;
            _pendingUnknown[cell] = pendingUnknown;
            _listIndexByCell[cell] = _designatedCells.Count;
            _designatedCells.Add(cell);
        }

        private void RemoveDesignationAt(World world, int listIndex)
        {
            int cell = _designatedCells[listIndex];
            int cellX = cell % _grid.Width;
            int cellY = cell / _grid.Width;
            ClearAssignmentsForCell(world, cellX, cellY);
            _designated[cell] = false;
            _ownerByCell[cell] = -1;
            _pendingUnknown[cell] = false;
            _listIndexByCell[cell] = -1;

            int lastIndex = _designatedCells.Count - 1;
            if (listIndex != lastIndex)
            {
                int lastCell = _designatedCells[lastIndex];
                _designatedCells[listIndex] = lastCell;
                _listIndexByCell[lastCell] = listIndex;
            }

            _designatedCells.RemoveAt(lastIndex);
            _version++;
        }

        private static void ClearAssignmentsForCell(World world, int cellX, int cellY)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive)
                {
                    continue;
                }

                bool orderMatches = unit.Order.Type == UnitOrderType.Dig
                    && unit.Order.CellX == cellX
                    && unit.Order.CellY == cellY;
                bool assignedMatches = unit.AssignedDigOrder.Type == UnitOrderType.Dig
                    && unit.AssignedDigOrder.CellX == cellX
                    && unit.AssignedDigOrder.CellY == cellY;
                if (!orderMatches && !assignedMatches)
                {
                    continue;
                }

                ref UnitState unitRef = ref world.GetUnitRef(unit.Id);
                if (orderMatches)
                {
                    unitRef.Order = UnitOrder.None;
                }

                if (assignedMatches)
                {
                    unitRef.AssignedDigOrder = UnitOrder.None;
                }
            }
        }

        private void NormalizeArea(ref int minX, ref int minY, ref int maxX, ref int maxY)
        {
            if (minX > maxX)
            {
                int temp = minX;
                minX = maxX;
                maxX = temp;
            }

            if (minY > maxY)
            {
                int temp = minY;
                minY = maxY;
                maxY = temp;
            }

            minX = Math.Max(0, minX);
            minY = Math.Max(0, minY);
            maxX = Math.Min(_grid.Width - 1, maxX);
            maxY = Math.Min(_grid.Height - 1, maxY);
        }
    }
}

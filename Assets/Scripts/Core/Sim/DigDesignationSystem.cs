using System;
using System.Collections.Generic;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Назначения на раскопку и авто-распределение свободных рабочих.
    /// Игрок задаёт область, система резервирует клетки за ближайшими рабочими.
    /// </summary>
    public sealed class DigDesignationSystem : ISimSystem
    {
        private const int MaxAssignAttempts = 8;

        private readonly TerrainGrid _grid;
        private readonly TerrainDigPlanner _planner;
        private readonly UnitDefinitionCatalog _catalog;
        private readonly ResourceYield _yield;
        private readonly bool[] _designated;
        private readonly int[] _ownerByCell;
        private readonly int[] _listIndexByCell;
        private readonly List<int> _designatedCells = new List<int>();
        private readonly EntityId[] _unitByCell;
        private readonly List<int> _attemptedCells = new List<int>(MaxAssignAttempts);
        private readonly List<TerrainPathStep> _scratchPath = new List<TerrainPathStep>(64);
        private int[] _cellByEntity;
        private int _version;

        public int DesignationCount
        {
            get { return _designatedCells.Count; }
        }

        public int Version
        {
            get { return _version; }
        }

        public DigDesignationSystem(
            TerrainGrid grid,
            TerrainDigPlanner planner,
            UnitDefinitionCatalog catalog,
            ResourceYield resourceYield)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _yield = resourceYield ?? throw new ArgumentNullException(nameof(resourceYield));

            _designated = new bool[grid.CellCount];
            _ownerByCell = new int[grid.CellCount];
            _listIndexByCell = new int[grid.CellCount];
            _unitByCell = new EntityId[grid.CellCount];
            _cellByEntity = new int[256];

            for (int i = 0; i < _ownerByCell.Length; i++)
            {
                _ownerByCell[i] = -1;
                _listIndexByCell[i] = -1;
            }

            for (int i = 0; i < _unitByCell.Length; i++)
            {
                _unitByCell[i] = EntityId.Invalid;
            }

            for (int i = 0; i < _cellByEntity.Length; i++)
            {
                _cellByEntity[i] = -1;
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
                if (!_grid.IsDiggable(x, y))
                {
                    continue;
                }

                AddDesignation(ownerPlayer, cell);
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
                    if (_designated[cell] || !_grid.IsDiggable(x, y))
                    {
                        continue;
                    }

                    AddDesignation(ownerPlayer, cell);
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

        public bool HasCompatibleDesignation(UnitState unit)
        {
            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            if (unit.CargoAmount >= definition.CargoCapacity)
            {
                return false;
            }

            for (int i = 0; i < _designatedCells.Count; i++)
            {
                int cell = _designatedCells[i];
                if (_ownerByCell[cell] != unit.OwnerPlayer || _unitByCell[cell].IsValid)
                {
                    continue;
                }

                int x = cell % _grid.Width;
                int y = cell / _grid.Width;
                if (IsCargoCompatible(unit, definition, x, y)
                    && _planner.TryPlan(unit, x, y, _scratchPath))
                {
                    return true;
                }
            }

            return false;
        }

        public void Tick(World world)
        {
            EnsureEntityCapacity(world);
            CleanupAssignments(world);

            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || unit.Order.HasOrder
                    || unit.Type != UnitType.Worker
                    || IsAssigned(unit.Id))
                {
                    continue;
                }

                TryAssignNearest(world, unit);
            }
        }

        private void CleanupAssignments(World world)
        {
            for (int i = _designatedCells.Count - 1; i >= 0; i--)
            {
                int cell = _designatedCells[i];
                int x = cell % _grid.Width;
                int y = cell / _grid.Width;

                if (!_grid.IsDiggable(x, y))
                {
                    RemoveDesignationAt(world, i);
                    continue;
                }

                EntityId assigned = _unitByCell[cell];
                if (!assigned.IsValid)
                {
                    continue;
                }

                if (!world.TryGetUnit(assigned, out UnitState unit)
                    || unit.Order.Type != UnitOrderType.Dig
                    || unit.Order.CellX != x
                    || unit.Order.CellY != y)
                {
                    ClearAssignment(world, cell);
                }
            }
        }

        private bool TryAssignNearest(World world, UnitState unit)
        {
            UnitDefinition definition = _catalog.Get(unit.DefinitionIndex);
            if (unit.CargoAmount >= definition.CargoCapacity)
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
                    if (_unitByCell[cell].IsValid
                        || _ownerByCell[cell] != unit.OwnerPlayer
                        || _attemptedCells.Contains(cell))
                    {
                        continue;
                    }

                    int x = cell % _grid.Width;
                    int y = cell / _grid.Width;
                    if (!IsCargoCompatible(unit, definition, x, y))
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

                if (!_planner.TryPlan(unit, targetX, targetY, _scratchPath))
                {
                    continue;
                }

                ref UnitState unitRef = ref world.GetUnitRef(unit.Id);
                unitRef.Order = new UnitOrder(UnitOrderType.Dig, targetX, targetY);
                _unitByCell[bestCell] = unit.Id;
                _cellByEntity[unit.Id.Index] = bestCell;
                return true;
            }

            return false;
        }

        private bool IsCargoCompatible(
            UnitState unit,
            UnitDefinition definition,
            int cellX,
            int cellY)
        {
            if (unit.CargoAmount == 0)
            {
                return true;
            }

            ResourceType target = _yield.GetResource(_grid.GetCell(cellX, cellY));
            if (target != ResourceType.None && target != unit.CargoType)
            {
                return false;
            }

            return unit.CargoAmount + _yield.GetAmount(target) <= definition.CargoCapacity;
        }

        private bool IsAssigned(EntityId id)
        {
            if (id.Index < 0 || id.Index >= _cellByEntity.Length)
            {
                return false;
            }

            int cell = _cellByEntity[id.Index];
            return cell >= 0
                && cell < _designated.Length
                && _designated[cell]
                && _unitByCell[cell] == id;
        }

        private void AddDesignation(int ownerPlayer, int cell)
        {
            _designated[cell] = true;
            _ownerByCell[cell] = ownerPlayer;
            _listIndexByCell[cell] = _designatedCells.Count;
            _designatedCells.Add(cell);
        }

        private void RemoveDesignationAt(World world, int listIndex)
        {
            int cell = _designatedCells[listIndex];
            ClearAssignment(world, cell);
            _designated[cell] = false;
            _ownerByCell[cell] = -1;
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

        private void ClearAssignment(World world, int cell)
        {
            EntityId assigned = _unitByCell[cell];
            if (!assigned.IsValid)
            {
                return;
            }

            _unitByCell[cell] = EntityId.Invalid;
            if (assigned.Index >= 0 && assigned.Index < _cellByEntity.Length)
            {
                _cellByEntity[assigned.Index] = -1;
            }

            if (world.TryGetUnit(assigned, out UnitState unit)
                && unit.Order.Type == UnitOrderType.Dig)
            {
                int x = cell % _grid.Width;
                int y = cell / _grid.Width;
                if (unit.Order.CellX == x && unit.Order.CellY == y)
                {
                    ref UnitState unitRef = ref world.GetUnitRef(assigned);
                    unitRef.Order = UnitOrder.None;
                }
            }
        }

        private void EnsureEntityCapacity(World world)
        {
            if (world.EntityCapacity <= _cellByEntity.Length)
            {
                return;
            }

            int capacity = _cellByEntity.Length;
            while (capacity < world.EntityCapacity)
            {
                capacity *= 2;
            }

            int previous = _cellByEntity.Length;
            Array.Resize(ref _cellByEntity, capacity);
            for (int i = previous; i < capacity; i++)
            {
                _cellByEntity[i] = -1;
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

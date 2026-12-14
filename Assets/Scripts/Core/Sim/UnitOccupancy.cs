using System;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Занятость клеток юнитами. Мелкие юниты делят клетку до трёх,
    /// крупная техника занимает клетку одна, huge-юниты — несколько клеток.
    public sealed class UnitOccupancy
    {
        public const int SmallUnitsPerCell = 3;

        private readonly TerrainGrid _grid;
        private readonly byte[] _small;
        private readonly byte[] _large;
        private readonly bool[] _blockedSmall;
        private readonly bool[] _blockedLarge;
        private readonly bool[] _structures;

        public UnitOccupancy(TerrainGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _small = new byte[grid.CellCount];
            _large = new byte[grid.CellCount];
            _blockedSmall = new bool[grid.CellCount];
            _blockedLarge = new bool[grid.CellCount];
            _structures = new bool[grid.CellCount];
        }

        public void Rebuild(
            World world,
            UnitDefinitionCatalog catalog,
            BuildingDefinitionCatalog buildingCatalog = null)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            Array.Clear(_small, 0, _small.Length);
            Array.Clear(_large, 0, _large.Length);
            Array.Clear(_blockedSmall, 0, _blockedSmall.Length);
            Array.Clear(_blockedLarge, 0, _blockedLarge.Length);
            Array.Clear(_structures, 0, _structures.Length);

            ReadOnlySpan<BuildingState> buildings = world.Buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState building = buildings[i];
                if (!building.IsAlive
                    || !_grid.InBounds(building.CellX, building.CellY))
                {
                    continue;
                }

                BuildingDefinition definition = null;
                if (buildingCatalog != null
                    && (uint)building.DefinitionIndex < (uint)buildingCatalog.Count)
                {
                    definition = buildingCatalog.Get(building.DefinitionIndex);
                }

                int cellCount = definition != null
                    ? BuildingFootprint.GetCellCount(definition)
                    : 1;
                for (int footprintIndex = 0; footprintIndex < cellCount; footprintIndex++)
                {
                    int cellX;
                    int cellY;
                    if (definition != null)
                    {
                        BuildingFootprint.GetCell(
                            definition,
                            building.CellX,
                            building.CellY,
                            footprintIndex,
                            out cellX,
                            out cellY);
                    }
                    else
                    {
                        cellX = building.CellX;
                        cellY = building.CellY;
                    }

                    if (!_grid.InBounds(cellX, cellY))
                    {
                        continue;
                    }

                    int cell = cellY * _grid.Width + cellX;
                    _structures[cell] = true;
                    UpdateMasks(cell);
                }
            }

            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (!unit.IsAlive
                    || (uint)unit.DefinitionIndex >= (uint)catalog.Count)
                {
                    continue;
                }

                AddUnit(catalog.Get(unit.DefinitionIndex), unit.CellX, unit.CellY);
            }

            for (int i = 0; i < _small.Length; i++)
            {
                UpdateMasks(i);
            }
        }

        public void Register(
            UnitDefinition definition,
            int cellX,
            int cellY)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            AddUnit(definition, cellX, cellY);
        }

        public bool CanOccupy(UnitDefinition definition, int cellX, int cellY)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            int radius = definition.FootprintRadiusCells;
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (TerrainHex.Distance(0, 0, dx, dy) > radius)
                    {
                        continue;
                    }

                    int x = cellX + dx;
                    int y = cellY + dy;
                    if (!_grid.InBounds(x, y))
                    {
                        return false;
                    }

                    int cell = y * _grid.Width + x;
                    if (_structures[cell])
                    {
                        return false;
                    }

                    if (definition.Size == UnitSize.Small)
                    {
                        if (_large[cell] > 0
                            || _small[cell] >= SmallUnitsPerCell)
                        {
                            return false;
                        }
                    }
                    else if (_large[cell] > 0 || _small[cell] > 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public bool CanOccupyForUnit(
            UnitDefinition definition,
            in UnitState unit,
            int cellX,
            int cellY)
        {
            if (unit.CellX == cellX && unit.CellY == cellY)
            {
                return true;
            }

            return CanOccupy(definition, cellX, cellY);
        }

        public bool FindNearestFreeCell(
            UnitDefinition definition,
            int preferredX,
            int preferredY,
            int maxRadius,
            out int cellX,
            out int cellY)
        {
            cellX = preferredX;
            cellY = preferredY;

            if (_grid.InBounds(preferredX, preferredY)
                && _grid.IsWalkable(preferredX, preferredY)
                && CanOccupy(definition, preferredX, preferredY))
            {
                return true;
            }

            int bestDistance = int.MaxValue;
            bool found = false;
            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        int x = preferredX + dx;
                        int y = preferredY + dy;
                        if (!_grid.InBounds(x, y)
                            || !_grid.IsWalkable(x, y)
                            || !CanOccupy(definition, x, y))
                        {
                            continue;
                        }

                        int distance = TerrainHex.Distance(
                            preferredX,
                            preferredY,
                            x,
                            y);
                        if (distance < bestDistance
                            || (distance == bestDistance
                                && (y < cellY || (y == cellY && x < cellX))))
                        {
                            bestDistance = distance;
                            cellX = x;
                            cellY = y;
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    return true;
                }
            }

            return false;
        }

        public bool[] GetBlockedMask(UnitSize size)
        {
            return size == UnitSize.Small ? _blockedSmall : _blockedLarge;
        }

        public int GetSmallCount(int cellX, int cellY)
        {
            if (!_grid.InBounds(cellX, cellY))
            {
                return 0;
            }

            return _small[cellY * _grid.Width + cellX];
        }

        public int GetLargeCount(int cellX, int cellY)
        {
            if (!_grid.InBounds(cellX, cellY))
            {
                return 0;
            }

            return _large[cellY * _grid.Width + cellX];
        }

        private void AddUnit(UnitDefinition definition, int cellX, int cellY)
        {
            int radius = definition.FootprintRadiusCells;
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (TerrainHex.Distance(0, 0, dx, dy) > radius)
                    {
                        continue;
                    }

                    int x = cellX + dx;
                    int y = cellY + dy;
                    if (!_grid.InBounds(x, y))
                    {
                        continue;
                    }

                    int cell = y * _grid.Width + x;
                    if (definition.Size == UnitSize.Small)
                    {
                        _small[cell]++;
                    }
                    else
                    {
                        _large[cell]++;
                    }

                    UpdateMasks(cell);
                }
            }
        }

        private void UpdateMasks(int cell)
        {
            _blockedSmall[cell] = _structures[cell]
                || _large[cell] > 0
                || _small[cell] >= SmallUnitsPerCell;
            _blockedLarge[cell] = _structures[cell]
                || _large[cell] > 0
                || _small[cell] > 0;
        }
    }
}

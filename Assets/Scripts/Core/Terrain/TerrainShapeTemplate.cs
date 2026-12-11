using System;
using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    internal readonly struct TerrainOffset
    {
        public int X { get; }
        public int Y { get; }

        public TerrainOffset(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// Шаблон органической формы: набор смещений от центра.
    /// Форма растёт от маленького диска случайными шагами, поэтому получается неровной,
    /// но всегда связной. Один шаблон можно поворачивать на 90° для симметрии игроков.
    /// </summary>
    internal sealed class TerrainShapeTemplate
    {
        private readonly TerrainOffset[] _offsets;

        public IReadOnlyList<TerrainOffset> Offsets
        {
            get { return _offsets; }
        }

        public int Radius { get; }

        private TerrainShapeTemplate(TerrainOffset[] offsets, int radius)
        {
            _offsets = offsets;
            Radius = radius;
        }

        public static TerrainShapeTemplate CreateOrganic(
            DeterministicRandom random,
            int minRadius,
            int maxRadius,
            int targetCells)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            if (minRadius < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(minRadius));
            }

            if (maxRadius < minRadius)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRadius));
            }

            int size = maxRadius * 2 + 1;
            int maxCells = size * size;
            targetCells = Math.Max(1, Math.Min(targetCells, maxCells));

            var filled = new bool[maxCells];
            var frontier = new List<int>(maxCells);
            var seedCells = new List<int>(maxCells);

            int center = maxRadius;
            int minRadiusSquared = minRadius * minRadius;

            for (int y = -minRadius; y <= minRadius; y++)
            {
                for (int x = -minRadius; x <= minRadius; x++)
                {
                    if (x * x + y * y > minRadiusSquared)
                    {
                        continue;
                    }

                    int index = (center + y) * size + (center + x);
                    if (filled[index])
                    {
                        continue;
                    }

                    filled[index] = true;
                    seedCells.Add(index);
                }
            }

            AddFrontier(seedCells, filled, frontier, size, center, maxRadius);

            int maxRadiusSquared = maxRadius * maxRadius;
            while (seedCells.Count < targetCells && frontier.Count > 0)
            {
                int pick = random.NextInt(0, frontier.Count);
                int index = frontier[pick];
                frontier[pick] = frontier[frontier.Count - 1];
                frontier.RemoveAt(frontier.Count - 1);

                if (filled[index])
                {
                    continue;
                }

                int x = index % size - center;
                int y = index / size - center;
                if (x * x + y * y > maxRadiusSquared)
                {
                    continue;
                }

                filled[index] = true;
                seedCells.Add(index);
                AddNeighbors(index, filled, frontier, size, center, maxRadiusSquared);
            }

            var offsets = new List<TerrainOffset>(seedCells.Count);
            for (int i = 0; i < filled.Length; i++)
            {
                if (!filled[i])
                {
                    continue;
                }

                offsets.Add(new TerrainOffset(i % size - center, i / size - center));
            }

            return new TerrainShapeTemplate(offsets.ToArray(), maxRadius);
        }

        public TerrainShapeTemplate Rotate(int quarterTurns)
        {
            int turns = ((quarterTurns % 4) + 4) % 4;
            if (turns == 0)
            {
                return this;
            }

            var offsets = new TerrainOffset[_offsets.Length];
            for (int i = 0; i < _offsets.Length; i++)
            {
                int x = _offsets[i].X;
                int y = _offsets[i].Y;
                for (int turn = 0; turn < turns; turn++)
                {
                    int temp = x;
                    x = -y;
                    y = temp;
                }

                offsets[i] = new TerrainOffset(x, y);
            }

            return new TerrainShapeTemplate(offsets, Radius);
        }

        public bool Fits(TerrainGrid grid, int centerX, int centerY, int margin)
        {
            for (int i = 0; i < _offsets.Length; i++)
            {
                if (!FitsCell(grid, centerX + _offsets[i].X, centerY + _offsets[i].Y, margin))
                {
                    return false;
                }
            }

            return true;
        }

        public bool Fits(
            TerrainGrid grid,
            int centerX,
            int centerY,
            int margin,
            HashSet<int> reserved)
        {
            for (int i = 0; i < _offsets.Length; i++)
            {
                int x = centerX + _offsets[i].X;
                int y = centerY + _offsets[i].Y;
                if (!FitsCell(grid, x, y, margin))
                {
                    return false;
                }

                for (int dy = -margin; dy <= margin; dy++)
                {
                    for (int dx = -margin; dx <= margin; dx++)
                    {
                        if (reserved.Contains(grid.IndexOf(x + dx, y + dy)))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        public void Reserve(
            TerrainGrid grid,
            int centerX,
            int centerY,
            int margin,
            HashSet<int> reserved)
        {
            for (int i = 0; i < _offsets.Length; i++)
            {
                int x = centerX + _offsets[i].X;
                int y = centerY + _offsets[i].Y;
                for (int dy = -margin; dy <= margin; dy++)
                {
                    for (int dx = -margin; dx <= margin; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;
                        if (grid.InBounds(nx, ny))
                        {
                            reserved.Add(grid.IndexOf(nx, ny));
                        }
                    }
                }
            }
        }

        public void Carve(TerrainGrid grid, int centerX, int centerY)
        {
            for (int i = 0; i < _offsets.Length; i++)
            {
                int x = centerX + _offsets[i].X;
                int y = centerY + _offsets[i].Y;
                if (grid.InBounds(x, y) && grid.GetCell(x, y) != TerrainCellType.Bedrock)
                {
                    grid.SetCell(x, y, TerrainCellType.Empty);
                }
            }
        }

        public void Paint(TerrainGrid grid, int centerX, int centerY, TerrainCellType type)
        {
            for (int i = 0; i < _offsets.Length; i++)
            {
                int x = centerX + _offsets[i].X;
                int y = centerY + _offsets[i].Y;
                if (grid.InBounds(x, y) && grid.GetCell(x, y) == TerrainCellType.Earth)
                {
                    grid.SetCell(x, y, type);
                }
            }
        }

        private static bool FitsCell(TerrainGrid grid, int x, int y, int margin)
        {
            for (int dy = -margin; dy <= margin; dy++)
            {
                for (int dx = -margin; dx <= margin; dx++)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (!grid.InBounds(nx, ny) || grid.GetCell(nx, ny) != TerrainCellType.Earth)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static void AddFrontier(
            List<int> cells,
            bool[] filled,
            List<int> frontier,
            int size,
            int center,
            int radius)
        {
            int radiusSquared = radius * radius;
            for (int i = 0; i < cells.Count; i++)
            {
                AddNeighbors(cells[i], filled, frontier, size, center, radiusSquared);
            }
        }

        private static void AddNeighbors(
            int index,
            bool[] filled,
            List<int> frontier,
            int size,
            int center,
            int maxRadiusSquared)
        {
            int x = index % size;
            int y = index / size;

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0)
                    {
                        continue;
                    }

                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= size || ny >= size)
                    {
                        continue;
                    }

                    int neighborIndex = ny * size + nx;
                    if (filled[neighborIndex])
                    {
                        continue;
                    }

                    int cx = nx - center;
                    int cy = ny - center;
                    if (cx * cx + cy * cy > maxRadiusSquared)
                    {
                        continue;
                    }

                    frontier.Add(neighborIndex);
                }
            }
        }
    }
}

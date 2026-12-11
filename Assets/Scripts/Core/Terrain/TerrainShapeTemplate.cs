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

        public static TerrainShapeTemplate CreateRounded(DeterministicRandom random, int radius)
        {
            int minRadius = Math.Max(2, radius - 2);
            int maxRadius = radius + 2;
            int targetCells = (int)Math.Round(Math.PI * radius * radius);
            return CreateOrganic(random, minRadius, maxRadius, targetCells);
        }

        public static TerrainShapeTemplate CreateCrescent(
            DeterministicRandom random,
            int outerRadius,
            int thickness,
            int spanDegrees,
            float startAngle)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            outerRadius = Math.Max(3, outerRadius);
            thickness = Math.Max(2, Math.Min(thickness, outerRadius - 1));
            int innerRadius = outerRadius - thickness;
            int span = Math.Max(160, Math.Min(spanDegrees, 320));
            float halfSpan = span * (float)(Math.PI / 180.0) * 0.5f;
            float outerSquared = outerRadius * outerRadius;
            float innerSquared = innerRadius * innerRadius;
            var raw = new List<TerrainOffset>(outerRadius * outerRadius * 2);

            for (int y = -outerRadius; y <= outerRadius; y++)
            {
                for (int x = -outerRadius; x <= outerRadius; x++)
                {
                    float distanceSquared = x * x + y * y;
                    if (distanceSquared > outerSquared || distanceSquared < innerSquared)
                    {
                        continue;
                    }

                    float angle = (float)Math.Atan2(y, x);
                    if (Math.Abs(NormalizeAngle(angle - startAngle)) > halfSpan)
                    {
                        continue;
                    }

                    float distance = (float)Math.Sqrt(distanceSquared);
                    if (distance > outerRadius - 0.7f && random.NextFloat() < 0.16f)
                    {
                        continue;
                    }

                    if (distance < innerRadius + 0.7f && random.NextFloat() < 0.16f)
                    {
                        continue;
                    }

                    raw.Add(new TerrainOffset(x, y));
                }
            }

            if (raw.Count < 12)
            {
                return CreateOrganic(random, 2, Math.Max(3, outerRadius), 20);
            }

            return FromOffsets(raw);
        }

        public static TerrainShapeTemplate CreateZigzag(
            DeterministicRandom random,
            int maxRadius,
            int segments)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            maxRadius = Math.Max(3, maxRadius);
            segments = Math.Max(2, segments);

            var directionX = new[] { 1, 1, 0, -1, -1, -1, 0, 1 };
            var directionY = new[] { 0, 1, 1, 1, 0, -1, -1, -1 };
            var cells = new HashSet<long>();

            int x = 0;
            int y = 0;
            int direction = random.NextInt(0, 8);

            for (int segment = 0; segment < segments; segment++)
            {
                int length = random.NextInt(2, 4);
                bool blocked = false;

                for (int step = 0; step < length; step++)
                {
                    if (Math.Abs(x) > maxRadius || Math.Abs(y) > maxRadius)
                    {
                        blocked = true;
                        break;
                    }

                    StampCorridor(cells, x, y, maxRadius);
                    x += directionX[direction];
                    y += directionY[direction];
                }

                if (blocked)
                {
                    break;
                }

                int turn = random.NextBool() ? 1 : 7;
                if (random.NextBool())
                {
                    turn = random.NextBool() ? 2 : 6;
                }

                direction = (direction + turn) & 7;
            }

            var raw = new List<TerrainOffset>(cells.Count);
            foreach (long key in cells)
            {
                raw.Add(new TerrainOffset((int)(key >> 32), (int)(key & 0xFFFFFFFF)));
            }

            if (raw.Count < 12)
            {
                return CreateOrganic(random, 2, maxRadius, 20);
            }

            return FromOffsets(raw);
        }

        public static TerrainShapeTemplate FromOffsets(List<TerrainOffset> offsets)
        {
            if (offsets == null)
            {
                throw new ArgumentNullException(nameof(offsets));
            }

            if (offsets.Count == 0)
            {
                return new TerrainShapeTemplate(new[] { new TerrainOffset(0, 0) }, 0);
            }

            int minX = int.MaxValue;
            int maxX = int.MinValue;
            int minY = int.MaxValue;
            int maxY = int.MinValue;

            for (int i = 0; i < offsets.Count; i++)
            {
                minX = Math.Min(minX, offsets[i].X);
                maxX = Math.Max(maxX, offsets[i].X);
                minY = Math.Min(minY, offsets[i].Y);
                maxY = Math.Max(maxY, offsets[i].Y);
            }

            int centerX = (minX + maxX) / 2;
            int centerY = (minY + maxY) / 2;
            var unique = new HashSet<long>();
            var normalized = new List<TerrainOffset>(offsets.Count);

            for (int i = 0; i < offsets.Count; i++)
            {
                int x = offsets[i].X - centerX;
                int y = offsets[i].Y - centerY;
                if (unique.Add(Pack(x, y)))
                {
                    normalized.Add(new TerrainOffset(x, y));
                }
            }

            normalized.Sort(CompareOffsets);
            int radius = 0;
            for (int i = 0; i < normalized.Count; i++)
            {
                radius = Math.Max(radius, Math.Max(Math.Abs(normalized[i].X), Math.Abs(normalized[i].Y)));
            }

            return new TerrainShapeTemplate(normalized.ToArray(), radius);
        }

        private static void StampCorridor(HashSet<long> cells, int centerX, int centerY, int maxRadius)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = centerX + dx;
                    int y = centerY + dy;
                    if (Math.Abs(x) <= maxRadius && Math.Abs(y) <= maxRadius)
                    {
                        cells.Add(Pack(x, y));
                    }
                }
            }
        }

        private static long Pack(int x, int y)
        {
            return ((long)x << 32) ^ (uint)y;
        }

        private static int CompareOffsets(TerrainOffset a, TerrainOffset b)
        {
            int y = a.Y.CompareTo(b.Y);
            return y != 0 ? y : a.X.CompareTo(b.X);
        }

        private static float NormalizeAngle(float angle)
        {
            const float twoPi = (float)(Math.PI * 2.0);
            while (angle > Math.PI)
            {
                angle -= twoPi;
            }

            while (angle < -Math.PI)
            {
                angle += twoPi;
            }

            return angle;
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

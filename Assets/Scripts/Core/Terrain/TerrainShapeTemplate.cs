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
    /// Шаблон формы полости: набор смещений от центра.
    /// Формы не задаются архетипами: процедурный генератор пускает нескольких «ходоков»,
    /// которые прокладывают коридоры и камеры, поэтому C-формы, зигзаги, петли и ветвления
    /// возникают сами, а не выбираются из списка.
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

        /// <summary>
        /// Компактная, почти круглая полость для старта: растёт от большого диска,
        /// поэтому не даёт длинных отростков.
        /// </summary>
        public static TerrainShapeTemplate CreateRounded(DeterministicRandom random, int radius)
        {
            int minRadius = Math.Max(2, radius - 2);
            int maxRadius = radius + 2;
            int targetCells = (int)Math.Round(Math.PI * radius * radius);
            return CreateOrganic(random, minRadius, maxRadius, targetCells);
        }

        /// <summary>
        /// Настоящая процедурная пещера: несколько ходоков со случайными поворотами,
        /// толщиной кисти и ветвлением. Результат ограничен только maxRadius.
        /// </summary>
        public static TerrainShapeTemplate CreateProceduralCave(
            DeterministicRandom random,
            int maxRadius)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            maxRadius = Math.Max(3, maxRadius);
            int size = maxRadius * 2 + 1;
            var filled = new bool[size * size];
            var cells = new List<int>(size * size / 2);
            int center = maxRadius;

            int initialRadius = Math.Max(1, maxRadius / 5);
            CarveDisk(filled, cells, size, center, center, initialRadius);

            int targetCells = (int)(Math.PI * maxRadius * maxRadius
                * (0.45 + random.NextFloat() * 0.25));
            targetCells = Math.Max(12, targetCells);

            int walkerCount = random.NextInt(1, Math.Min(4, maxRadius / 3 + 2));
            var walkers = new List<Walker>(walkerCount);

            for (int i = 0; i < walkerCount; i++)
            {
                float startX = 0f;
                float startY = 0f;
                if (i > 0 && cells.Count > 0)
                {
                    int pick = cells[random.NextInt(0, cells.Count)];
                    startX = pick % size - center;
                    startY = pick / size - center;
                }

                walkers.Add(new Walker(
                    startX,
                    startY,
                    random.NextFloat() * (float)(Math.PI * 2.0),
                    random.NextInt(1, 4),
                    (random.NextFloat() * 2f - 1f) * 0.18f));
            }

            int steps = 30 + maxRadius * 10 + random.NextInt(0, 30);
            int maxWalkers = Math.Min(5, 2 + maxRadius / 4);
            const float stepLength = 0.9f;

            for (int step = 0; step < steps; step++)
            {
                if (cells.Count >= targetCells)
                {
                    break;
                }

                for (int w = 0; w < walkers.Count; w++)
                {
                    if (cells.Count >= targetCells)
                    {
                        break;
                    }

                    Walker walker = walkers[w];
                    CarveDisk(
                        filled,
                        cells,
                        size,
                        center + (int)Math.Round(walker.X),
                        center + (int)Math.Round(walker.Y),
                        walker.Brush);

                    float turn = (random.NextFloat() * 2f - 1f) * 0.55f + walker.TurnBias;
                    walker.Angle += turn;
                    walker.X += (float)Math.Cos(walker.Angle) * stepLength;
                    walker.Y += (float)Math.Sin(walker.Angle) * stepLength;

                    if (Math.Abs(walker.X) > maxRadius || Math.Abs(walker.Y) > maxRadius)
                    {
                        walker.Angle = (float)Math.Atan2(-walker.Y, -walker.X)
                            + (random.NextFloat() * 2f - 1f) * 0.5f;
                        walker.X = Math.Max(-maxRadius, Math.Min(maxRadius, walker.X));
                        walker.Y = Math.Max(-maxRadius, Math.Min(maxRadius, walker.Y));
                    }

                    if (random.NextFloat() < 0.05f)
                    {
                        walker.Brush = random.NextInt(1, 4);
                    }

                    if (walkers.Count < maxWalkers && random.NextFloat() < 0.04f)
                    {
                        walkers.Add(new Walker(
                            walker.X,
                            walker.Y,
                            random.NextFloat() * (float)(Math.PI * 2.0),
                            1,
                            (random.NextFloat() * 2f - 1f) * 0.18f));
                    }

                    walkers[w] = walker;
                }
            }

            int roomCount = cells.Count < targetCells ? random.NextInt(1, 4) : 0;
            for (int i = 0; i < roomCount && cells.Count > 0; i++)
            {
                int pick = cells[random.NextInt(0, cells.Count)];
                int roomX = pick % size - center;
                int roomY = pick / size - center;
                CarveDisk(
                    filled,
                    cells,
                    size,
                    center + roomX,
                    center + roomY,
                    random.NextInt(2, 4));
            }

            Roughen(filled, size, random, maxRadius >= 8 ? 2 : 1);
            KeepLargestComponent(filled, size);

            var offsets = new List<TerrainOffset>(cells.Count);
            for (int i = 0; i < filled.Length; i++)
            {
                if (!filled[i])
                {
                    continue;
                }

                offsets.Add(new TerrainOffset(i % size - center, i / size - center));
            }

            if (offsets.Count < 12)
            {
                return CreateOrganic(random, 2, maxRadius, 24);
            }

            return FromOffsets(offsets);
        }

        /// <summary>
        /// Случайный рост от диска: используется для компактных стартовых полостей и жил.
        /// </summary>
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

        private static void Roughen(
            bool[] filled,
            int size,
            DeterministicRandom random,
            int iterations)
        {
            var snapshot = new bool[filled.Length];

            for (int iteration = 0; iteration < iterations; iteration++)
            {
                Array.Copy(filled, snapshot, filled.Length);

                for (int y = 1; y < size - 1; y++)
                {
                    for (int x = 1; x < size - 1; x++)
                    {
                        int index = y * size + x;
                        int neighbors = 0;

                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                if ((dx != 0 || dy != 0)
                                    && snapshot[(y + dy) * size + (x + dx)])
                                {
                                    neighbors++;
                                }
                            }
                        }

                        if (snapshot[index])
                        {
                            if (neighbors <= 2
                                || (neighbors <= 4 && random.NextFloat() < 0.22f))
                            {
                                filled[index] = false;
                            }
                        }
                        else if (neighbors >= 6 && random.NextFloat() < 0.18f)
                        {
                            filled[index] = true;
                        }
                    }
                }
            }
        }

        private static void KeepLargestComponent(bool[] filled, int size)
        {
            var visited = new bool[filled.Length];
            var queue = new Queue<int>();
            var best = new List<int>();
            var current = new List<int>();

            for (int start = 0; start < filled.Length; start++)
            {
                if (!filled[start] || visited[start])
                {
                    continue;
                }

                current.Clear();
                visited[start] = true;
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    int index = queue.Dequeue();
                    current.Add(index);
                    int x = index % size;
                    int y = index / size;
                    VisitComponent(filled, visited, queue, size, x - 1, y);
                    VisitComponent(filled, visited, queue, size, x + 1, y);
                    VisitComponent(filled, visited, queue, size, x, y - 1);
                    VisitComponent(filled, visited, queue, size, x, y + 1);
                }

                if (current.Count > best.Count)
                {
                    best.Clear();
                    best.AddRange(current);
                }
            }

            if (best.Count == 0)
            {
                return;
            }

            var keep = new bool[filled.Length];
            for (int i = 0; i < best.Count; i++)
            {
                keep[best[i]] = true;
            }

            for (int i = 0; i < filled.Length; i++)
            {
                if (filled[i] && !keep[i])
                {
                    filled[i] = false;
                }
            }
        }

        private static void VisitComponent(
            bool[] filled,
            bool[] visited,
            Queue<int> queue,
            int size,
            int x,
            int y)
        {
            if (x < 0 || y < 0 || x >= size || y >= size)
            {
                return;
            }

            int index = y * size + x;
            if (!filled[index] || visited[index])
            {
                return;
            }

            visited[index] = true;
            queue.Enqueue(index);
        }

        private static void CarveDisk(
            bool[] filled,
            List<int> cells,
            int size,
            int centerX,
            int centerY,
            int radius)
        {
            radius = Math.Max(1, radius);
            int radiusSquared = radius * radius;

            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y > radiusSquared)
                    {
                        continue;
                    }

                    int cellX = centerX + x;
                    int cellY = centerY + y;
                    if (cellX < 0 || cellY < 0 || cellX >= size || cellY >= size)
                    {
                        continue;
                    }

                    int index = cellY * size + cellX;
                    if (filled[index])
                    {
                        continue;
                    }

                    filled[index] = true;
                    cells.Add(index);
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

        private static long Pack(int x, int y)
        {
            return ((long)x << 32) ^ (uint)y;
        }

        private static int CompareOffsets(TerrainOffset a, TerrainOffset b)
        {
            int y = a.Y.CompareTo(b.Y);
            return y != 0 ? y : a.X.CompareTo(b.X);
        }

        private struct Walker
        {
            public float X;
            public float Y;
            public float Angle;
            public int Brush;
            public float TurnBias;

            public Walker(float x, float y, float angle, int brush, float turnBias)
            {
                X = x;
                Y = y;
                Angle = angle;
                Brush = brush;
                TurnBias = turnBias;
            }
        }
    }
}

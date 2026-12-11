using System;
using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Анализ связности пустых областей: стартовые полости, пещеры и тоннели.
    /// </summary>
    public static class TerrainTopology
    {
        public static int CountOpenRegions(TerrainGrid grid)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            var visited = new bool[grid.CellCount];
            var queue = new Queue<int>();
            int regions = 0;

            for (int start = 0; start < grid.CellCount; start++)
            {
                int x = start % grid.Width;
                int y = start / grid.Width;
                if (visited[start] || grid.GetCell(x, y) != TerrainCellType.Empty)
                {
                    continue;
                }

                regions++;
                visited[start] = true;
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    int index = queue.Dequeue();
                    int cx = index % grid.Width;
                    int cy = index / grid.Width;
                    Visit(grid, visited, queue, cx - 1, cy);
                    Visit(grid, visited, queue, cx + 1, cy);
                    Visit(grid, visited, queue, cx, cy - 1);
                    Visit(grid, visited, queue, cx, cy + 1);
                }
            }

            return regions;
        }

        private static void Visit(
            TerrainGrid grid,
            bool[] visited,
            Queue<int> queue,
            int x,
            int y)
        {
            if (!grid.InBounds(x, y))
            {
                return;
            }

            int index = grid.IndexOf(x, y);
            if (visited[index] || grid.GetCell(x, y) != TerrainCellType.Empty)
            {
                return;
            }

            visited[index] = true;
            queue.Enqueue(index);
        }
    }
}

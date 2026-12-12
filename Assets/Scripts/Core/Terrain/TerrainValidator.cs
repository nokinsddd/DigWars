using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Проверяет инварианты карты: граница, стартовые точки, изоляция полостей,
    /// наличие золота и металла рядом со стартом.
    /// </summary>
    public static class TerrainValidator
    {
        private const int ResourceSearchRadius = 18;
        private const int SpawnClearRadius = 2;

        public static TerrainValidationResult Validate(TerrainMap map, int expectedPlayerCount)
        {
            var result = new TerrainValidationResult();
            if (map == null)
            {
                result.Add("Map is null.");
                return result;
            }

            if (expectedPlayerCount <= 0)
            {
                result.Add("Expected player count must be positive.");
                return result;
            }

            TerrainGrid grid = map.Grid;
            if (map.Spawns.Count != expectedPlayerCount)
            {
                result.Add($"Expected {expectedPlayerCount} spawns, found {map.Spawns.Count}.");
            }

            ValidateBorder(grid, result);
            ValidateSpawns(grid, map.Spawns, result);
            ValidateRegions(grid, map.Spawns, result);
            ValidateResources(grid, map.Spawns, result);
            return result;
        }

        private static void ValidateBorder(TerrainGrid grid, TerrainValidationResult result)
        {
            int badCells = 0;

            for (int x = 0; x < grid.Width; x++)
            {
                if (grid.GetCell(x, 0) != TerrainCellType.Bedrock)
                {
                    badCells++;
                }

                if (grid.GetCell(x, grid.Height - 1) != TerrainCellType.Bedrock)
                {
                    badCells++;
                }
            }

            for (int y = 0; y < grid.Height; y++)
            {
                if (grid.GetCell(0, y) != TerrainCellType.Bedrock)
                {
                    badCells++;
                }

                if (grid.GetCell(grid.Width - 1, y) != TerrainCellType.Bedrock)
                {
                    badCells++;
                }
            }

            if (badCells > 0)
            {
                result.Add($"{badCells} border cells are not bedrock.");
            }
        }

        private static void ValidateSpawns(
            TerrainGrid grid,
            IReadOnlyList<TerrainSpawn> spawns,
            TerrainValidationResult result)
        {
            for (int i = 0; i < spawns.Count; i++)
            {
                TerrainSpawn spawn = spawns[i];
                if (!grid.InBounds(spawn.CellX, spawn.CellY))
                {
                    result.Add($"Spawn {i} is outside the grid.");
                    continue;
                }

                if (grid.GetCell(spawn.CellX, spawn.CellY) != TerrainCellType.Empty)
                {
                    result.Add($"Spawn {i} is blocked by {grid.GetCell(spawn.CellX, spawn.CellY)}.");
                    continue;
                }

                if (!IsAreaClear(grid, spawn.CellX, spawn.CellY, SpawnClearRadius))
                {
                    result.Add($"Spawn {i} does not have a clear {SpawnClearRadius}-cell radius.");
                }
            }
        }

        private static bool IsAreaClear(TerrainGrid grid, int centerX, int centerY, int radius)
        {
            for (int y = centerY - radius; y <= centerY + radius; y++)
            {
                for (int x = centerX - radius; x <= centerX + radius; x++)
                {
                    if (!grid.InBounds(x, y) || grid.GetCell(x, y) != TerrainCellType.Empty)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static void ValidateRegions(
            TerrainGrid grid,
            IReadOnlyList<TerrainSpawn> spawns,
            TerrainValidationResult result)
        {
            int width = grid.Width;
            int height = grid.Height;
            int cellCount = grid.CellCount;
            int[] regionIds = new int[cellCount];
            int[] spawnAtCell = new int[cellCount];

            for (int i = 0; i < cellCount; i++)
            {
                regionIds[i] = -1;
                spawnAtCell[i] = -1;
            }

            for (int i = 0; i < spawns.Count; i++)
            {
                TerrainSpawn spawn = spawns[i];
                if (!grid.InBounds(spawn.CellX, spawn.CellY))
                {
                    continue;
                }

                int index = grid.IndexOf(spawn.CellX, spawn.CellY);
                if (spawnAtCell[index] >= 0)
                {
                    result.Add($"Spawns {spawnAtCell[index]} and {i} occupy the same cell.");
                    continue;
                }

                spawnAtCell[index] = spawn.PlayerIndex;
            }

            var queue = new Queue<int>();
            int regionCount = 0;
            int regionsWithSpawn = 0;

            for (int start = 0; start < cellCount; start++)
            {
                int startX = start % width;
                int startY = start / width;
                if (regionIds[start] != -1 || grid.GetCell(startX, startY) != TerrainCellType.Empty)
                {
                    continue;
                }

                regionCount++;
                int spawnsInRegion = 0;
                regionIds[start] = regionCount;
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    int index = queue.Dequeue();
                    if (spawnAtCell[index] >= 0)
                    {
                        spawnsInRegion++;
                    }

                    int x = index % width;
                    int y = index / width;
                    for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
                    {
                        grid.GetNeighbor(x, y, direction, out int nx, out int ny);
                        Visit(grid, regionIds, queue, nx, ny, regionCount);
                    }
                }

                if (spawnsInRegion > 1)
                {
                    result.Add($"Open region {regionCount} contains {spawnsInRegion} spawns; expected exactly one.");
                }

                if (spawnsInRegion == 1)
                {
                    regionsWithSpawn++;
                }
            }

            if (regionCount < spawns.Count)
            {
                result.Add($"Found {regionCount} open regions for {spawns.Count} spawns; each spawn needs its own cavity.");
            }

            if (regionsWithSpawn != spawns.Count)
            {
                result.Add($"Only {regionsWithSpawn} of {spawns.Count} spawns are inside open regions.");
            }
        }

        private static void Visit(
            TerrainGrid grid,
            int[] regionIds,
            Queue<int> queue,
            int x,
            int y,
            int regionId)
        {
            if (!grid.InBounds(x, y) || grid.GetCell(x, y) != TerrainCellType.Empty)
            {
                return;
            }

            int index = grid.IndexOf(x, y);
            if (regionIds[index] != -1)
            {
                return;
            }

            regionIds[index] = regionId;
            queue.Enqueue(index);
        }

        private static void ValidateResources(
            TerrainGrid grid,
            IReadOnlyList<TerrainSpawn> spawns,
            TerrainValidationResult result)
        {
            for (int i = 0; i < spawns.Count; i++)
            {
                TerrainSpawn spawn = spawns[i];
                int gold = 0;
                int metal = 0;

                int minX = spawn.CellX - ResourceSearchRadius;
                int maxX = spawn.CellX + ResourceSearchRadius;
                int minY = spawn.CellY - ResourceSearchRadius;
                int maxY = spawn.CellY + ResourceSearchRadius;

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        if (!grid.InBounds(x, y))
                        {
                            continue;
                        }

                        TerrainCellType cell = grid.GetCell(x, y);
                        if (cell == TerrainCellType.GoldVein)
                        {
                            gold++;
                        }
                        else if (cell == TerrainCellType.MetalVein)
                        {
                            metal++;
                        }
                    }
                }

                if (gold == 0)
                {
                    result.Add($"Spawn {i} has no gold vein within {ResourceSearchRadius} cells.");
                }

                if (metal == 0)
                {
                    result.Add($"Spawn {i} has no metal vein within {ResourceSearchRadius} cells.");
                }
            }
        }
    }
}

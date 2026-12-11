using System;
using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Детерминированный генератор тоннельной карты: грунт, неразрушимая граница,
    /// стартовые полости, случайные пещеры и органические кластеры ресурсов.
    /// </summary>
    public sealed class TerrainGenerator
    {
        private const int MaxVeinSlots = 8;
        private const int MaxPlacementAttempts = 64;
        private const int CavityMargin = 2;
        private const int MaxCavityRadius = 20;

        private readonly TerrainGenerationConfig _config;

        public TerrainGenerator(TerrainGenerationConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            ValidateConfig(_config);
        }

        public TerrainMap Generate()
        {
            var grid = new TerrainGrid(_config.Width, _config.Height, _config.CellSize, _config.ChunkSize);
            grid.Fill(TerrainCellType.Earth);
            PaintBorder(grid, _config.BorderThickness, TerrainCellType.Bedrock);

            TerrainSpawn[] spawns = CreateSpawns(grid);
            int quarterTurnsPerPlayer = 4 / _config.PlayerCount;

            TerrainShapeTemplate spawnShape = CreateCavityShape(
                Salt(_config.Seed, 1000),
                _config.CavityRadius);

            for (int i = 0; i < spawns.Length; i++)
            {
                spawnShape
                    .Rotate(quarterTurnsPerPlayer * i)
                    .Carve(grid, spawns[i].CellX, spawns[i].CellY);
            }

            CarveCentralCavity(grid);
            CarveExtraCavities(grid);
            PlaceStartingVeins(grid, spawns, quarterTurnsPerPlayer);
            PlaceExtraVeins(grid);
            RemoveIsolatedOpenings(grid);

            return new TerrainMap(grid, spawns, _config.Seed);
        }

        private TerrainSpawn[] CreateSpawns(TerrainGrid grid)
        {
            int playerCount = _config.PlayerCount;
            var spawns = new TerrainSpawn[playerCount];

            if (playerCount == 1)
            {
                spawns[0] = TerrainSpawn.FromCell(grid, 0, grid.Width / 2, grid.Height / 2);
                return spawns;
            }

            float centerX = grid.Width * 0.5f;
            float centerY = grid.Height * 0.5f;
            float ringRadius = Math.Min(grid.Width, grid.Height) * 0.3f;

            for (int i = 0; i < playerCount; i++)
            {
                double angle = (Math.PI * 2.0 / playerCount) * i;
                int cellX = (int)Math.Round(centerX + Math.Cos(angle) * ringRadius);
                int cellY = (int)Math.Round(centerY + Math.Sin(angle) * ringRadius);
                spawns[i] = TerrainSpawn.FromCell(grid, i, cellX, cellY);
            }

            return spawns;
        }

        private void CarveCentralCavity(TerrainGrid grid)
        {
            if (_config.CentralCavityRadius <= 0)
            {
                return;
            }

            TerrainShapeTemplate shape = CreateSideCavityShape(
                Salt(_config.Seed, 2000),
                Math.Max(1, _config.CentralCavityRadius / 2),
                _config.CentralCavityRadius);

            int centerX = grid.Width / 2;
            int centerY = grid.Height / 2;
            if (shape.Fits(grid, centerX, centerY, CavityMargin))
            {
                shape.Carve(grid, centerX, centerY);
            }
        }

        private void CarveExtraCavities(TerrainGrid grid)
        {
            int totalCaves = _config.ExtraCavitiesPerPlayer * _config.PlayerCount;
            if (totalCaves <= 0)
            {
                return;
            }

            float centerX = grid.Width * 0.5f;
            float centerY = grid.Height * 0.5f;
            float mapRadius = Math.Min(grid.Width, grid.Height) * 0.5f;

            for (int index = 0; index < totalCaves; index++)
            {
                TerrainShapeTemplate shape = CreateExtraCavityShape(index);
                var positionRandom = new DeterministicRandom(Salt(_config.Seed, 3000 + index * 37));

                for (int attempt = 0; attempt < MaxPlacementAttempts; attempt++)
                {
                    SampleMapPosition(positionRandom, mapRadius, out float angle, out float distance);
                    int centerXCell = (int)Math.Round(centerX + Math.Cos(angle) * distance);
                    int centerYCell = (int)Math.Round(centerY + Math.Sin(angle) * distance);

                    if (shape.Fits(grid, centerXCell, centerYCell, CavityMargin))
                    {
                        shape.Carve(grid, centerXCell, centerYCell);
                        break;
                    }
                }
            }
        }

        private void PlaceStartingVeins(
            TerrainGrid grid,
            TerrainSpawn[] spawns,
            int quarterTurnsPerPlayer)
        {
            int guaranteedSlots = _config.GoldVeinsPerPlayer + _config.MetalVeinsPerPlayer;
            var shapes = new TerrainShapeTemplate[guaranteedSlots];

            for (int slot = 0; slot < guaranteedSlots; slot++)
            {
                shapes[slot] = CreateVeinShape(Salt(_config.Seed, 5000 + slot * 17));
            }

            int distance = _config.CavityRadius + 4;

            for (int player = 0; player < spawns.Length; player++)
            {
                int quarterTurns = quarterTurnsPerPlayer * player;
                TerrainSpawn spawn = spawns[player];

                for (int slot = 0; slot < guaranteedSlots; slot++)
                {
                    double angle = slot * Math.PI / 4.0;
                    int offsetX = (int)Math.Round(Math.Cos(angle) * distance);
                    int offsetY = (int)Math.Round(Math.Sin(angle) * distance);
                    RotateOffset(ref offsetX, ref offsetY, quarterTurns);

                    TerrainCellType type = slot < _config.GoldVeinsPerPlayer
                        ? TerrainCellType.GoldVein
                        : TerrainCellType.MetalVein;

                    shapes[slot]
                        .Rotate(quarterTurns)
                        .Paint(grid, spawn.CellX + offsetX, spawn.CellY + offsetY, type);
                }
            }
        }

        private void PlaceExtraVeins(TerrainGrid grid)
        {
            int totalClusters = _config.ExtraVeinClustersPerPlayer * _config.PlayerCount;
            if (totalClusters <= 0)
            {
                return;
            }

            float centerX = grid.Width * 0.5f;
            float centerY = grid.Height * 0.5f;
            float mapRadius = Math.Min(grid.Width, grid.Height) * 0.5f;

            for (int index = 0; index < totalClusters; index++)
            {
                TerrainShapeTemplate shape = CreateVeinShape(Salt(_config.Seed, 6000 + index * 29));
                var positionRandom = new DeterministicRandom(Salt(_config.Seed, 7000 + index * 41));

                for (int attempt = 0; attempt < MaxPlacementAttempts; attempt++)
                {
                    SampleMapPosition(positionRandom, mapRadius, out float angle, out float distance);
                    int centerXCell = (int)Math.Round(centerX + Math.Cos(angle) * distance);
                    int centerYCell = (int)Math.Round(centerY + Math.Sin(angle) * distance);

                    if (!grid.InBounds(centerXCell, centerYCell)
                        || grid.GetCell(centerXCell, centerYCell) != TerrainCellType.Earth)
                    {
                        continue;
                    }

                    TerrainCellType type = positionRandom.NextBool()
                        ? TerrainCellType.GoldVein
                        : TerrainCellType.MetalVein;

                    shape.Paint(grid, centerXCell, centerYCell, type);
                    break;
                }
            }
        }

        private static void SampleMapPosition(
            DeterministicRandom random,
            float mapRadius,
            out float angle,
            out float distance)
        {
            angle = random.NextFloat() * (float)(Math.PI * 2.0);
            float radiusFactor = 0.08f + 0.78f * (float)Math.Sqrt(random.NextFloat());
            distance = mapRadius * radiusFactor;
        }

        private TerrainShapeTemplate CreateCavityShape(int seed, int radius)
        {
            return TerrainShapeTemplate.CreateRounded(new DeterministicRandom(seed), radius);
        }

        private TerrainShapeTemplate CreateExtraCavityShape(int index)
        {
            return CreateSideCavityShape(
                Salt(_config.Seed, 4000 + index * 53),
                _config.ExtraCavityMinRadius,
                _config.ExtraCavityMaxRadius);
        }

        private TerrainShapeTemplate CreateSideCavityShape(int seed, int minRadius, int maxRadius)
        {
            minRadius = Math.Max(1, minRadius);
            maxRadius = Math.Max(minRadius, maxRadius);
            var random = new DeterministicRandom(seed);
            int targetRadius = random.NextInt(minRadius, maxRadius + 1);
            return TerrainShapeTemplate.CreateProceduralCave(random, targetRadius);
        }

        private TerrainShapeTemplate CreateVeinShape(int seed)
        {
            int size = _config.VeinClusterSize;
            int maxRadius = Math.Max(
                1,
                Math.Min(3, (int)Math.Ceiling(Math.Sqrt(size / Math.PI)) + 1));

            return TerrainShapeTemplate.CreateOrganic(
                new DeterministicRandom(seed),
                1,
                maxRadius,
                size);
        }

        private static void RotateOffset(ref int x, ref int y, int quarterTurns)
        {
            int turns = ((quarterTurns % 4) + 4) % 4;
            for (int turn = 0; turn < turns; turn++)
            {
                int temp = x;
                x = -y;
                y = temp;
            }
        }

        private static void RemoveIsolatedOpenings(TerrainGrid grid)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (grid.GetCell(x, y) != TerrainCellType.Empty)
                    {
                        continue;
                    }

                    bool hasOpenNeighbor =
                        (x > 0 && grid.GetCell(x - 1, y) == TerrainCellType.Empty)
                        || (x + 1 < grid.Width && grid.GetCell(x + 1, y) == TerrainCellType.Empty)
                        || (y > 0 && grid.GetCell(x, y - 1) == TerrainCellType.Empty)
                        || (y + 1 < grid.Height && grid.GetCell(x, y + 1) == TerrainCellType.Empty);

                    if (!hasOpenNeighbor)
                    {
                        grid.SetCell(x, y, TerrainCellType.Earth);
                    }
                }
            }
        }

        private static void PaintBorder(TerrainGrid grid, int thickness, TerrainCellType type)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (x < thickness
                        || y < thickness
                        || x >= grid.Width - thickness
                        || y >= grid.Height - thickness)
                    {
                        grid.SetCell(x, y, type);
                    }
                }
            }
        }

        private static int Salt(int seed, int salt)
        {
            unchecked
            {
                return (seed * 397) ^ salt;
            }
        }

        private static void ValidateConfig(TerrainGenerationConfig config)
        {
            if (config.Width < 32 || config.Height < 32)
            {
                throw new ArgumentException("Map must be at least 32x32 cells.", nameof(config));
            }

            if (config.CellSize <= 0f)
            {
                throw new ArgumentException("Cell size must be positive.", nameof(config));
            }

            if (config.ChunkSize <= 0)
            {
                throw new ArgumentException("Chunk size must be positive.", nameof(config));
            }

            if (config.PlayerCount != 1 && config.PlayerCount != 2 && config.PlayerCount != 4)
            {
                throw new ArgumentException("Player count must be 1, 2 or 4.", nameof(config));
            }

            if (config.CavityRadius < 3 || config.CavityRadius > MaxCavityRadius)
            {
                throw new ArgumentException("Cavity radius must be between 3 and 20 cells.", nameof(config));
            }

            if (config.BorderThickness < 1)
            {
                throw new ArgumentException("Border thickness must be positive.", nameof(config));
            }

            if (config.GoldVeinsPerPlayer < 1 || config.MetalVeinsPerPlayer < 1)
            {
                throw new ArgumentException("Every player needs at least one gold and one metal vein.", nameof(config));
            }

            if (config.GoldVeinsPerPlayer + config.MetalVeinsPerPlayer > MaxVeinSlots)
            {
                throw new ArgumentException("Too many starting veins; maximum is eight slots per player.", nameof(config));
            }

            if (config.VeinClusterSize < 4 || config.VeinClusterSize > 40)
            {
                throw new ArgumentException("Vein cluster size must be between 4 and 40 cells.", nameof(config));
            }

            if (config.ExtraVeinClustersPerPlayer < 0 || config.ExtraVeinClustersPerPlayer > 8)
            {
                throw new ArgumentException("Extra vein cluster count must be between 0 and 8.", nameof(config));
            }

            if (config.ExtraCavitiesPerPlayer < 0 || config.ExtraCavitiesPerPlayer > 8)
            {
                throw new ArgumentException("Extra cavity count must be between 0 and 8.", nameof(config));
            }

            if (config.ExtraCavityMinRadius < 1
                || config.ExtraCavityMaxRadius > 20
                || config.ExtraCavityMaxRadius < config.ExtraCavityMinRadius)
            {
                throw new ArgumentException("Extra cavity radii must satisfy 1 <= min <= max <= 20.", nameof(config));
            }

            if (config.CentralCavityRadius < 0 || config.CentralCavityRadius > 20)
            {
                throw new ArgumentException("Central cavity radius must be between 0 and 20.", nameof(config));
            }

            int extent = config.BorderThickness + config.CavityRadius + 4 + 3;
            float halfSize = Math.Min(config.Width, config.Height) * 0.5f;
            float anchorRadius = config.PlayerCount == 1
                ? 0f
                : Math.Min(config.Width, config.Height) * 0.3f;

            if (anchorRadius + extent >= halfSize)
            {
                throw new ArgumentException("Map is too small for the requested cavity and vein sizes.", nameof(config));
            }
        }
    }
}

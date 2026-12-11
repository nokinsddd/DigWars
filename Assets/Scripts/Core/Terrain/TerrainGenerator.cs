using System;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Детерминированный генератор тоннельной карты: грунт, неразрушимая граница,
    /// симметричные стартовые полости и жилы золота/металла.
    /// </summary>
    public sealed class TerrainGenerator
    {
        private const int MaxVeinSlots = 8;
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
            for (int i = 0; i < spawns.Length; i++)
            {
                CarveCircle(grid, spawns[i].CellX, spawns[i].CellY, _config.CavityRadius);
            }

            PlaceVeins(grid, spawns);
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

        private void PlaceVeins(TerrainGrid grid, TerrainSpawn[] spawns)
        {
            int guaranteedSlots = _config.GoldVeinsPerPlayer + _config.MetalVeinsPerPlayer;
            var localOffsets = new VeinOffset[guaranteedSlots];

            int guaranteedDistance = _config.CavityRadius + 3;
            for (int slot = 0; slot < guaranteedSlots; slot++)
            {
                double angle = slot * Math.PI / 4.0;
                bool isGold = slot < _config.GoldVeinsPerPlayer;
                localOffsets[slot] = new VeinOffset(
                    (int)Math.Round(Math.Cos(angle) * guaranteedDistance),
                    (int)Math.Round(Math.Sin(angle) * guaranteedDistance),
                    isGold ? TerrainCellType.GoldVein : TerrainCellType.MetalVein);
            }

            var extraOffsets = new VeinOffset[_config.ExtraVeinBlobsPerPlayer];
            var random = new DeterministicRandom(_config.Seed);
            for (int i = 0; i < extraOffsets.Length; i++)
            {
                double angle = random.NextFloat() * Math.PI * 2.0;
                int distance = _config.CavityRadius + 4 + random.NextInt(0, 3);
                TerrainCellType type = random.NextBool()
                    ? TerrainCellType.GoldVein
                    : TerrainCellType.MetalVein;

                extraOffsets[i] = new VeinOffset(
                    (int)Math.Round(Math.Cos(angle) * distance),
                    (int)Math.Round(Math.Sin(angle) * distance),
                    type);
            }

            int quarterTurnsPerPlayer = 4 / _config.PlayerCount;
            for (int player = 0; player < spawns.Length; player++)
            {
                int quarterTurns = quarterTurnsPerPlayer * player;
                TerrainSpawn spawn = spawns[player];

                for (int i = 0; i < localOffsets.Length; i++)
                {
                    VeinOffset offset = Rotate(localOffsets[i], quarterTurns);
                    PaintVeinBlob(grid, spawn.CellX + offset.Dx, spawn.CellY + offset.Dy, offset.Type);
                }

                for (int i = 0; i < extraOffsets.Length; i++)
                {
                    VeinOffset offset = Rotate(extraOffsets[i], quarterTurns);
                    PaintVeinBlob(grid, spawn.CellX + offset.Dx, spawn.CellY + offset.Dy, offset.Type);
                }
            }
        }

        private void PaintVeinBlob(TerrainGrid grid, int centerX, int centerY, TerrainCellType type)
        {
            int radius = _config.VeinBlobRadius;
            for (int y = centerY - radius; y <= centerY + radius; y++)
            {
                for (int x = centerX - radius; x <= centerX + radius; x++)
                {
                    if (grid.InBounds(x, y) && grid.GetCell(x, y) == TerrainCellType.Earth)
                    {
                        grid.SetCell(x, y, type);
                    }
                }
            }
        }

        private static void CarveCircle(TerrainGrid grid, int centerX, int centerY, int radius)
        {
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
                    if (grid.InBounds(cellX, cellY) && grid.GetCell(cellX, cellY) != TerrainCellType.Bedrock)
                    {
                        grid.SetCell(cellX, cellY, TerrainCellType.Empty);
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

        private static VeinOffset Rotate(VeinOffset offset, int quarterTurns)
        {
            int dx = offset.Dx;
            int dy = offset.Dy;
            for (int i = 0; i < quarterTurns; i++)
            {
                int temp = dx;
                dx = -dy;
                dy = temp;
            }

            return new VeinOffset(dx, dy, offset.Type);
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

            if (config.CavityRadius < 3)
            {
                throw new ArgumentException("Cavity radius must be at least 3 cells.", nameof(config));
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

            if (config.VeinBlobRadius < 0 || config.VeinBlobRadius > 3)
            {
                throw new ArgumentException("Vein blob radius must be between 0 and 3.", nameof(config));
            }

            if (config.ExtraVeinBlobsPerPlayer < 0)
            {
                throw new ArgumentException("Extra vein blob count cannot be negative.", nameof(config));
            }

            int extent = config.BorderThickness + config.CavityRadius + 6 + config.VeinBlobRadius;
            float halfSize = Math.Min(config.Width, config.Height) * 0.5f;
            float anchorRadius = config.PlayerCount == 1
                ? 0f
                : Math.Min(config.Width, config.Height) * 0.3f;

            if (anchorRadius + extent >= halfSize)
            {
                throw new ArgumentException("Map is too small for the requested cavity and vein sizes.", nameof(config));
            }
        }

        private readonly struct VeinOffset
        {
            public int Dx { get; }
            public int Dy { get; }
            public TerrainCellType Type { get; }

            public VeinOffset(int dx, int dy, TerrainCellType type)
            {
                Dx = dx;
                Dy = dy;
                Type = type;
            }
        }
    }
}

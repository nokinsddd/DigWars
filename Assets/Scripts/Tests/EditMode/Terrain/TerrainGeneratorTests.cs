using System;
using System.Linq;
using NUnit.Framework;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Terrain
{
    [TestFixture]
    public sealed class TerrainGeneratorTests
    {
        [Test]
        public void Generate_OnePlayer_IsValid()
        {
            TerrainMap map = CreateGenerator(101, 1).Generate();
            TerrainValidationResult result = TerrainValidator.Validate(map, 1);

            Assert.IsTrue(result.IsValid, result.ToString());
            Assert.AreEqual(1, map.Spawns.Count);
        }

        [Test]
        public void Generate_TwoPlayers_IsValid()
        {
            TerrainMap map = CreateGenerator(102, 2).Generate();
            TerrainValidationResult result = TerrainValidator.Validate(map, 2);

            Assert.IsTrue(result.IsValid, result.ToString());
            Assert.AreEqual(2, map.Spawns.Count);
        }

        [Test]
        public void Generate_FourPlayers_IsValid()
        {
            TerrainMap map = CreateGenerator(103, 4).Generate();
            TerrainValidationResult result = TerrainValidator.Validate(map, 4);

            Assert.IsTrue(result.IsValid, result.ToString());
            Assert.AreEqual(4, map.Spawns.Count);
        }

        [Test]
        public void Generate_UnsupportedPlayerCount_Throws()
        {
            Assert.Throws<ArgumentException>(() => CreateGenerator(104, 3));
        }

        [Test]
        public void Generate_TooSmallMap_Throws()
        {
            TerrainGenerationConfig config = CreateConfig(105, 2);
            config.Width = 48;
            config.Height = 48;

            Assert.Throws<ArgumentException>(() => new TerrainGenerator(config));
        }

        [Test]
        public void Generate_SameSeed_ProducesIdenticalGrid()
        {
            TerrainMap first = CreateGenerator(777, 2).Generate();
            TerrainMap second = CreateGenerator(777, 2).Generate();

            CollectionAssert.AreEqual(first.Grid.CopyCells(), second.Grid.CopyCells());
        }

        [Test]
        public void Generate_DifferentSeed_ProducesDifferentGrid()
        {
            TerrainMap first = CreateGenerator(777, 2).Generate();
            TerrainMap second = CreateGenerator(778, 2).Generate();

            Assert.IsFalse(first.Grid.CopyCells().SequenceEqual(second.Grid.CopyCells()));
        }

        [Test]
        public void Generate_BorderIsBedrock()
        {
            TerrainGrid grid = CreateGenerator(200, 4).Generate().Grid;

            for (int x = 0; x < grid.Width; x++)
            {
                Assert.AreEqual(TerrainCellType.Bedrock, grid.GetCell(x, 0));
                Assert.AreEqual(TerrainCellType.Bedrock, grid.GetCell(x, grid.Height - 1));
            }

            for (int y = 0; y < grid.Height; y++)
            {
                Assert.AreEqual(TerrainCellType.Bedrock, grid.GetCell(0, y));
                Assert.AreEqual(TerrainCellType.Bedrock, grid.GetCell(grid.Width - 1, y));
            }
        }

        [Test]
        public void Generate_SpawnCellsAreEmpty()
        {
            TerrainMap map = CreateGenerator(300, 4).Generate();

            foreach (TerrainSpawn spawn in map.Spawns)
            {
                Assert.AreEqual(TerrainCellType.Empty, map.Grid.GetCell(spawn.CellX, spawn.CellY));
            }
        }

        [Test]
        public void Generate_SpawnsAreDistinct()
        {
            TerrainMap map = CreateGenerator(301, 4).Generate();

            for (int i = 0; i < map.Spawns.Count; i++)
            {
                for (int j = i + 1; j < map.Spawns.Count; j++)
                {
                    Assert.IsFalse(
                        map.Spawns[i].CellX == map.Spawns[j].CellX
                        && map.Spawns[i].CellY == map.Spawns[j].CellY);
                }
            }
        }

        [Test]
        public void Generate_EachSpawnHasGoldAndMetalNearby()
        {
            TerrainMap map = CreateGenerator(302, 4).Generate();

            foreach (TerrainSpawn spawn in map.Spawns)
            {
                int gold = 0;
                int metal = 0;

                for (int y = spawn.CellY - 18; y <= spawn.CellY + 18; y++)
                {
                    for (int x = spawn.CellX - 18; x <= spawn.CellX + 18; x++)
                    {
                        if (!map.Grid.InBounds(x, y))
                        {
                            continue;
                        }

                        TerrainCellType cell = map.Grid.GetCell(x, y);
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

                Assert.Greater(gold, 0, $"Player {spawn.PlayerIndex} has no gold nearby.");
                Assert.Greater(metal, 0, $"Player {spawn.PlayerIndex} has no metal nearby.");
            }
        }

        [Test]
        public void Generate_ExtraCavities_AreCreated()
        {
            TerrainMap map = CreateGenerator(303, 2).Generate();
            int openRegions = TerrainTopology.CountOpenRegions(map.Grid);

            Assert.GreaterOrEqual(openRegions, map.Spawns.Count + 1);
        }

        [Test]
        public void Generate_LargeSideCaves_AreValid()
        {
            TerrainGenerationConfig config = CreateConfig(304, 2);
            config.ExtraCavityMaxRadius = 12;
            config.ExtraCavitiesPerPlayer = 4;
            config.CentralCavityRadius = 8;

            TerrainMap map = new TerrainGenerator(config).Generate();
            TerrainValidationResult result = TerrainValidator.Validate(map, 2);

            Assert.IsTrue(result.IsValid, result.ToString());
        }

        [Test]
        public void Generate_ContestedVeins_AreSpreadAcrossMap()
        {
            TerrainMap map = CreateGenerator(500, 2).Generate();
            TerrainGrid grid = map.Grid;
            int gold = 0;
            int metal = 0;
            var quadrants = new bool[4];
            const int minDistanceFromSpawn = 20;
            int minDistanceSquared = minDistanceFromSpawn * minDistanceFromSpawn;

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    TerrainCellType cell = grid.GetCell(x, y);
                    if (cell != TerrainCellType.GoldVein && cell != TerrainCellType.MetalVein)
                    {
                        continue;
                    }

                    bool nearSpawn = false;
                    for (int i = 0; i < map.Spawns.Count; i++)
                    {
                        TerrainSpawn spawn = map.Spawns[i];
                        if (DistanceSquared(x, y, spawn.CellX, spawn.CellY) < minDistanceSquared)
                        {
                            nearSpawn = true;
                            break;
                        }
                    }

                    if (nearSpawn)
                    {
                        continue;
                    }

                    if (cell == TerrainCellType.GoldVein)
                    {
                        gold++;
                    }
                    else
                    {
                        metal++;
                    }

                    int quadrant = (x < grid.Width / 2 ? 0 : 1)
                        + (y < grid.Height / 2 ? 0 : 2);
                    quadrants[quadrant] = true;
                }
            }

            int occupiedQuadrants = 0;
            for (int i = 0; i < quadrants.Length; i++)
            {
                if (quadrants[i])
                {
                    occupiedQuadrants++;
                }
            }

            Assert.Greater(gold, 0);
            Assert.Greater(metal, 0);
            Assert.GreaterOrEqual(occupiedQuadrants, 3);
        }

        private static int DistanceSquared(int ax, int ay, int bx, int by)
        {
            int dx = ax - bx;
            int dy = ay - by;
            return dx * dx + dy * dy;
        }

        private static TerrainGenerator CreateGenerator(int seed, int playerCount)
        {
            return new TerrainGenerator(CreateConfig(seed, playerCount));
        }

        private static TerrainGenerationConfig CreateConfig(int seed, int playerCount)
        {
            return new TerrainGenerationConfig
            {
                Width = 128,
                Height = 128,
                CellSize = 2f,
                ChunkSize = 32,
                Seed = seed,
                PlayerCount = playerCount,
                CavityRadius = 7,
                BorderThickness = 2,
                GoldVeinsPerPlayer = 2,
                MetalVeinsPerPlayer = 2,
                VeinClusterSize = 12,
                ExtraVeinClustersPerPlayer = 4,
                ExtraCavitiesPerPlayer = 3,
                ExtraCavityMinRadius = 2,
                ExtraCavityMaxRadius = 6,
                CentralCavityRadius = 5
            };
        }
    }
}

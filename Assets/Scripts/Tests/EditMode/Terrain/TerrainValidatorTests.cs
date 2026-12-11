using System.Linq;
using NUnit.Framework;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Terrain
{
    [TestFixture]
    public sealed class TerrainValidatorTests
    {
        [Test]
        public void Validate_ManualValidMap_Passes()
        {
            TerrainMap map = CreateValidMap();
            TerrainValidationResult result = TerrainValidator.Validate(map, 1);

            Assert.IsTrue(result.IsValid, result.ToString());
        }

        [Test]
        public void Validate_ExtraEmptyCavity_Passes()
        {
            TerrainGrid grid = CreateValidGrid();
            CarveCircle(grid, 16, 16, 5);
            var spawns = new[] { TerrainSpawn.FromCell(grid, 0, 32, 32) };
            var map = new TerrainMap(grid, spawns, 1);

            TerrainValidationResult result = TerrainValidator.Validate(map, 1);

            Assert.IsTrue(result.IsValid, result.ToString());
            Assert.AreEqual(2, TerrainTopology.CountOpenRegions(grid));
        }

        [Test]
        public void Validate_TwoSpawnsInSameCavity_Fails()
        {
            TerrainGrid grid = CreateValidGrid();
            var spawns = new[]
            {
                TerrainSpawn.FromCell(grid, 0, 30, 32),
                TerrainSpawn.FromCell(grid, 1, 34, 32)
            };
            var map = new TerrainMap(grid, spawns, 1);

            TerrainValidationResult result = TerrainValidator.Validate(map, 2);

            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.Errors.Any(error => error.Contains("expected exactly one")));
        }

        [Test]
        public void Validate_MissingGold_Fails()
        {
            TerrainGrid grid = CreateValidGrid();
            grid.SetCell(43, 32, TerrainCellType.Earth);
            var spawns = new[] { TerrainSpawn.FromCell(grid, 0, 32, 32) };
            var map = new TerrainMap(grid, spawns, 1);

            TerrainValidationResult result = TerrainValidator.Validate(map, 1);

            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.Errors.Any(error => error.Contains("no gold vein")));
        }

        [Test]
        public void Validate_BorderNotBedrock_Fails()
        {
            TerrainGrid grid = CreateValidGrid();
            grid.SetCell(0, 0, TerrainCellType.Earth);
            var spawns = new[] { TerrainSpawn.FromCell(grid, 0, 32, 32) };
            var map = new TerrainMap(grid, spawns, 1);

            TerrainValidationResult result = TerrainValidator.Validate(map, 1);

            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.Errors.Any(error => error.Contains("not bedrock")));
        }

        [Test]
        public void Validate_BlockedSpawn_Fails()
        {
            TerrainGrid grid = CreateValidGrid();
            grid.SetCell(32, 32, TerrainCellType.Earth);
            var spawns = new[] { TerrainSpawn.FromCell(grid, 0, 32, 32) };
            var map = new TerrainMap(grid, spawns, 1);

            TerrainValidationResult result = TerrainValidator.Validate(map, 1);

            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.Errors.Any(error => error.Contains("blocked")));
        }

        private static TerrainMap CreateValidMap()
        {
            TerrainGrid grid = CreateValidGrid();
            var spawns = new[] { TerrainSpawn.FromCell(grid, 0, 32, 32) };
            return new TerrainMap(grid, spawns, 1);
        }

        private static TerrainGrid CreateValidGrid()
        {
            var grid = new TerrainGrid(64, 64, 2f, 32);
            grid.Fill(TerrainCellType.Earth);
            PaintBorder(grid);
            CarveCircle(grid, 32, 32, 8);
            grid.SetCell(43, 32, TerrainCellType.GoldVein);
            grid.SetCell(32, 43, TerrainCellType.MetalVein);
            return grid;
        }

        private static void PaintBorder(TerrainGrid grid)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                grid.SetCell(x, 0, TerrainCellType.Bedrock);
                grid.SetCell(x, grid.Height - 1, TerrainCellType.Bedrock);
            }

            for (int y = 0; y < grid.Height; y++)
            {
                grid.SetCell(0, y, TerrainCellType.Bedrock);
                grid.SetCell(grid.Width - 1, y, TerrainCellType.Bedrock);
            }
        }

        private static void CarveCircle(TerrainGrid grid, int centerX, int centerY, int radius)
        {
            int radiusSquared = radius * radius;
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y <= radiusSquared)
                    {
                        grid.SetCell(centerX + x, centerY + y, TerrainCellType.Empty);
                    }
                }
            }
        }
    }
}

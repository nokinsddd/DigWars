using NUnit.Framework;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Terrain
{
    [TestFixture]
    public sealed class TerrainTopologyTests
    {
        [Test]
        public void CountOpenRegions_EmptyGrid_ReturnsZero()
        {
            var grid = new TerrainGrid(16, 16);
            grid.Fill(TerrainCellType.Earth);

            Assert.AreEqual(0, TerrainTopology.CountOpenRegions(grid));
        }

        [Test]
        public void CountOpenRegions_TwoSeparateCavities_ReturnsTwo()
        {
            var grid = new TerrainGrid(32, 32);
            grid.Fill(TerrainCellType.Earth);
            CarveCircle(grid, 10, 16, 4);
            CarveCircle(grid, 22, 16, 4);

            Assert.AreEqual(2, TerrainTopology.CountOpenRegions(grid));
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

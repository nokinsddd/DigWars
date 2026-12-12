using System.Collections.Generic;
using NUnit.Framework;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Terrain
{
    [TestFixture]
    public sealed class TerrainHexAreaTests
    {
        [Test]
        public void GetDisk_RadiusZero_ReturnsCenter()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var cells = new List<int>();

            TerrainHexArea.GetDisk(grid, 8, 8, 0, cells);

            Assert.AreEqual(1, cells.Count);
            Assert.AreEqual(grid.IndexOf(8, 8), cells[0]);
        }

        [Test]
        public void GetDisk_RadiusOne_ReturnsSevenCells()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var cells = new List<int>();

            TerrainHexArea.GetDisk(grid, 8, 8, 1, cells);

            Assert.AreEqual(7, cells.Count);
            for (int i = 0; i < cells.Count; i++)
            {
                int x = cells[i] % grid.Width;
                int y = cells[i] / grid.Width;
                Assert.LessOrEqual(TerrainHex.Distance(8, 8, x, y), 1);
            }
        }

        [Test]
        public void GetDisk_RadiusTwo_ReturnsNineteenCells()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var cells = new List<int>();

            TerrainHexArea.GetDisk(grid, 8, 8, 2, cells);

            Assert.AreEqual(19, cells.Count);
        }

        [Test]
        public void GetDisk_AtMapEdge_ClipsToBounds()
        {
            var grid = new TerrainGrid(8, 8, 4f, 8);
            var cells = new List<int>();

            TerrainHexArea.GetDisk(grid, 0, 0, 2, cells);

            Assert.Greater(cells.Count, 0);
            for (int i = 0; i < cells.Count; i++)
            {
                int x = cells[i] % grid.Width;
                int y = cells[i] / grid.Width;
                Assert.IsTrue(grid.InBounds(x, y));
            }
        }
    }
}

using System;
using NUnit.Framework;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Terrain
{
    [TestFixture]
    public sealed class TerrainGridTests
    {
        [Test]
        public void Constructor_InvalidArguments_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainGrid(0, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainGrid(10, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainGrid(10, 10, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainGrid(10, 10, 2f, 0));
        }

        [Test]
        public void SetCell_RoundTripsValue()
        {
            var grid = new TerrainGrid(8, 8);
            grid.SetCell(3, 5, TerrainCellType.MetalVein);
            Assert.AreEqual(TerrainCellType.MetalVein, grid.GetCell(3, 5));
        }

        [Test]
        public void SetCell_GoldVein_Has750Health()
        {
            var grid = new TerrainGrid(8, 8);
            grid.SetCell(3, 5, TerrainCellType.GoldVein);
            Assert.AreEqual(750, grid.GetCellHealth(3, 5));
        }

        [Test]
        public void SetCell_MetalVein_Has1500Health()
        {
            var grid = new TerrainGrid(8, 8);
            grid.SetCell(4, 5, TerrainCellType.MetalVein);
            Assert.AreEqual(1500, grid.GetCellHealth(4, 5));
        }

        [Test]
        public void SetCell_Earth_Has300Health()
        {
            var grid = new TerrainGrid(8, 8);
            grid.SetCell(3, 5, TerrainCellType.Earth);
            Assert.AreEqual(300, grid.GetCellHealth(3, 5));
        }

        [Test]
        public void SetCellHealth_ClampsToCellMaximum()
        {
            var grid = new TerrainGrid(8, 8);
            grid.SetCell(3, 5, TerrainCellType.GoldVein);
            grid.SetCellHealth(3, 5, 9999);
            Assert.AreEqual(750, grid.GetCellHealth(3, 5));
            grid.SetCellHealth(3, 5, -5);
            Assert.AreEqual(0, grid.GetCellHealth(3, 5));
        }

        [Test]
        public void SetCell_OutOfBounds_Throws()
        {
            var grid = new TerrainGrid(8, 8);
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.SetCell(-1, 0, TerrainCellType.Earth));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.SetCell(8, 0, TerrainCellType.Earth));
        }

        [Test]
        public void SetCell_BumpsOnlyAffectedChunkVersion()
        {
            var grid = new TerrainGrid(64, 64, 2f, 32);

            grid.SetCell(0, 0, TerrainCellType.Earth);
            Assert.AreEqual(1, grid.GetChunkVersion(0, 0));
            Assert.AreEqual(0, grid.GetChunkVersion(1, 0));
            Assert.AreEqual(0, grid.GetChunkVersion(0, 1));

            grid.SetCell(40, 40, TerrainCellType.Earth);
            Assert.AreEqual(1, grid.GetChunkVersion(1, 1));
        }

        [Test]
        public void SetCell_SameValue_DoesNotBumpVersion()
        {
            var grid = new TerrainGrid(16, 16);
            grid.SetCell(1, 1, TerrainCellType.Earth);
            int version = grid.GetChunkVersion(0, 0);

            grid.SetCell(1, 1, TerrainCellType.Earth);
            Assert.AreEqual(version, grid.GetChunkVersion(0, 0));
        }

        [Test]
        public void TryDig_Vein_RemovesCellAndReportsType()
        {
            var grid = new TerrainGrid(8, 8);
            grid.SetCell(2, 2, TerrainCellType.GoldVein);

            bool dug = grid.TryDig(2, 2, out TerrainCellType dugCell);

            Assert.IsTrue(dug);
            Assert.AreEqual(TerrainCellType.GoldVein, dugCell);
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(2, 2));
        }

        [Test]
        public void TryDig_Bedrock_ReturnsFalse()
        {
            var grid = new TerrainGrid(8, 8);
            grid.SetCell(2, 2, TerrainCellType.Bedrock);

            Assert.IsFalse(grid.TryDig(2, 2, out _));
            Assert.AreEqual(TerrainCellType.Bedrock, grid.GetCell(2, 2));
        }

        [Test]
        public void TryDig_Empty_ReturnsFalse()
        {
            var grid = new TerrainGrid(8, 8);
            Assert.IsFalse(grid.TryDig(2, 2, out _));
        }

        [Test]
        public void CellToWorld_UsesPointyTopHexOffsets()
        {
            var grid = new TerrainGrid(10, 10, 2f);

            Assert.AreEqual(grid.OriginX, grid.CellToWorldX(0, 0), 0.0001f);
            Assert.AreEqual(grid.OriginY, grid.CellToWorldZ(0, 0), 0.0001f);
            Assert.AreEqual(
                grid.OriginX + TerrainHex.Sqrt3 * 2f,
                grid.CellToWorldX(1, 0),
                0.0001f);
            Assert.AreEqual(
                grid.OriginX + TerrainHex.Sqrt3 * 2f * 0.5f,
                grid.CellToWorldX(0, 1),
                0.0001f);
            Assert.AreEqual(
                grid.OriginY + 1.5f * 2f,
                grid.CellToWorldZ(0, 1),
                0.0001f);
            Assert.AreEqual(0f, grid.CellToWorldZ(0, 0) + grid.CellToWorldZ(9, 9), 0.0001f);
        }

        [Test]
        public void WorldToCell_RoundTripsCellCenter()
        {
            var grid = new TerrainGrid(16, 16, 2f);

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    grid.WorldToCell(
                        grid.CellToWorldX(x, y),
                        grid.CellToWorldZ(x, y),
                        out int roundTripX,
                        out int roundTripY);
                    Assert.AreEqual(x, roundTripX);
                    Assert.AreEqual(y, roundTripY);
                }
            }
        }

        [Test]
        public void GetNeighbor_ReturnsSixUniqueAdjacentCells()
        {
            var grid = new TerrainGrid(16, 16, 2f);
            var neighbors = new System.Collections.Generic.HashSet<long>();

            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                grid.GetNeighbor(8, 8, direction, out int nx, out int ny);

                Assert.IsTrue(grid.InBounds(nx, ny));
                Assert.AreEqual(1, TerrainHex.Distance(8, 8, nx, ny));
                Assert.IsTrue(neighbors.Add(((long)nx << 32) ^ (uint)ny));

                grid.GetNeighbor(nx, ny, direction + 3, out int backX, out int backY);
                Assert.AreEqual(8, backX);
                Assert.AreEqual(8, backY);
            }

            Assert.AreEqual(TerrainHex.NeighborCount, neighbors.Count);
        }

        [Test]
        public void AreNeighbors_DetectsDiagonalHexNeighbor()
        {
            var grid = new TerrainGrid(16, 16, 2f);

            Assert.IsTrue(grid.AreNeighbors(grid.IndexOf(8, 8), grid.IndexOf(9, 8)));
            Assert.IsTrue(grid.AreNeighbors(grid.IndexOf(8, 8), grid.IndexOf(8, 9)));
            Assert.IsFalse(grid.AreNeighbors(grid.IndexOf(8, 8), grid.IndexOf(9, 9)));
        }

        [Test]
        public void Fill_SetsEveryCell()
        {
            var grid = new TerrainGrid(8, 8);
            grid.Fill(TerrainCellType.Earth);

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    Assert.AreEqual(TerrainCellType.Earth, grid.GetCell(x, y));
                }
            }
        }

        [Test]
        public void CopyCells_ReturnsIndependentSnapshot()
        {
            var grid = new TerrainGrid(4, 4);
            grid.SetCell(0, 0, TerrainCellType.Earth);

            byte[] snapshot = grid.CopyCells();
            grid.SetCell(0, 0, TerrainCellType.Bedrock);

            Assert.AreEqual((byte)TerrainCellType.Earth, snapshot[0]);
        }
    }
}

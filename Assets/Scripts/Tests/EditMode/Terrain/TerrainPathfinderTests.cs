using System.Collections.Generic;
using NUnit.Framework;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Terrain
{
    [TestFixture]
    public sealed class TerrainPathfinderTests
    {
        [Test]
        public void FindPath_StraightLine_ReturnsShortestPath()
        {
            var grid = new TerrainGrid(10, 10, 2f, 8);
            var pathfinder = new TerrainPathfinder(grid);
            var path = new List<TerrainPathStep>();

            bool found = pathfinder.FindPath(1, 1, 5, 1, path);

            Assert.IsTrue(found);
            Assert.AreEqual(5, path.Count);
            Assert.AreEqual(1, path[0].X);
            Assert.AreEqual(5, path[path.Count - 1].X);
        }

        [Test]
        public void FindPath_DiagonalHexNeighbor_ReturnsTwoCellPath()
        {
            var grid = new TerrainGrid(10, 10, 2f, 8);
            var pathfinder = new TerrainPathfinder(grid);
            var path = new List<TerrainPathStep>();

            bool found = pathfinder.FindPath(1, 1, 2, 2, path);

            Assert.IsTrue(found);
            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(1, TerrainHex.Distance(1, 1, 2, 2));
        }

        [Test]
        public void FindPath_AroundWall_ReturnsLongerPath()
        {
            var grid = new TerrainGrid(10, 10, 2f, 8);
            for (int y = 1; y <= 6; y++)
            {
                grid.SetCell(5, y, TerrainCellType.Earth);
            }

            var pathfinder = new TerrainPathfinder(grid);
            var path = new List<TerrainPathStep>();

            bool found = pathfinder.FindPath(2, 3, 8, 3, path);

            Assert.IsTrue(found);
            Assert.Greater(path.Count, 7);
        }

        [Test]
        public void FindPath_Blocked_ReturnsFalseAndEmptyPath()
        {
            var grid = new TerrainGrid(10, 10, 2f, 8);
            for (int y = 0; y < grid.Height; y++)
            {
                grid.SetCell(5, y, TerrainCellType.Earth);
            }

            var pathfinder = new TerrainPathfinder(grid);
            var path = new List<TerrainPathStep>();

            bool found = pathfinder.FindPath(2, 3, 8, 3, path);

            Assert.IsFalse(found);
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void FindPath_BlockedStart_ReturnsFalse()
        {
            var grid = new TerrainGrid(8, 8, 2f, 8);
            grid.SetCell(1, 1, TerrainCellType.Earth);
            var pathfinder = new TerrainPathfinder(grid);

            Assert.IsFalse(pathfinder.FindPath(1, 1, 5, 5, new List<TerrainPathStep>()));
        }

        [Test]
        public void FindPath_IsDeterministic()
        {
            var grid = new TerrainGrid(12, 12, 2f, 8);
            for (int y = 2; y <= 8; y++)
            {
                grid.SetCell(6, y, TerrainCellType.Earth);
            }

            var first = new List<TerrainPathStep>();
            var second = new List<TerrainPathStep>();
            var pathfinderA = new TerrainPathfinder(grid);
            var pathfinderB = new TerrainPathfinder(grid);

            Assert.IsTrue(pathfinderA.FindPath(2, 4, 10, 4, first));
            Assert.IsTrue(pathfinderB.FindPath(2, 4, 10, 4, second));

            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].X, second[i].X);
                Assert.AreEqual(first[i].Y, second[i].Y);
            }
        }

        [Test]
        public void FindPath_AfterDig_OpensShortcut()
        {
            var grid = new TerrainGrid(10, 10, 2f, 8);
            for (int y = 1; y <= 7; y++)
            {
                grid.SetCell(5, y, TerrainCellType.Earth);
            }

            var pathfinder = new TerrainPathfinder(grid);
            var before = new List<TerrainPathStep>();
            Assert.IsTrue(pathfinder.FindPath(2, 4, 8, 4, before));

            grid.TryDig(5, 4, out _);
            var after = new List<TerrainPathStep>();
            Assert.IsTrue(pathfinder.FindPath(2, 4, 8, 4, after));

            Assert.Less(after.Count, before.Count);
        }

        [Test]
        public void FindPathAllowingDig_ThroughWall_ReturnsTunnelPath()
        {
            var grid = new TerrainGrid(10, 10, 2f, 8);
            for (int y = 0; y < grid.Height; y++)
            {
                grid.SetCell(5, y, TerrainCellType.Earth);
            }

            var pathfinder = new TerrainPathfinder(grid);
            var normal = new List<TerrainPathStep>();
            var tunnel = new List<TerrainPathStep>();

            Assert.IsFalse(pathfinder.FindPath(2, 3, 8, 3, normal));
            Assert.IsTrue(pathfinder.FindPathAllowingDig(2, 3, 8, 3, tunnel));
            Assert.Greater(tunnel.Count, 6);
        }

        [Test]
        public void TryFindNearestWalkable_FindsAdjacentCell()
        {
            var grid = new TerrainGrid(8, 8, 2f, 8);
            grid.SetCell(4, 4, TerrainCellType.Earth);
            var pathfinder = new TerrainPathfinder(grid);

            bool found = pathfinder.TryFindNearestWalkable(4, 4, 1, out int x, out int y);

            Assert.IsTrue(found);
            Assert.AreEqual(1, TerrainHex.Distance(4, 4, x, y));
        }
        [Test]
        public void FindPath_BlockedCell_RoutesAroundIt()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var pathfinder = new TerrainPathfinder(grid);
            var path = new List<TerrainPathStep>();
            var blocked = new bool[grid.CellCount];
            blocked[grid.IndexOf(3, 1)] = true;

            bool found = pathfinder.FindPath(1, 1, 5, 1, path, blocked);

            Assert.IsTrue(found);
            Assert.Greater(path.Count, 5);
            for (int i = 0; i < path.Count; i++)
            {
                Assert.IsFalse(path[i].X == 3 && path[i].Y == 1);
            }
        }

        [Test]
        public void FindPath_BlockedGoal_ReturnsFalse()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var pathfinder = new TerrainPathfinder(grid);
            var blocked = new bool[grid.CellCount];
            blocked[grid.IndexOf(5, 1)] = true;

            Assert.IsFalse(pathfinder.FindPath(
                1,
                1,
                5,
                1,
                new List<TerrainPathStep>(),
                blocked));
        }
    }
}

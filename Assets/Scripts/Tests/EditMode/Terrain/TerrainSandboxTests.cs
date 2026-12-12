using System;
using NUnit.Framework;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Terrain
{
    [TestFixture]
    public sealed class TerrainSandboxTests
    {
        [Test]
        public void SpawnWorker_UnwalkableCell_Throws()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            grid.SetCell(2, 2, TerrainCellType.Earth);

            Assert.Throws<ArgumentException>(() => sandbox.SpawnWorker(0, 2, 2));
        }

        [Test]
        public void MoveWorker_ReachesTargetAndIdles()
        {
            TerrainSandbox sandbox = CreateSandbox(out _);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);

            Assert.IsTrue(sandbox.MoveWorker(worker.Id, 6, 2));

            for (int i = 0; i < 200; i++)
            {
                sandbox.Tick();
            }

            Assert.AreEqual(6, worker.CellX);
            Assert.AreEqual(2, worker.CellY);
            Assert.AreEqual(WorkerAction.Idle, worker.Action);
        }

        [Test]
        public void MoveWorker_UnwalkableTarget_ReturnsFalse()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);
            grid.SetCell(4, 2, TerrainCellType.Earth);

            Assert.IsFalse(sandbox.MoveWorker(worker.Id, 4, 2));
        }

        [Test]
        public void DigWorker_AdjacentCell_RemovesIt()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);
            grid.SetCell(3, 2, TerrainCellType.Earth);

            Assert.IsTrue(sandbox.DigWorker(worker.Id, 3, 2));

            for (int i = 0; i < 100; i++)
            {
                sandbox.Tick();
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(WorkerAction.Idle, worker.Action);
        }

        [Test]
        public void DigWorker_FarCell_MovesToAdjacentCellFirst()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);
            grid.SetCell(6, 2, TerrainCellType.Earth);

            Assert.IsTrue(sandbox.DigWorker(worker.Id, 6, 2));

            for (int i = 0; i < 300; i++)
            {
                sandbox.Tick();
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(6, 2));
            Assert.AreEqual(WorkerAction.Idle, worker.Action);
        }

        [Test]
        public void DigWorker_Bedrock_ReturnsFalse()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);
            grid.SetCell(3, 2, TerrainCellType.Bedrock);

            Assert.IsFalse(sandbox.DigWorker(worker.Id, 3, 2));
        }

        [Test]
        public void DigWorker_NoAdjacentWalkableCell_ReturnsFalse()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);

            grid.SetCell(6, 2, TerrainCellType.Earth);
            grid.SetCell(5, 2, TerrainCellType.Earth);
            grid.SetCell(7, 2, TerrainCellType.Earth);
            grid.SetCell(6, 1, TerrainCellType.Earth);
            grid.SetCell(6, 3, TerrainCellType.Earth);

            Assert.IsFalse(sandbox.DigWorker(worker.Id, 6, 2));
        }

        [Test]
        public void DigWorker_EventReportsDugCellType()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);

            TerrainCellType reported = TerrainCellType.Empty;
            sandbox.CellDug += (dugBy, type) => reported = type;

            Assert.IsTrue(sandbox.DigWorker(worker.Id, 3, 2));
            for (int i = 0; i < 100; i++)
            {
                sandbox.Tick();
            }

            Assert.AreEqual(TerrainCellType.GoldVein, reported);
        }

        private static TerrainSandbox CreateSandbox(out TerrainGrid grid)
        {
            grid = new TerrainGrid(16, 16, 2f, 8);
            var map = new TerrainMap(grid, new TerrainSpawn[0], 1);
            return new TerrainSandbox(map);
        }
    }
}

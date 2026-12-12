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
        public void DigWorker_NoAdjacentWalkableCell_TunnelsToTarget()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);

            grid.SetCell(6, 2, TerrainCellType.Earth);
            grid.SetCell(5, 2, TerrainCellType.Earth);
            grid.SetCell(7, 2, TerrainCellType.Earth);
            grid.SetCell(6, 1, TerrainCellType.Earth);
            grid.SetCell(6, 3, TerrainCellType.Earth);
            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                grid.GetNeighbor(6, 2, direction, out int nx, out int ny);
                grid.SetCell(nx, ny, TerrainCellType.Earth);
            }

            Assert.IsTrue(sandbox.DigWorker(worker.Id, 6, 2));

            for (int i = 0; i < 400; i++)
            {
                sandbox.Tick();
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(6, 2));
            Assert.AreEqual(WorkerAction.Idle, worker.Action);
        }

        [Test]
        public void DesignateDigArea_UnreachableTarget_TunnelsToIt()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);

            grid.SetCell(6, 2, TerrainCellType.Earth);
            grid.SetCell(5, 2, TerrainCellType.Earth);
            grid.SetCell(7, 2, TerrainCellType.Earth);
            grid.SetCell(6, 1, TerrainCellType.Earth);
            grid.SetCell(6, 3, TerrainCellType.Earth);
            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                grid.GetNeighbor(6, 2, direction, out int nx, out int ny);
                grid.SetCell(nx, ny, TerrainCellType.Earth);
            }

            Assert.AreEqual(1, sandbox.DesignateDigArea(6, 2, 6, 2));

            for (int i = 0; i < 400; i++)
            {
                sandbox.Tick();
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(6, 2));
            Assert.AreEqual(WorkerAction.Idle, worker.Action);
            Assert.AreEqual(0, sandbox.DesignationCount);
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

        [Test]
        public void DesignateDigArea_AddsOnlyDiggableCells()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(4, 2, TerrainCellType.GoldVein);
            grid.SetCell(5, 2, TerrainCellType.Bedrock);

            int added = sandbox.DesignateDigArea(3, 2, 5, 2);

            Assert.AreEqual(2, added);
            Assert.AreEqual(2, sandbox.DesignationCount);
        }

        [Test]
        public void DesignateDigArea_IdleWorkerDigsAutomatically()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);
            grid.SetCell(3, 2, TerrainCellType.Earth);

            Assert.AreEqual(1, sandbox.DesignateDigArea(3, 2, 3, 2));

            for (int i = 0; i < 100; i++)
            {
                sandbox.Tick();
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(WorkerAction.Idle, worker.Action);
            Assert.AreEqual(0, sandbox.DesignationCount);
        }

        [Test]
        public void DesignateDigArea_WorkerContinuesToNextCell()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(4, 2, TerrainCellType.Earth);

            Assert.AreEqual(2, sandbox.DesignateDigArea(3, 2, 4, 2));

            for (int i = 0; i < 220; i++)
            {
                sandbox.Tick();
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(4, 2));
            Assert.AreEqual(WorkerAction.Idle, worker.Action);
            Assert.AreEqual(0, sandbox.DesignationCount);
        }

        [Test]
        public void DesignateDigArea_TwoWorkersTakeDifferentCells()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            sandbox.SpawnWorker(0, 2, 2);
            sandbox.SpawnWorker(1, 10, 2);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(11, 2, TerrainCellType.Earth);

            Assert.AreEqual(2, sandbox.DesignateDigArea(3, 2, 11, 2));

            for (int i = 0; i < 200; i++)
            {
                sandbox.Tick();
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(11, 2));
            Assert.AreEqual(0, sandbox.DesignationCount);
        }

        [Test]
        public void CancelAllDesignations_StopsAssignedWorker()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            WorkerState worker = sandbox.SpawnWorker(0, 2, 2);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            sandbox.DesignateDigArea(3, 2, 3, 2);
            sandbox.Tick();

            int removed = sandbox.CancelAllDesignations();

            Assert.AreEqual(1, removed);
            Assert.AreEqual(0, sandbox.DesignationCount);
            Assert.AreEqual(WorkerAction.Idle, worker.Action);
            Assert.AreEqual(TerrainCellType.Earth, grid.GetCell(3, 2));
        }

        [Test]
        public void CancelDesignationArea_RemovesOnlySelectedCells()
        {
            TerrainSandbox sandbox = CreateSandbox(out TerrainGrid grid);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(10, 2, TerrainCellType.Earth);
            sandbox.DesignateDigArea(3, 2, 10, 2);

            int removed = sandbox.CancelDesignationArea(3, 2, 3, 2);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(1, sandbox.DesignationCount);
            Assert.AreEqual(TerrainCellType.Earth, grid.GetCell(3, 2));
        }

        private static TerrainSandbox CreateSandbox(out TerrainGrid grid)
        {
            grid = new TerrainGrid(16, 16, 2f, 8);
            var map = new TerrainMap(grid, new TerrainSpawn[0], 1);
            return new TerrainSandbox(map);
        }
    }
}

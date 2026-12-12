using NUnit.Framework;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class DigDesignationSystemTests
    {
        [Test]
        public void DesignateDisk_RadiusOne_AddsSevenDiggableCells()
        {
            var grid = FillEarthDisk(new TerrainGrid(16, 16, 4f, 8), 8, 8, 1);
            var system = CreateSystem(grid);

            int added = system.DesignateDisk(0, 8, 8, 1);

            Assert.AreEqual(7, added);
            Assert.AreEqual(7, system.DesignationCount);
        }

        [Test]
        public void CancelDisk_RemovesOnlyCellsInsideDisk()
        {
            var grid = FillEarthDisk(new TerrainGrid(16, 16, 4f, 8), 8, 8, 2);
            var world = new World(8, 8);
            var system = CreateSystem(grid);

            system.DesignateDisk(0, 8, 8, 2);
            int removed = system.CancelDisk(world, 8, 8, 1);

            Assert.AreEqual(7, removed);
            Assert.AreEqual(12, system.DesignationCount);
        }

        [Test]
        public void CopyDesignatedCellsInDisk_ReturnsOnlyMatchingCells()
        {
            var grid = FillEarthDisk(new TerrainGrid(16, 16, 4f, 8), 8, 8, 2);
            var system = CreateSystem(grid);
            var cells = new System.Collections.Generic.List<int>();

            system.DesignateDisk(0, 8, 8, 2);
            system.CopyDesignatedCellsInDisk(8, 8, 1, cells);

            Assert.AreEqual(7, cells.Count);
        }

        [Test]
        public void DesignateArea_AddsOnlyDiggableCellsAndSkipsDuplicates()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(4, 2, TerrainCellType.GoldVein);
            grid.SetCell(5, 2, TerrainCellType.Bedrock);
            var system = CreateSystem(grid);

            int added = system.DesignateArea(0, 3, 2, 5, 2);
            int duplicate = system.DesignateArea(0, 3, 2, 5, 2);

            Assert.AreEqual(2, added);
            Assert.AreEqual(0, duplicate);
            Assert.AreEqual(2, system.DesignationCount);
        }

        [Test]
        public void Tick_IdleWorkerGetsNearestDesignation()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(8, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            system.DesignateArea(0, 3, 2, 8, 2);
            system.Tick(world);

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(UnitOrderType.Dig, unit.Order.Type);
            Assert.AreEqual(3, unit.Order.CellX);
            Assert.AreEqual(2, unit.Order.CellY);
        }

        [Test]
        public void Tick_TwoWorkersTakeDifferentCells()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(9, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId first = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            EntityId second = world.CreateUnit(SimTestData.WorkerState(cellX: 10, cellY: 2));
            var system = CreateSystem(grid);

            system.DesignateArea(0, 3, 2, 9, 2);
            system.Tick(world);

            Assert.AreEqual(UnitOrderType.Dig, world.GetUnitRef(first).Order.Type);
            Assert.AreEqual(UnitOrderType.Dig, world.GetUnitRef(second).Order.Type);
            Assert.AreNotEqual(
                world.GetUnitRef(first).Order.CellX,
                world.GetUnitRef(second).Order.CellX);
        }

        [Test]
        public void CancelArea_ClearsAssignmentAndOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            system.DesignateArea(0, 3, 2, 3, 2);
            system.Tick(world);
            int removed = system.CancelArea(world, 3, 2, 3, 2);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(0, system.DesignationCount);
            Assert.IsFalse(world.GetUnitRef(id).Order.HasOrder);
        }

        [Test]
        public void CancelAll_ClearsAllDesignations()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(4, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            system.DesignateArea(0, 3, 2, 4, 2);
            system.Tick(world);
            int removed = system.CancelAll(world);

            Assert.AreEqual(2, removed);
            Assert.AreEqual(0, system.DesignationCount);
            Assert.IsFalse(world.GetUnitRef(id).Order.HasOrder);
        }

        [Test]
        public void Tick_ForeignWorker_DoesNotTakeDesignation()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId foreign = world.CreateUnit(SimTestData.WorkerState(ownerPlayer: 1, cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            system.DesignateArea(0, 3, 2, 3, 2);
            system.Tick(world);

            Assert.IsFalse(world.GetUnitRef(foreign).Order.HasOrder);
            Assert.AreEqual(1, system.DesignationCount);
        }

        [Test]
        public void Tick_UnreachableCell_IsNotAssigned()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                grid.GetNeighbor(3, 2, direction, out int nx, out int ny);
                grid.SetCell(nx, ny, TerrainCellType.Bedrock);
            }

            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 8, cellY: 8));
            var system = CreateSystem(grid);

            system.DesignateArea(0, 3, 2, 3, 2);
            system.Tick(world);

            Assert.IsFalse(world.GetUnitRef(id).Order.HasOrder);
            Assert.AreEqual(1, system.DesignationCount);
        }

        [Test]
        public void Tick_WithDigSystem_DigsAllDesignatedCells()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(4, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var pathfinder = new TerrainPathfinder(grid);
            var planner = new TerrainDigPlanner(grid, pathfinder);
            var designation = new DigDesignationSystem(grid, planner);
            var dig = new TerrainDigSystem(grid, planner, SimTestData.WorkerCatalog());

            designation.DesignateArea(0, 3, 2, 4, 2);

            for (int i = 0; i < 200; i++)
            {
                designation.Tick(world);
                dig.Tick(world);
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(4, 2));
            Assert.AreEqual(0, designation.DesignationCount);
        }

        private static TerrainGrid FillEarthDisk(
            TerrainGrid grid,
            int centerX,
            int centerY,
            int radius)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (TerrainHex.Distance(centerX, centerY, x, y) <= radius)
                    {
                        grid.SetCell(x, y, TerrainCellType.Earth);
                    }
                }
            }

            return grid;
        }

        private static DigDesignationSystem CreateSystem(TerrainGrid grid)
        {
            var planner = new TerrainDigPlanner(grid, new TerrainPathfinder(grid));
            return new DigDesignationSystem(grid, planner);
        }
    }
}

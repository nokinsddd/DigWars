using System.Collections.Generic;
using NUnit.Framework;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class DigDesignationSystemTests
    {
        [Test]
        public void DesignateCells_AddsOnlyDiggableAndSkipsDuplicates()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(5, 2, TerrainCellType.Bedrock);
            var system = CreateSystem(grid);
            var cells = new List<int>
            {
                grid.IndexOf(3, 2),
                grid.IndexOf(4, 2),
                grid.IndexOf(5, 2),
                grid.IndexOf(3, 2)
            };

            int added = system.DesignateCells(0, cells);

            Assert.AreEqual(1, added);
            Assert.AreEqual(1, system.DesignationCount);
        }

        [Test]
        public void CancelCells_RemovesOnlyGivenCells()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(10, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            var system = CreateSystem(grid);
            var cells = new List<int>
            {
                grid.IndexOf(3, 2),
                grid.IndexOf(10, 2)
            };

            system.DesignateCells(0, cells);
            int removed = system.CancelCells(world, new List<int> { grid.IndexOf(3, 2) });

            Assert.AreEqual(1, removed);
            Assert.AreEqual(1, system.DesignationCount);
        }

        [Test]
        public void CopyDesignatedCellsIn_ReturnsOnlyMatchingCells()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            grid.SetCell(10, 2, TerrainCellType.Earth);
            var system = CreateSystem(grid);
            var all = new List<int>
            {
                grid.IndexOf(3, 2),
                grid.IndexOf(10, 2)
            };

            system.DesignateCells(0, all);
            var selected = new List<int> { grid.IndexOf(3, 2), grid.IndexOf(4, 2) };
            var copied = new List<int>();
            system.CopyDesignatedCellsIn(selected, copied);

            Assert.AreEqual(1, copied.Count);
            Assert.AreEqual(grid.IndexOf(3, 2), copied[0]);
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
        public void Tick_ManualWorker_DoesNotAutoAssign()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            UnitState state = SimTestData.WorkerState(cellX: 2, cellY: 2);
            state.BehaviorMode = WorkerBehaviorMode.Manual;
            EntityId id = world.CreateUnit(state);
            var system = CreateSystem(grid);
            system.DesignateCells(0, new List<int> { grid.IndexOf(3, 2) });

            system.Tick(world);

            Assert.IsFalse(world.GetUnitRef(id).Order.HasOrder);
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
        public void TryAssignUnit_SameCell_AcceptsMultipleWorkers()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId first = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            EntityId second = world.CreateUnit(SimTestData.WorkerState(cellX: 4, cellY: 2));
            EntityId foreign = world.CreateUnit(
                SimTestData.WorkerState(ownerPlayer: 1, cellX: 5, cellY: 2));
            var system = CreateSystem(grid);
            system.DesignateArea(0, 3, 2, 3, 2);

            Assert.IsTrue(system.TryAssignUnit(world, first, 3, 2));
            Assert.IsTrue(system.TryAssignUnit(world, second, 3, 2));
            Assert.IsFalse(system.TryAssignUnit(world, foreign, 3, 2));

            system.Tick(world);

            Assert.AreEqual(UnitOrderType.Dig, world.GetUnitRef(first).Order.Type);
            Assert.AreEqual(UnitOrderType.Dig, world.GetUnitRef(second).Order.Type);
            Assert.AreEqual(3, world.GetUnitRef(first).Order.CellX);
            Assert.AreEqual(3, world.GetUnitRef(second).Order.CellX);
            Assert.AreEqual(2, system.GetDiggerCount(3, 2));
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
        public void Tick_TargetDugWhileMoving_ReassignsToNearestSameVein()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            grid.SetCell(4, 2, TerrainCellType.GoldVein);
            grid.SetCell(5, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 8, cellY: 2));
            var system = CreateSystem(grid);
            system.DesignateArea(0, 3, 2, 5, 2);
            Assert.IsTrue(system.TryAssignUnit(world, id, 3, 2));

            Assert.IsTrue(grid.TryDig(3, 2, out _));
            system.Tick(world);

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(UnitOrderType.Dig, unit.Order.Type);
            Assert.AreEqual(5, unit.Order.CellX);
            Assert.AreEqual(2, unit.Order.CellY);
        }

        [Test]
        public void Tick_TargetDugAndVeinExhausted_RestoresPreviousOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 8, cellY: 2));
            var system = CreateSystem(grid);
            system.DesignateArea(0, 3, 2, 3, 2);
            Assert.IsTrue(system.TryAssignUnit(world, id, 3, 2));
            world.GetUnitRef(id).PreviousOrder = new UnitOrder(
                UnitOrderType.Move,
                10,
                10);

            Assert.IsTrue(grid.TryDig(3, 2, out _));
            system.Tick(world);

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(UnitOrderType.Move, unit.Order.Type);
            Assert.AreEqual(10, unit.Order.CellX);
            Assert.AreEqual(10, unit.Order.CellY);
            Assert.IsFalse(unit.PreviousOrder.HasOrder);
        }

        [Test]
        public void CancelArea_ClearsAllAssignedWorkers()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId first = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            EntityId second = world.CreateUnit(SimTestData.WorkerState(cellX: 4, cellY: 2));
            var system = CreateSystem(grid);
            system.DesignateArea(0, 3, 2, 3, 2);
            Assert.IsTrue(system.TryAssignUnit(world, first, 3, 2));
            Assert.IsTrue(system.TryAssignUnit(world, second, 3, 2));

            int removed = system.CancelArea(world, 3, 2, 3, 2);

            Assert.AreEqual(1, removed);
            Assert.IsFalse(world.GetUnitRef(first).Order.HasOrder);
            Assert.IsFalse(world.GetUnitRef(second).Order.HasOrder);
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
            var designation = new DigDesignationSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
            var dig = new TerrainDigSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());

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

        [Test]
        public void DesignateCells_UnexploredEmpty_KeptUntilRevealedThenRemoved()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(4, 2, TerrainCellType.Empty);
            var world = new World(8, 8);
            var fog = new FogOfWar(grid, 2);
            var system = CreateSystem(grid);
            system.SetFog(fog);

            int added = system.DesignateCells(0, new List<int> { grid.IndexOf(4, 2) });

            Assert.AreEqual(1, added);
            system.Tick(world);
            Assert.IsTrue(system.IsDesignated(4, 2));

            Reveal(fog, 4, 2);
            system.Tick(world);

            Assert.IsFalse(system.IsDesignated(4, 2));
            Assert.AreEqual(0, system.DesignationCount);
        }

        [Test]
        public void DesignateCells_UnexploredDiggable_StaysAfterReveal()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            var fog = new FogOfWar(grid, 2);
            var system = CreateSystem(grid);
            system.SetFog(fog);

            int added = system.DesignateCells(0, new List<int> { grid.IndexOf(3, 2) });
            Reveal(fog, 3, 2);
            system.Tick(world);

            Assert.AreEqual(1, added);
            Assert.IsTrue(system.IsDesignated(3, 2));
            Assert.AreEqual(1, system.DesignationCount);
        }

        [Test]
        public void DesignateCells_RevealedEmpty_IsRejected()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(4, 2, TerrainCellType.Empty);
            var fog = new FogOfWar(grid, 2);
            var system = CreateSystem(grid);
            system.SetFog(fog);
            Reveal(fog, 4, 2);

            int added = system.DesignateCells(0, new List<int> { grid.IndexOf(4, 2) });

            Assert.AreEqual(0, added);
            Assert.AreEqual(0, system.DesignationCount);
        }

        private static void Reveal(FogOfWar fog, int cellX, int cellY)
        {
            var mask = new bool[fog.Width * fog.Height];
            var marked = new List<int> { cellY * fog.Width + cellX };
            mask[marked[0]] = true;
            fog.ApplyVisibility(0, mask, marked);
        }

        private static DigDesignationSystem CreateSystem(TerrainGrid grid)
        {
            var planner = new TerrainDigPlanner(grid, new TerrainPathfinder(grid));
            return new DigDesignationSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
        }
    }
}

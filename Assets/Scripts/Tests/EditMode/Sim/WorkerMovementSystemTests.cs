using System;
using NUnit.Framework;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class WorkerMovementSystemTests
    {
        [Test]
        public void Tick_MoveOrder_WalksToTargetAndClearsOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new WorkerMovementSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Move, 4, 2);

            for (int i = 0; i < 30; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(4, unit.CellX);
            Assert.AreEqual(2, unit.CellY);
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.IsFalse(unit.Order.HasOrder);
            Assert.AreEqual(unit.WorldX, grid.CellToWorldX(4, 2), 0.001f);
        }

        [Test]
        public void Tick_OrderChangedFromMove_PreservesNewOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new WorkerMovementSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog());
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.Order = new UnitOrder(UnitOrderType.Build, 3, 2);
            unit.PreviousOrder = new UnitOrder(UnitOrderType.Dig, 4, 2);
            unit.Activity = UnitActivity.Moving;

            system.Tick(world);

            unit = ref world.GetUnitRef(id);
            Assert.AreEqual(UnitOrderType.Build, unit.Order.Type);
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.AreEqual(UnitOrderType.Dig, unit.PreviousOrder.Type);
        }

        [Test]
        public void Tick_BlockedTarget_RejectsOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(4, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new WorkerMovementSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Move, 4, 2);
            system.Tick(world);

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(2, unit.CellX);
            Assert.AreEqual(2, unit.CellY);
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_RedirectMidSegment_DoesNotSnapToCellCenter()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new WorkerMovementSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Move, 6, 2);

            for (int i = 0; i < 4; i++)
            {
                system.Tick(world);
            }

            UnitState before = world.GetUnitRef(id);
            float centerX = grid.CellToWorldX(2, 2);
            float centerZ = grid.CellToWorldZ(2, 2);
            Assert.Greater(
                Distance(before.WorldX, before.WorldZ, centerX, centerZ),
                0.5f);

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Move, 2, 5);
            system.Tick(world);

            UnitState after = world.GetUnitRef(id);
            Assert.Less(
                Distance(after.WorldX, after.WorldZ, before.WorldX, before.WorldZ),
                1.5f);
            Assert.Greater(
                Distance(after.WorldX, after.WorldZ, centerX, centerZ),
                0.5f);
        }

        [Test]
        public void Tick_NewMoveOrder_ReplacesPath()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new WorkerMovementSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Move, 6, 2);
            system.Tick(world);
            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Move, 2, 5);

            for (int i = 0; i < 40; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(2, unit.CellX);
            Assert.AreEqual(5, unit.CellY);
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
        }

        private static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        [Test]
        public void Tick_NonMoveOrder_DoesNotMove()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new WorkerMovementSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 4, 2);
            system.Tick(world);

            Assert.AreEqual(2, world.GetUnitRef(id).CellX);
            Assert.AreEqual(UnitActivity.Idle, world.GetUnitRef(id).Activity);
        }
    }
}

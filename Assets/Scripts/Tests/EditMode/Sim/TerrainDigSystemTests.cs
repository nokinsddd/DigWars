using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class TerrainDigSystemTests
    {
        [Test]
        public void Tick_DigAdjacentCell_DigsAndClearsOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 40; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_DigPublishesCellDugEvent()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 200; i++)
            {
                system.Tick(world);
            }

            Assert.IsTrue(world.Events.TryDequeue(out SimEvent simEvent));
            Assert.AreEqual(SimEventType.CellDug, simEvent.Type);
            Assert.AreEqual(3, simEvent.CellX);
            Assert.AreEqual(2, simEvent.CellY);
            Assert.AreEqual((int)TerrainCellType.GoldVein, simEvent.Value);
        }

        [Test]
        public void Tick_UnreachableTarget_TunnelsThroughWall()
        {
            var grid = new TerrainGrid(10, 10, 4f, 8);
            for (int y = 0; y < grid.Height; y++)
            {
                grid.SetCell(5, y, TerrainCellType.Earth);
            }

            grid.SetCell(6, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 6, 2);

            for (int i = 0; i < 400; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(6, 2));
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_DigGoldVein_AddsCargo()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 200; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(ResourceType.Gold, unit.CargoType);
            Assert.AreEqual(10, unit.CargoAmount);
        }

        [Test]
        public void Tick_CargoWouldOverflow_DoesNotStartDig()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 5;
            unit.Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());

            system.Tick(world);

            Assert.AreEqual(TerrainCellType.GoldVein, grid.GetCell(3, 2));
            Assert.IsFalse(world.GetUnitRef(id).Order.HasOrder);
        }

        [Test]
        public void Tick_DifferentCargoType_DoesNotStartDig()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.MetalVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 5;
            unit.Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());

            system.Tick(world);

            Assert.AreEqual(TerrainCellType.MetalVein, grid.GetCell(3, 2));
            Assert.IsFalse(world.GetUnitRef(id).Order.HasOrder);
        }

        [Test]
        public void Tick_TwoWorkersOnSameCell_DigFaster()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId first = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            EntityId second = world.CreateUnit(SimTestData.WorkerState(cellX: 4, cellY: 2));
            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());

            world.GetUnitRef(first).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);
            world.GetUnitRef(second).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 13; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.IsFalse(world.GetUnitRef(first).Order.HasOrder);
            Assert.IsFalse(world.GetUnitRef(second).Order.HasOrder);
        }

        [Test]
        public void Tick_OrderChangedFromDig_PreservesNewOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.Order = new UnitOrder(UnitOrderType.Build, 3, 2);
            unit.PreviousOrder = new UnitOrder(UnitOrderType.Dig, 4, 2);
            unit.Activity = UnitActivity.Digging;
            unit.DigCellX = 3;
            unit.DigCellY = 2;

            system.Tick(world);

            unit = ref world.GetUnitRef(id);
            Assert.AreEqual(UnitOrderType.Build, unit.Order.Type);
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.AreEqual(UnitOrderType.Dig, unit.PreviousOrder.Type);
        }

        [Test]
        public void Tick_DigVein_ReducesHealthBeforeDigging()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 24; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(TerrainCellType.GoldVein, grid.GetCell(3, 2));
            Assert.Less(grid.GetCellHealth(3, 2), 1500);
            Assert.Greater(grid.GetCellHealth(3, 2), 0);

            for (int i = 0; i < 200; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(0, grid.GetCellHealth(3, 2));
        }

        [Test]
        public void Tick_NonDigOrder_DoesNotDig()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.ResourceYield());

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Move, 3, 2);
            system.Tick(world);

            Assert.AreEqual(TerrainCellType.Earth, grid.GetCell(3, 2));
            Assert.AreEqual(UnitActivity.Idle, world.GetUnitRef(id).Activity);
        }
    }
}

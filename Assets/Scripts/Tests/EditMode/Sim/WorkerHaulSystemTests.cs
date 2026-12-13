using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class WorkerHaulSystemTests
    {
        [Test]
        public void Tick_AdjacentToRefinery_DepositsCargo()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            EntityId refinery = factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                4,
                2);

            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 3, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(worker);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 10;
            unit.IsHauling = true;

            var system = new WorkerHaulSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog,
                SimTestData.WorkerCatalog());
            system.Tick(world);

            Assert.IsTrue(world.TryGetBuilding(refinery, out BuildingState building));
            Assert.AreEqual(10, building.BufferGold);
            Assert.AreEqual(0, world.GetUnitRef(worker).CargoAmount);
            Assert.AreEqual(ResourceType.None, world.GetUnitRef(worker).CargoType);
            Assert.IsFalse(world.GetUnitRef(worker).IsHauling);
        }

        [Test]
        public void Tick_FullBuffer_DepositsOnlyAvailableSpace()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            var catalog = SimTestData.BuildingCatalog(bufferCapacity: 5);
            var factory = new BuildingFactory(catalog);
            EntityId refinery = factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                4,
                2);

            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 3, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(worker);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 10;
            unit.IsHauling = true;

            var system = new WorkerHaulSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog,
                SimTestData.WorkerCatalog());
            system.Tick(world);

            Assert.IsTrue(world.TryGetBuilding(refinery, out BuildingState building));
            Assert.AreEqual(5, building.BufferGold);
            Assert.AreEqual(5, world.GetUnitRef(worker).CargoAmount);
            Assert.IsFalse(world.GetUnitRef(worker).IsHauling);
        }

        [Test]
        public void Tick_NoOrderWithCargo_StartsHaulOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            factory.CreateBuilding(world, SimTestData.RefineryId, 0, 6, 2);

            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(worker);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 10;

            var system = new WorkerHaulSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog,
                SimTestData.WorkerCatalog());
            system.Tick(world);

            UnitState result = world.GetUnitRef(worker);
            Assert.IsTrue(result.IsHauling);
            Assert.AreEqual(UnitOrderType.Move, result.Order.Type);
        }
    }
}

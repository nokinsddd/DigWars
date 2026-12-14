using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class ConstructionSystemTests
    {
        [Test]
        public void PlaceBuilding_SpendsResourcesAndCreatesFoundation()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var system = new ConstructionSystem(grid, catalog, factory);
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);

            bool placed = system.TryPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5,
                out EntityId buildingId);

            Assert.IsTrue(placed);
            Assert.AreEqual(50, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(25, world.GetResource(0, ResourceType.Metal));
            Assert.IsFalse(world.GetBuildingRef(buildingId).IsConstructed);
            Assert.AreEqual(0f, world.GetBuildingRef(buildingId).ConstructionProgress);
        }

        [Test]
        public void WorkerBuildSystem_WorkerBuildsBarracks()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var construction = new ConstructionSystem(grid, catalog, factory);
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);

            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            Assert.IsTrue(construction.TryPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5,
                out EntityId buildingId));
            ref UnitState unit = ref world.GetUnitRef(worker);
            unit.Order = new UnitOrder(
                UnitOrderType.Build,
                5,
                5,
                buildingId);

            var unitCatalog = SimTestData.WorkerCatalog();
            var buildSystem = new WorkerBuildSystem(
                grid,
                new TerrainPathfinder(grid),
                unitCatalog,
                catalog);

            for (int i = 0; i < 500; i++)
            {
                buildSystem.Tick(world);
            }

            Assert.IsTrue(world.GetBuildingRef(buildingId).IsConstructed);
            Assert.IsFalse(world.GetUnitRef(worker).Order.HasOrder);
        }

        [Test]
        public void DemolishBuilding_RefundsHalfAndRemovesBuilding()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var system = new ConstructionSystem(grid, catalog, factory);
            EntityId buildingId = factory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5,
                isConstructed: true);

            bool demolished = system.TryDemolishBuilding(
                world,
                buildingId,
                0,
                out int refundGold,
                out int refundMetal);

            Assert.IsTrue(demolished);
            Assert.IsFalse(world.IsAlive(buildingId));
            Assert.AreEqual(0, world.BuildingCount);
            Assert.AreEqual(75, refundGold);
            Assert.AreEqual(38, refundMetal);
            Assert.AreEqual(75, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(38, world.GetResource(0, ResourceType.Metal));
        }

        [Test]
        public void DemolishBuilding_EnemyOrMainBase_IsRejected()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var system = new ConstructionSystem(grid, catalog, factory);
            EntityId enemyBarracks = factory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                1,
                5,
                5,
                isConstructed: true);
            EntityId ownBase = factory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                0,
                9,
                9,
                isConstructed: true);

            Assert.IsFalse(system.TryDemolishBuilding(
                world,
                enemyBarracks,
                0,
                out _,
                out _));
            Assert.IsFalse(system.TryDemolishBuilding(
                world,
                ownBase,
                0,
                out _,
                out _));
            Assert.IsTrue(world.IsAlive(enemyBarracks));
            Assert.IsTrue(world.IsAlive(ownBase));
        }

        [Test]
        public void PlaceBuilding_InsufficientResources_ReturnsFalse()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var system = new ConstructionSystem(grid, catalog, factory);

            Assert.IsFalse(system.TryPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5,
                out _));
            Assert.AreEqual(0, world.BuildingCount);
        }

        [Test]
        public void PlaceBuilding_OccupiedCell_ReturnsFalse()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var system = new ConstructionSystem(grid, catalog, factory);
            world.AddResource(0, ResourceType.Gold, 400);
            world.AddResource(0, ResourceType.Metal, 200);

            Assert.IsTrue(system.TryPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5,
                out _));
            Assert.IsFalse(system.TryPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5,
                out _));
        }
        [Test]
        public void WorkerBuildSystem_TwoWorkersBuildFaster()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var construction = new ConstructionSystem(grid, catalog, factory);
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);

            EntityId first = world.CreateUnit(SimTestData.WorkerState(cellX: 4, cellY: 5));
            EntityId second = world.CreateUnit(SimTestData.WorkerState(cellX: 6, cellY: 5));
            Assert.IsTrue(construction.TryPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5,
                out EntityId buildingId));

            world.GetUnitRef(first).Order = new UnitOrder(
                UnitOrderType.Build,
                5,
                5,
                buildingId);
            world.GetUnitRef(second).Order = new UnitOrder(
                UnitOrderType.Build,
                5,
                5,
                buildingId);

            var buildSystem = new WorkerBuildSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                catalog);

            for (int i = 0; i < 160; i++)
            {
                buildSystem.Tick(world);
            }

            Assert.IsTrue(world.GetBuildingRef(buildingId).IsConstructed);
            Assert.IsFalse(world.GetUnitRef(first).Order.HasOrder);
            Assert.IsFalse(world.GetUnitRef(second).Order.HasOrder);
        }

        [Test]
        public void WorkerBuildSystem_TargetCompletedByOther_RestoresPreviousOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var construction = new ConstructionSystem(grid, catalog, factory);
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);

            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 4, cellY: 5));
            Assert.IsTrue(construction.TryPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5,
                out EntityId buildingId));
            world.GetUnitRef(worker).Order = new UnitOrder(
                UnitOrderType.Build,
                5,
                5,
                buildingId);
            world.GetUnitRef(worker).PreviousOrder = new UnitOrder(
                UnitOrderType.Move,
                10,
                10);
            world.GetBuildingRef(buildingId).IsConstructed = true;

            var buildSystem = new WorkerBuildSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                catalog);
            buildSystem.Tick(world);

            UnitState unit = world.GetUnitRef(worker);
            Assert.AreEqual(UnitOrderType.Move, unit.Order.Type);
            Assert.AreEqual(10, unit.Order.CellX);
            Assert.AreEqual(10, unit.Order.CellY);
            Assert.IsFalse(unit.PreviousOrder.HasOrder);
        }

        [Test]
        public void WorkerBuildSystem_OrderChangedFromBuild_PreservesNewOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 4, cellY: 5));
            ref UnitState unit = ref world.GetUnitRef(worker);
            unit.Order = new UnitOrder(UnitOrderType.Dig, 3, 2);
            unit.PreviousOrder = new UnitOrder(UnitOrderType.Build, 5, 5);
            unit.Activity = UnitActivity.Building;

            var buildSystem = new WorkerBuildSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                catalog);
            buildSystem.Tick(world);

            unit = ref world.GetUnitRef(worker);
            Assert.AreEqual(UnitOrderType.Dig, unit.Order.Type);
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.AreEqual(UnitOrderType.Build, unit.PreviousOrder.Type);
        }

        [Test]
        public void CanPlaceBuilding_ValidCell_DoesNotSpendResources()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var system = new ConstructionSystem(grid, catalog, factory);
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);

            bool canPlace = system.CanPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5);

            Assert.IsTrue(canPlace);
            Assert.AreEqual(200, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(100, world.GetResource(0, ResourceType.Metal));
            Assert.AreEqual(0, world.BuildingCount);
        }

        [Test]
        public void CanPlaceBuilding_OccupiedCell_ReturnsFalse()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var system = new ConstructionSystem(grid, catalog, factory);
            world.AddResource(0, ResourceType.Gold, 400);
            world.AddResource(0, ResourceType.Metal, 200);

            Assert.IsTrue(system.TryPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5,
                out _));
            Assert.IsFalse(system.CanPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5));
        }

        [Test]
        public void CanPlaceBuilding_InsufficientResources_ReturnsFalse()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            var system = new ConstructionSystem(grid, catalog, factory);

            Assert.IsFalse(system.CanPlaceBuilding(
                world,
                SimTestData.BarracksId,
                0,
                5,
                5));
        }
    }
}

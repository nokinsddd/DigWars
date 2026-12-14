using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class ProductionSystemTests
    {
        [Test]
        public void QueueWorker_SpendsResourcesAndStartsProduction()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.WorkerCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId baseId = buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                0,
                4,
                4);
            world.AddResource(0, ResourceType.Gold, 100);

            var system = new ProductionSystem(grid, unitCatalog, unitFactory, unitCap: 10);

            Assert.IsTrue(system.TryQueueWorker(
                world,
                baseId,
                0,
                SimTestData.WorkerId));
            Assert.AreEqual(50, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(0, world.GetBuildingRef(baseId).ProductionUnitDefinitionIndex);

            for (int i = 0; i < 130; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(1, world.CountUnits(0));
            Assert.AreEqual(-1, world.GetBuildingRef(baseId).ProductionUnitDefinitionIndex);
        }

        [Test]
        public void QueueInfantry_BarracksProducesInfantry()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.CombatCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId barracksId = buildingFactory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                0,
                4,
                4,
                isConstructed: true);
            world.AddResource(0, ResourceType.Gold, 100);
            world.AddResource(0, ResourceType.Metal, 100);
            var system = new ProductionSystem(grid, unitCatalog, unitFactory, unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                barracksId,
                0,
                SimTestData.InfantryId));
            Assert.AreEqual(65, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(75, world.GetResource(0, ResourceType.Metal));

            for (int i = 0; i < 170; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(1, world.CountUnits(0));
            UnitState unit = world.GetUnitAt(0);
            Assert.AreEqual(UnitType.Infantry, unit.Type);
        }

        [Test]
        public void QueueSteamLance_BarracksProducesSteamLance()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.FullCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId barracksId = buildingFactory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                0,
                4,
                4,
                isConstructed: true);
            world.AddResource(0, ResourceType.Gold, 100);
            world.AddResource(0, ResourceType.Metal, 100);
            var system = new ProductionSystem(grid, unitCatalog, unitFactory, unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                barracksId,
                0,
                SimTestData.SteamLanceId));

            for (int i = 0; i < 220; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(1, world.CountUnits(0));
            Assert.AreEqual(UnitType.SteamLance, world.GetUnitAt(0).Type);
        }

        [Test]
        public void QueueSteamTank_HangarProducesTank()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.FullCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId hangarId = buildingFactory.CreateBuilding(
                world,
                SimTestData.HangarId,
                0,
                4,
                4,
                isConstructed: true);
            world.AddResource(0, ResourceType.Gold, 500);
            world.AddResource(0, ResourceType.Metal, 500);
            var system = new ProductionSystem(grid, unitCatalog, unitFactory, unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                hangarId,
                0,
                SimTestData.SteamTankId));

            for (int i = 0; i < 720; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(1, world.CountUnits(0));
            Assert.AreEqual(UnitType.SteamTank, world.GetUnitAt(0).Type);
        }

        [Test]
        public void QueueWorker_InsufficientResources_ReturnsFalse()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.WorkerCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId baseId = buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                0,
                4,
                4);
            var system = new ProductionSystem(grid, unitCatalog, unitFactory);

            Assert.IsFalse(system.TryQueueWorker(
                world,
                baseId,
                0,
                SimTestData.WorkerId));
            Assert.AreEqual(-1, world.GetBuildingRef(baseId).ProductionUnitDefinitionIndex);
        }

        [Test]
        public void QueueWorker_AtUnitCap_ReturnsFalse()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.WorkerCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId baseId = buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                0,
                4,
                4);
            world.AddResource(0, ResourceType.Gold, 100);
            world.CreateUnit(SimTestData.WorkerState());
            var system = new ProductionSystem(grid, unitCatalog, unitFactory, unitCap: 1);

            Assert.IsFalse(system.TryQueueWorker(
                world,
                baseId,
                0,
                SimTestData.WorkerId));
        }
        [Test]
        public void QueueDrillingMachine_FromHangar_ProducesMachine()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.FullCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId hangarId = buildingFactory.CreateBuilding(
                world,
                SimTestData.HangarId,
                0,
                4,
                4);
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);
            var system = new ProductionSystem(
                grid,
                unitCatalog,
                unitFactory,
                unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                hangarId,
                0,
                SimTestData.DrillingMachineId));
            Assert.AreEqual(80, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(20, world.GetResource(0, ResourceType.Metal));

            for (int i = 0; i < 320; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(1, world.CountUnits(0));
            UnitState unit = world.GetUnitAt(0);
            Assert.AreEqual(UnitType.DrillingMachine, unit.Type);
        }
        [Test]
        public void QueueSteamWalker_FromHangar_ProducesWalker()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.FullCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId hangarId = buildingFactory.CreateBuilding(
                world,
                SimTestData.HangarId,
                0,
                4,
                4);
            world.AddResource(0, ResourceType.Gold, 300);
            world.AddResource(0, ResourceType.Metal, 200);
            var system = new ProductionSystem(
                grid,
                unitCatalog,
                unitFactory,
                unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                hangarId,
                0,
                SimTestData.SteamWalkerId));
            Assert.AreEqual(80, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(40, world.GetResource(0, ResourceType.Metal));

            for (int i = 0; i < 580; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(1, world.CountUnits(0));
            UnitState unit = world.GetUnitAt(0);
            Assert.AreEqual(UnitType.SteamWalker, unit.Type);
        }
        [Test]
        public void QueueDifferentUnitWhileProducing_IsRejected()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.FullCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId hangarId = buildingFactory.CreateBuilding(
                world,
                SimTestData.HangarId,
                0,
                4,
                4);
            world.AddResource(0, ResourceType.Gold, 500);
            world.AddResource(0, ResourceType.Metal, 300);
            var system = new ProductionSystem(
                grid,
                unitCatalog,
                unitFactory,
                unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                hangarId,
                0,
                SimTestData.DrillingMachineId));
            Assert.IsFalse(system.TryQueueUnit(
                world,
                hangarId,
                0,
                SimTestData.SteamWalkerId));
        }
        [Test]
        public void RallyPoint_SpawnsAtRallyCell()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.FullCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId hangarId = buildingFactory.CreateBuilding(
                world,
                SimTestData.HangarId,
                0,
                4,
                4);
            world.GetBuildingRef(hangarId).HasRallyPoint = true;
            world.GetBuildingRef(hangarId).RallyCellX = 7;
            world.GetBuildingRef(hangarId).RallyCellY = 2;
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);
            world.InitializeOccupancy(grid);
            world.Occupancy.Rebuild(world, unitCatalog);
            var system = new ProductionSystem(
                grid,
                unitCatalog,
                unitFactory,
                unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                hangarId,
                0,
                SimTestData.DrillingMachineId));

            for (int i = 0; i < 320; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(1, world.CountUnits(0));
            UnitState unit = world.GetUnitAt(0);
            Assert.AreEqual(7, unit.CellX);
            Assert.AreEqual(2, unit.CellY);
        }

        [Test]
        public void OccupiedRallyPoint_SpawnsAtNearestFreeCell()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var unitCatalog = SimTestData.FullCatalog();
            var unitFactory = new UnitFactory(unitCatalog);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId hangarId = buildingFactory.CreateBuilding(
                world,
                SimTestData.HangarId,
                0,
                4,
                4);
            world.GetBuildingRef(hangarId).HasRallyPoint = true;
            world.GetBuildingRef(hangarId).RallyCellX = 7;
            world.GetBuildingRef(hangarId).RallyCellY = 2;
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);

            for (int i = 0; i < 3; i++)
            {
                world.CreateUnit(SimTestData.WorkerState(
                    cellX: 7,
                    cellY: 2));
            }

            world.InitializeOccupancy(grid);
            world.Occupancy.Rebuild(world, unitCatalog);
            var system = new ProductionSystem(
                grid,
                unitCatalog,
                unitFactory,
                unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                hangarId,
                0,
                SimTestData.DrillingMachineId));

            for (int i = 0; i < 320; i++)
            {
                system.Tick(world);
            }

            UnitState produced = default;
            bool found = false;
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitState unit = world.GetUnitAt(i);
                if (unit.Type == UnitType.DrillingMachine)
                {
                    produced = unit;
                    found = true;
                    break;
                }
            }

            Assert.IsTrue(found);
            Assert.IsFalse(produced.CellX == 7 && produced.CellY == 2);
        }
    }
}

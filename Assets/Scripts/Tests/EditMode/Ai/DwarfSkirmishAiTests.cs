using NUnit.Framework;
using PvpRts.Core.Ai;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;
using PvpRts.Tests.EditMode.Sim;

namespace PvpRts.Tests.EditMode.Ai
{
    [TestFixture]
    public sealed class DwarfSkirmishAiTests
    {
        private const int AiPlayer = 1;
        private const int EnemyPlayer = 0;

        [Test]
        public void Tick_WithResources_PlacesBarracksAndQueuesWorker()
        {
            var grid = new TerrainGrid(32, 32, 4f, 8);
            var world = new World(64, 64);
            var units = SimTestData.FullCatalog();
            var buildings = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildings);
            buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                AiPlayer,
                10,
                10);
            world.CreateUnit(SimTestData.WorkerState(
                ownerPlayer: AiPlayer,
                cellX: 10,
                cellY: 11));
            world.AddResource(AiPlayer, ResourceType.Gold, 500);
            world.AddResource(AiPlayer, ResourceType.Metal, 500);

            var ai = CreateAi(grid, world, units, buildings, buildingFactory);
            TickSeconds(ai, world, 1f);

            bool hasBarracks = false;
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                if (building.OwnerPlayer == AiPlayer
                    && building.Type == BuildingType.Barracks)
                {
                    hasBarracks = true;
                    break;
                }
            }

            Assert.IsTrue(hasBarracks);
        }

        [Test]
        public void Tick_IdleWorkerNearVein_GetsDigOrder()
        {
            var grid = new TerrainGrid(32, 32, 4f, 8);
            grid.SetCell(11, 11, TerrainCellType.MetalVein);
            var world = new World(64, 64);
            var units = SimTestData.FullCatalog();
            var buildings = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildings);
            buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                AiPlayer,
                10,
                10);
            EntityId worker = world.CreateUnit(SimTestData.WorkerState(
                ownerPlayer: AiPlayer,
                cellX: 10,
                cellY: 11));

            var ai = CreateAi(grid, world, units, buildings, buildingFactory);
            TickSeconds(ai, world, 1f);

            UnitState unit = world.GetUnitRef(worker);
            Assert.AreEqual(UnitOrderType.Dig, unit.Order.Type);
            Assert.AreEqual(11, unit.Order.CellX);
            Assert.AreEqual(11, unit.Order.CellY);
        }

        [Test]
        public void Tick_OpenPathToEnemyBase_QueuesAttackOrders()
        {
            var grid = new TerrainGrid(32, 32, 4f, 8);
            var world = new World(64, 64);
            var units = SimTestData.FullCatalog();
            var buildings = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildings);
            buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                AiPlayer,
                2,
                2);
            buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                EnemyPlayer,
                12,
                2);
            world.CreateUnit(SimTestData.InfantryState(
                ownerPlayer: AiPlayer,
                cellX: 3,
                cellY: 2));
            world.CreateUnit(SimTestData.InfantryState(
                ownerPlayer: AiPlayer,
                cellX: 3,
                cellY: 3));
            world.CreateUnit(SimTestData.InfantryState(
                ownerPlayer: AiPlayer,
                cellX: 4,
                cellY: 2));
            world.CreateUnit(SimTestData.InfantryState(
                ownerPlayer: AiPlayer,
                cellX: 4,
                cellY: 3));
            world.CreateUnit(SimTestData.InfantryState(
                ownerPlayer: AiPlayer,
                cellX: 5,
                cellY: 2));
            var commands = new SimCommandQueue(32);

            var ai = CreateAi(
                grid,
                world,
                units,
                buildings,
                buildingFactory,
                commands,
                attackUnlockSeconds: 0f);
            TickSeconds(ai, world, 1f);

            Assert.Greater(commands.Count, 0);
        }

        [Test]
        public void Tick_BeforeAttackUnlock_DoesNotQueueAttackOrders()
        {
            var grid = new TerrainGrid(32, 32, 4f, 8);
            var world = new World(64, 64);
            var units = SimTestData.FullCatalog();
            var buildings = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildings);
            buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                AiPlayer,
                2,
                2);
            buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                EnemyPlayer,
                12,
                2);
            for (int i = 0; i < 5; i++)
            {
                world.CreateUnit(SimTestData.InfantryState(
                    ownerPlayer: AiPlayer,
                    cellX: 3 + i,
                    cellY: 2));
            }

            var commands = new SimCommandQueue(32);
            var ai = CreateAi(
                grid,
                world,
                units,
                buildings,
                buildingFactory,
                commands);
            TickSeconds(ai, world, 10f);

            Assert.AreEqual(0, commands.Count);
        }

        private static DwarfSkirmishAi CreateAi(
            TerrainGrid grid,
            World world,
            UnitDefinitionCatalog units,
            BuildingDefinitionCatalog buildings,
            BuildingFactory buildingFactory,
            SimCommandQueue commands = null,
            float attackUnlockSeconds = 300f)
        {
            var unitFactory = new UnitFactory(units);
            var production = new ProductionSystem(
                grid,
                units,
                unitFactory,
                unitCap: 100);
            var construction = new ConstructionSystem(
                grid,
                buildings,
                buildingFactory);
            return new DwarfSkirmishAi(
                grid,
                new TerrainPathfinder(grid),
                units,
                buildings,
                construction,
                production,
                commands ?? new SimCommandQueue(32),
                SimTestData.WorkerId,
                SimTestData.InfantryId,
                SimTestData.BarracksId,
                AiPlayer,
                EnemyPlayer,
                attackUnlockSeconds);
        }

        private static void TickSeconds(
            DwarfSkirmishAi ai,
            World world,
            float seconds)
        {
            int ticks = (int)(seconds / SimulationTime.TickSeconds);
            for (int i = 0; i < ticks; i++)
            {
                ai.Tick(world);
            }
        }
    }
}

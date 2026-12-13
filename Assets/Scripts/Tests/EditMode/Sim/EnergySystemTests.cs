using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class EnergySystemTests
    {
        [Test]
        public void Tick_ComputesProductionAndConsumption()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            EntityId baseId = factory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                0,
                4,
                4);
            EntityId refineryId = factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                5,
                4);
            EntityId barracksId = factory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                0,
                6,
                4);
            var system = new EnergySystem(catalog);

            system.Tick(world);

            Assert.AreEqual(40, system.GetProduction(0));
            Assert.AreEqual(20, system.GetConsumption(0));
            Assert.IsTrue(system.IsPowered(0));
            Assert.IsTrue(world.GetBuildingRef(baseId).IsPowered);
            Assert.IsTrue(world.GetBuildingRef(refineryId).IsPowered);
            Assert.IsTrue(world.GetBuildingRef(barracksId).IsPowered);
        }

        [Test]
        public void Tick_DeficitPowersDownConsumersUntilGeneratorRestoresBalance()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            factory.CreateBuilding(world, SimTestData.MainBaseId, 0, 2, 2);
            for (int i = 0; i < 4; i++)
            {
                factory.CreateBuilding(world, SimTestData.BarracksId, 0, 4 + i, 2);
            }

            var system = new EnergySystem(catalog);
            system.Tick(world);

            Assert.AreEqual(40, system.GetProduction(0));
            Assert.AreEqual(40, system.GetConsumption(0));
            Assert.IsTrue(system.IsPowered(0));

            factory.CreateBuilding(world, SimTestData.RefineryId, 0, 9, 2);
            system.Tick(world);

            Assert.AreEqual(50, system.GetConsumption(0));
            Assert.IsFalse(system.IsPowered(0));
            Assert.IsFalse(world.GetBuildingRef(FindBuilding(world, catalog, SimTestData.RefineryId)).IsPowered);

            factory.CreateBuilding(world, SimTestData.GeneratorId, 0, 10, 2);
            system.Tick(world);

            Assert.IsTrue(system.IsPowered(0));
            Assert.IsTrue(world.GetBuildingRef(FindBuilding(world, catalog, SimTestData.RefineryId)).IsPowered);
        }

        [Test]
        public void Tick_UnpoweredBarracksAndRefineryStopWorking()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var unitCatalog = SimTestData.CombatCatalog();
            var factory = new BuildingFactory(buildingCatalog);
            factory.CreateBuilding(world, SimTestData.MainBaseId, 0, 2, 2);
            for (int i = 0; i < 4; i++)
            {
                factory.CreateBuilding(world, SimTestData.BarracksId, 0, 4 + i, 2);
            }

            EntityId refineryId = factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                9,
                2);
            world.GetBuildingRef(refineryId).BufferGold = 100;
            world.AddResource(0, ResourceType.Gold, 100);
            world.AddResource(0, ResourceType.Metal, 100);
            EntityId producingBarracks = FindBuilding(world, buildingCatalog, SimTestData.BarracksId);
            Assert.IsTrue(new ProductionSystem(
                grid,
                unitCatalog,
                new UnitFactory(unitCatalog),
                unitCap: 10).TryQueueUnit(
                world,
                producingBarracks,
                0,
                SimTestData.InfantryId));

            var energy = new EnergySystem(buildingCatalog);
            var production = new ProductionSystem(
                grid,
                unitCatalog,
                new UnitFactory(unitCatalog),
                unitCap: 10);
            var conversion = new RefineryConversionSystem(buildingCatalog);

            for (int i = 0; i < 200; i++)
            {
                energy.Tick(world);
                production.Tick(world);
                conversion.Tick(world);
            }

            Assert.AreEqual(0, world.CountUnits(0));
            Assert.AreEqual(65, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(100, world.GetBuildingRef(refineryId).BufferGold);

            factory.CreateBuilding(world, SimTestData.GeneratorId, 0, 10, 2);
            for (int i = 0; i < 220; i++)
            {
                energy.Tick(world);
                production.Tick(world);
                conversion.Tick(world);
            }

            Assert.AreEqual(1, world.CountUnits(0));
            Assert.Greater(world.GetResource(0, ResourceType.Gold), 65);
        }

        private static EntityId FindBuilding(
            World world,
            BuildingDefinitionCatalog catalog,
            string definitionId)
        {
            int definitionIndex = catalog.IndexOf(definitionId);
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                if (building.DefinitionIndex == definitionIndex)
                {
                    return building.Id;
                }
            }

            return EntityId.Invalid;
        }
    }
}

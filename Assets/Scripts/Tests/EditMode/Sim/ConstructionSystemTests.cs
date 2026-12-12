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
        public void PlaceBuilding_SpendsResourcesAndBuildsOverTime()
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

            for (int i = 0; i < 320; i++)
            {
                system.Tick(world);
            }

            Assert.IsTrue(world.GetBuildingRef(buildingId).IsConstructed);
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
    }
}

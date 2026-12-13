using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;
using PvpRts.Tests.EditMode.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class PipeNetworkTests
    {
        [Test]
        public void Rebuild_RefineryAdjacentToBase_IsConnected()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(32, 32);
            var factory = new BuildingFactory(SimTestData.BuildingCatalog());
            world.InitializePipes(grid);
            factory.CreateBuilding(world, SimTestData.MainBaseId, 0, 2, 2);
            factory.CreateBuilding(world, SimTestData.RefineryId, 0, 3, 2);

            world.Pipes.Rebuild(world);

            Assert.IsTrue(world.Pipes.IsConnected(0, 3, 2));
        }

        [Test]
        public void Rebuild_RemoteRefineryWithoutPipes_IsDisconnected()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(32, 32);
            var factory = new BuildingFactory(SimTestData.BuildingCatalog());
            world.InitializePipes(grid);
            factory.CreateBuilding(world, SimTestData.MainBaseId, 0, 2, 2);
            factory.CreateBuilding(world, SimTestData.RefineryId, 0, 8, 2);

            world.Pipes.Rebuild(world);

            Assert.IsFalse(world.Pipes.IsConnected(0, 8, 2));
        }

        [Test]
        public void PlacePipeLine_ConnectsRemoteRefinery_AndRemovalDisconnects()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(32, 32);
            var factory = new BuildingFactory(SimTestData.BuildingCatalog());
            world.InitializePipes(grid);
            world.AddResource(0, ResourceType.Gold, 100);
            factory.CreateBuilding(world, SimTestData.MainBaseId, 0, 2, 2);
            factory.CreateBuilding(world, SimTestData.RefineryId, 0, 8, 2);
            world.Pipes.Rebuild(world);

            for (int x = 3; x <= 7; x++)
            {
                Assert.IsTrue(world.Pipes.TryPlacePipe(world, 0, x, 2));
            }

            world.Pipes.Rebuild(world);
            Assert.IsTrue(world.Pipes.IsConnected(0, 8, 2));
            Assert.AreEqual(5, world.Pipes.GetPipeCount(0));

            Assert.IsTrue(world.Pipes.TryRemovePipe(0, 5, 2));
            world.Pipes.Rebuild(world);

            Assert.IsFalse(world.Pipes.IsConnected(0, 8, 2));
            Assert.AreEqual(4, world.Pipes.GetPipeCount(0));
        }

        [Test]
        public void RefineryConversion_RequiresPipeConnection()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(32, 32);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            world.InitializePipes(grid);
            world.AddResource(0, ResourceType.Gold, 100);
            EntityId baseId = factory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                0,
                2,
                2);
            EntityId refineryId = factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                6,
                2);
            world.Pipes.Rebuild(world);
            world.GetBuildingRef(refineryId).BufferGold = 35;
            var conversion = new RefineryConversionSystem(catalog);

            for (int i = 0; i < 20; i++)
            {
                conversion.Tick(world);
            }

            Assert.AreEqual(35, world.GetBuildingRef(refineryId).BufferGold);
            int balanceBefore = world.GetResource(0, ResourceType.Gold);

            for (int x = 3; x <= 5; x++)
            {
                Assert.IsTrue(world.Pipes.TryPlacePipe(world, 0, x, 2));
            }

            world.Pipes.Rebuild(world);
            for (int i = 0; i < 20; i++)
            {
                conversion.Tick(world);
            }

            Assert.AreEqual(25, world.GetBuildingRef(refineryId).BufferGold);
            Assert.Greater(world.GetResource(0, ResourceType.Gold), balanceBefore);
            Assert.IsTrue(world.Pipes.IsConnected(0, 6, 2));
            Assert.IsTrue(world.TryGetBuilding(baseId, out _));
        }

        [Test]
        public void CanPlacePipe_ForeignBase_IsRejected()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(32, 32);
            var factory = new BuildingFactory(SimTestData.BuildingCatalog());
            world.InitializePipes(grid);
            factory.CreateBuilding(world, SimTestData.MainBaseId, 0, 2, 2);

            bool canPlace = world.Pipes.CanPlacePipe(world, 1, 3, 2);

            Assert.IsFalse(canPlace);
        }
    }
}

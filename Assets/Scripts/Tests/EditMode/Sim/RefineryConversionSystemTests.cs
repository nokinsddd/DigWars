using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class RefineryConversionSystemTests
    {
        [Test]
        public void Tick_ConvertsBufferIntoPlayerBalance()
        {
            var world = new World(8, 8);
            var catalog = SimTestData.BuildingCatalog(conversionPerSecond: 20f);
            var factory = new BuildingFactory(catalog);
            EntityId refinery = factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                4,
                2);
            ref BuildingState building = ref world.GetBuildingRef(refinery);
            building.BufferGold = 10;

            var system = new RefineryConversionSystem(catalog);
            system.Tick(world);

            Assert.AreEqual(1, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(9, world.GetBuildingRef(refinery).BufferGold);
        }

        [Test]
        public void Tick_EmptyBuffer_DoesNotChangeBalance()
        {
            var world = new World(8, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            factory.CreateBuilding(world, SimTestData.RefineryId, 0, 4, 2);

            var system = new RefineryConversionSystem(catalog);
            system.Tick(world);

            Assert.AreEqual(0, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(0, world.GetResource(0, ResourceType.Metal));
        }
    }
}

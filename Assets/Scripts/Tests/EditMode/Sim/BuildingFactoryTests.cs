using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class BuildingFactoryTests
    {
        [Test]
        public void CreateBuilding_UsesDefinitionAndPosition()
        {
            var world = new World(8, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);

            EntityId id = factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                1,
                5,
                6);

            Assert.IsTrue(world.IsAlive(id));
            Assert.AreEqual(1, world.BuildingCount);
            Assert.IsTrue(world.TryGetBuilding(id, out BuildingState building));
            Assert.AreEqual(BuildingType.Refinery, building.Type);
            Assert.AreEqual(1, building.OwnerPlayer);
            Assert.AreEqual(5, building.CellX);
            Assert.AreEqual(6, building.CellY);
            Assert.AreEqual(100f, building.MaxHealth);
            Assert.AreEqual(100f, building.Health);
        }

        [Test]
        public void CreateBuilding_UnknownDefinition_Throws()
        {
            var world = new World(8, 8);
            var factory = new BuildingFactory(SimTestData.BuildingCatalog());

            Assert.Throws<System.ArgumentException>(
                () => factory.CreateBuilding(world, "building.missing", 0, 1, 1));
        }

        [Test]
        public void Constructor_NullCatalog_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => new BuildingFactory(null));
        }
    }
}

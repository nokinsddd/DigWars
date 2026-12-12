using System;
using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class UnitFactoryTests
    {
        [Test]
        public void CreateUnit_UsesDefinitionStatsAndPosition()
        {
            var world = new World(4, 8);
            var factory = new UnitFactory(SimTestData.WorkerCatalog());

            EntityId id = factory.CreateUnit(world, SimTestData.WorkerId, 1, 7, 9);

            Assert.IsTrue(world.IsAlive(id));
            Assert.AreEqual(1, world.UnitCount);
            Assert.IsTrue(world.TryGetUnit(id, out UnitState unit));
            Assert.AreEqual(UnitType.Worker, unit.Type);
            Assert.AreEqual(0, unit.DefinitionIndex);
            Assert.AreEqual(1, unit.OwnerPlayer);
            Assert.AreEqual(100f, unit.Health);
            Assert.AreEqual(100f, unit.MaxHealth);
            Assert.AreEqual(7, unit.CellX);
            Assert.AreEqual(9, unit.CellY);
        }

        [Test]
        public void CreateUnit_MultipleUnits_GetDistinctIds()
        {
            var world = new World(4, 8);
            var factory = new UnitFactory(SimTestData.WorkerCatalog());

            EntityId first = factory.CreateUnit(world, SimTestData.WorkerId, 0, 1, 1);
            EntityId second = factory.CreateUnit(world, SimTestData.WorkerId, 0, 2, 2);

            Assert.AreNotEqual(first, second);
            Assert.AreEqual(2, world.UnitCount);
        }

        [Test]
        public void CreateUnit_UnknownDefinition_Throws()
        {
            var world = new World(4, 8);
            var factory = new UnitFactory(SimTestData.WorkerCatalog());

            Assert.Throws<ArgumentException>(
                () => factory.CreateUnit(world, "unit.missing", 0, 1, 1));
        }

        [Test]
        public void Constructor_NullCatalog_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new UnitFactory(null));
        }
    }
}

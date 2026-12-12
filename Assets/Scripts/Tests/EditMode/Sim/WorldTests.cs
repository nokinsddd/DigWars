using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class WorldTests
    {
        [Test]
        public void CreateEntity_ReturnsAliveId()
        {
            var world = new World(2, 4);

            EntityId id = world.CreateEntity();

            Assert.IsTrue(id.IsValid);
            Assert.IsTrue(world.IsAlive(id));
            Assert.AreEqual(1, world.EntityCount);
        }

        [Test]
        public void DestroyEntity_StaleIdBecomesInvalid()
        {
            var world = new World(2, 4);
            EntityId id = world.CreateEntity();

            Assert.IsTrue(world.DestroyEntity(id));
            Assert.IsFalse(world.IsAlive(id));
            Assert.AreEqual(0, world.EntityCount);
        }

        [Test]
        public void DestroyEntity_Twice_SecondReturnsFalse()
        {
            var world = new World(2, 4);
            EntityId id = world.CreateEntity();

            Assert.IsTrue(world.DestroyEntity(id));
            Assert.IsFalse(world.DestroyEntity(id));
        }

        [Test]
        public void CreateEntity_AfterDestroy_ReusesSlotWithNewGeneration()
        {
            var world = new World(2, 4);
            EntityId first = world.CreateEntity();
            world.DestroyEntity(first);

            EntityId second = world.CreateEntity();

            Assert.AreEqual(first.Index, second.Index);
            Assert.AreEqual(first.Generation + 1, second.Generation);
            Assert.IsFalse(world.IsAlive(first));
            Assert.IsTrue(world.IsAlive(second));
        }

        [Test]
        public void CreateEntity_BeyondCapacity_GrowsStorage()
        {
            var world = new World(2, 4);

            EntityId first = world.CreateEntity();
            EntityId second = world.CreateEntity();
            EntityId third = world.CreateEntity();

            Assert.GreaterOrEqual(world.EntityCapacity, 3);
            Assert.AreEqual(3, world.EntityCount);
            Assert.IsTrue(world.IsAlive(first));
            Assert.IsTrue(world.IsAlive(second));
            Assert.IsTrue(world.IsAlive(third));
        }

        [Test]
        public void World_ExposesEventQueue()
        {
            var world = new World(2, 8);

            Assert.IsNotNull(world.Events);
            Assert.AreEqual(8, world.Events.Capacity);
        }

        [Test]
        public void IsAlive_DefaultId_ReturnsFalse()
        {
            var world = new World(2, 4);

            Assert.IsFalse(world.IsAlive(default));
            Assert.IsFalse(world.IsAlive(EntityId.Invalid));
        }
    }
}

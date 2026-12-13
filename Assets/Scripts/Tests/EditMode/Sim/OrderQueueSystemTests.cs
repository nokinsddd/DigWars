using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class OrderQueueSystemTests
    {
        [Test]
        public void Tick_IdleUnitWithQueuedOrder_StartsIt()
        {
            var world = new World(4, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState());
            world.Orders.TryEnqueue(
                id,
                new UnitOrder(UnitOrderType.Move, 4, 5));
            var system = new OrderQueueSystem();

            system.Tick(world);

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(UnitOrderType.Move, unit.Order.Type);
            Assert.AreEqual(4, unit.Order.CellX);
            Assert.AreEqual(5, unit.Order.CellY);
            Assert.AreEqual(UnitActivity.Moving, unit.Activity);
            Assert.AreEqual(0, world.Orders.Count(id));
        }

        [Test]
        public void Tick_UnitWithCurrentOrder_KeepsQueue()
        {
            var world = new World(4, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState());
            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Move, 1, 1);
            world.Orders.TryEnqueue(
                id,
                new UnitOrder(UnitOrderType.Move, 4, 5));
            var system = new OrderQueueSystem();

            system.Tick(world);

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(1, unit.Order.CellX);
            Assert.AreEqual(1, world.Orders.Count(id));
        }
    }
}

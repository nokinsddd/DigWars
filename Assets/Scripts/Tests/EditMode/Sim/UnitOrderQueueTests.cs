using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class UnitOrderQueueTests
    {
        [Test]
        public void Enqueue_IsFifoAndCapsAtEightOrders()
        {
            var world = new World(4, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState());
            var queue = new UnitOrderQueue(4);

            for (int i = 0; i < UnitOrderQueue.MaxOrdersPerUnit; i++)
            {
                Assert.IsTrue(queue.TryEnqueue(
                    id,
                    new UnitOrder(UnitOrderType.Move, i, i)));
            }

            Assert.IsFalse(queue.TryEnqueue(
                id,
                new UnitOrder(UnitOrderType.Move, 99, 99)));
            Assert.AreEqual(UnitOrderQueue.MaxOrdersPerUnit, queue.Count(id));

            for (int i = 0; i < UnitOrderQueue.MaxOrdersPerUnit; i++)
            {
                Assert.IsTrue(queue.TryDequeue(id, out UnitOrder order));
                Assert.AreEqual(i, order.CellX);
                Assert.AreEqual(i, order.CellY);
            }

            Assert.IsFalse(queue.TryDequeue(id, out _));
        }

        [Test]
        public void DestroyedEntity_QueueDoesNotLeakToReusedSlot()
        {
            var world = new World(4, 8);
            EntityId first = world.CreateUnit(SimTestData.WorkerState());
            world.Orders.TryEnqueue(
                first,
                new UnitOrder(UnitOrderType.Move, 5, 5));

            world.DestroyEntity(first);
            Assert.AreEqual(0, world.Orders.Count(first));

            EntityId second = world.CreateUnit(SimTestData.WorkerState());
            Assert.AreEqual(first.Index, second.Index);
            Assert.AreEqual(0, world.Orders.Count(second));
            Assert.IsFalse(world.Orders.TryDequeue(second, out _));
        }

        [Test]
        public void Clear_RemovesAllQueuedOrders()
        {
            var world = new World(4, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState());
            world.Orders.TryEnqueue(
                id,
                new UnitOrder(UnitOrderType.Move, 1, 2));
            world.Orders.TryEnqueue(
                id,
                new UnitOrder(UnitOrderType.Move, 3, 4));

            world.Orders.Clear(id);

            Assert.AreEqual(0, world.Orders.Count(id));
            Assert.IsFalse(world.Orders.TryDequeue(id, out _));
        }
    }
}

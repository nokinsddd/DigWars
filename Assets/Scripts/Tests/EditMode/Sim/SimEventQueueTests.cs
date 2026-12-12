using System;
using NUnit.Framework;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class SimEventQueueTests
    {
        [Test]
        public void Publish_TryDequeue_ReturnsFifo()
        {
            var queue = new SimEventQueue(4);
            var worker = new EntityId(3, 1);
            var first = SimEvent.CellDug(worker, 10, 20, TerrainCellType.Earth);
            var second = SimEvent.CellDug(worker, 11, 21, TerrainCellType.GoldVein);

            queue.Publish(first);
            queue.Publish(second);

            Assert.AreEqual(2, queue.Count);
            Assert.IsTrue(queue.TryDequeue(out SimEvent dequeuedFirst));
            Assert.IsTrue(queue.TryDequeue(out SimEvent dequeuedSecond));
            Assert.AreEqual(first.CellX, dequeuedFirst.CellX);
            Assert.AreEqual(second.CellY, dequeuedSecond.CellY);
            Assert.IsFalse(queue.TryDequeue(out _));
        }

        [Test]
        public void TryDequeue_Empty_ReturnsFalse()
        {
            var queue = new SimEventQueue(2);

            Assert.IsFalse(queue.TryDequeue(out SimEvent simEvent));
            Assert.AreEqual(SimEventType.None, simEvent.Type);
        }

        [Test]
        public void Publish_BeyondCapacity_GrowsAndPreservesOrder()
        {
            var queue = new SimEventQueue(2);

            for (int i = 0; i < 5; i++)
            {
                queue.Publish(new SimEvent(SimEventType.EntitySpawned, new EntityId(i, 1), value: i));
            }

            Assert.GreaterOrEqual(queue.Capacity, 5);
            Assert.AreEqual(5, queue.Count);

            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(queue.TryDequeue(out SimEvent simEvent));
                Assert.AreEqual(i, simEvent.Value);
            }
        }

        [Test]
        public void Dequeue_WrapsAroundRingBuffer()
        {
            var queue = new SimEventQueue(2);
            queue.Publish(new SimEvent(SimEventType.CellDug, EntityId.Invalid, value: 1));
            queue.Publish(new SimEvent(SimEventType.CellDug, EntityId.Invalid, value: 2));
            Assert.IsTrue(queue.TryDequeue(out _));
            queue.Publish(new SimEvent(SimEventType.CellDug, EntityId.Invalid, value: 3));

            Assert.IsTrue(queue.TryDequeue(out SimEvent second));
            Assert.IsTrue(queue.TryDequeue(out SimEvent third));
            Assert.AreEqual(2, second.Value);
            Assert.AreEqual(3, third.Value);
        }

        [Test]
        public void Clear_ResetsCount()
        {
            var queue = new SimEventQueue(2);
            queue.Publish(new SimEvent(SimEventType.EntityDestroyed, EntityId.Invalid));

            queue.Clear();

            Assert.AreEqual(0, queue.Count);
            Assert.IsFalse(queue.TryDequeue(out _));
        }

        [Test]
        public void Publish_ThroughSinkInterface_Works()
        {
            ISimEventSink sink = new SimEventQueue(2);

            sink.Publish(new SimEvent(SimEventType.EntityDestroyed, EntityId.Invalid));

            Assert.IsTrue(((SimEventQueue)sink).TryDequeue(out _));
        }

        [Test]
        public void CellDug_EventCarriesCellAndType()
        {
            var worker = new EntityId(2, 4);

            SimEvent simEvent = SimEvent.CellDug(worker, 8, 9, TerrainCellType.MetalVein);

            Assert.AreEqual(SimEventType.CellDug, simEvent.Type);
            Assert.AreEqual(worker, simEvent.Entity);
            Assert.AreEqual(8, simEvent.CellX);
            Assert.AreEqual(9, simEvent.CellY);
            Assert.AreEqual((int)TerrainCellType.MetalVein, simEvent.Value);
        }

        [Test]
        public void Constructor_InvalidCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimEventQueue(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimEventQueue(-1));
        }
    }
}

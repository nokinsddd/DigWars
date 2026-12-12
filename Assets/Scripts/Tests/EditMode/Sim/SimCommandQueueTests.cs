using System;
using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class SimCommandQueueTests
    {
        [Test]
        public void Enqueue_TryDequeue_ReturnsFifo()
        {
            var queue = new SimCommandQueue(4);
            var unit = new EntityId(2, 1);
            SimCommand first = SimCommand.Move(unit, 0, 3, 4);
            SimCommand second = SimCommand.Dig(unit, 1, 5, 6);

            queue.Enqueue(first);
            queue.Enqueue(second);

            Assert.AreEqual(2, queue.Count);
            Assert.IsTrue(queue.TryDequeue(out SimCommand dequeuedFirst));
            Assert.IsTrue(queue.TryDequeue(out SimCommand dequeuedSecond));
            Assert.AreEqual(SimCommandType.Move, dequeuedFirst.Type);
            Assert.AreEqual(3, dequeuedFirst.CellX);
            Assert.AreEqual(SimCommandType.Dig, dequeuedSecond.Type);
            Assert.AreEqual(5, dequeuedSecond.CellX);
            Assert.AreEqual(1, dequeuedSecond.Player);
            Assert.IsFalse(queue.TryDequeue(out _));
        }

        [Test]
        public void Enqueue_BeyondCapacity_GrowsAndPreservesOrder()
        {
            var queue = new SimCommandQueue(2);

            for (int i = 0; i < 5; i++)
            {
                queue.Enqueue(SimCommand.Move(new EntityId(i, 1), 0, i, i));
            }

            Assert.GreaterOrEqual(queue.Capacity, 5);

            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(queue.TryDequeue(out SimCommand command));
                Assert.AreEqual(i, command.CellX);
            }
        }

        [Test]
        public void Dequeue_WrapsAroundRingBuffer()
        {
            var queue = new SimCommandQueue(2);
            queue.Enqueue(SimCommand.Move(EntityId.Invalid, 0, 1, 1));
            queue.Enqueue(SimCommand.Move(EntityId.Invalid, 0, 2, 2));
            Assert.IsTrue(queue.TryDequeue(out _));
            queue.Enqueue(SimCommand.Move(EntityId.Invalid, 0, 3, 3));

            Assert.IsTrue(queue.TryDequeue(out SimCommand second));
            Assert.IsTrue(queue.TryDequeue(out SimCommand third));
            Assert.AreEqual(2, second.CellX);
            Assert.AreEqual(3, third.CellX);
        }

        [Test]
        public void Clear_ResetsCount()
        {
            var queue = new SimCommandQueue(2);
            queue.Enqueue(SimCommand.Stop(EntityId.Invalid, 0));

            queue.Clear();

            Assert.AreEqual(0, queue.Count);
            Assert.IsFalse(queue.TryDequeue(out _));
        }

        [Test]
        public void StopCommand_HasNoTargetCell()
        {
            SimCommand command = SimCommand.Stop(new EntityId(1, 1), 2);

            Assert.AreEqual(SimCommandType.Stop, command.Type);
            Assert.AreEqual(0, command.CellX);
            Assert.AreEqual(0, command.CellY);
        }

        [Test]
        public void Constructor_InvalidCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimCommandQueue(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimCommandQueue(-1));
        }
    }
}

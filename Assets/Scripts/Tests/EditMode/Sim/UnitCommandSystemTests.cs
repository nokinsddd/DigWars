using System;
using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class UnitCommandSystemTests
    {
        [Test]
        public void Tick_MoveCommand_SetsMoveOrder()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState());
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(unit, 0, 7, 8));
            system.Tick(world);

            UnitOrder order = world.GetUnitRef(unit).Order;
            Assert.AreEqual(UnitOrderType.Move, order.Type);
            Assert.AreEqual(7, order.CellX);
            Assert.AreEqual(8, order.CellY);
            Assert.AreEqual(0, commands.Count);
        }

        [Test]
        public void Tick_DigCommand_SetsDigOrder()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState());
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Dig(unit, 0, 9, 10));
            system.Tick(world);

            UnitOrder order = world.GetUnitRef(unit).Order;
            Assert.AreEqual(UnitOrderType.Dig, order.Type);
            Assert.AreEqual(9, order.CellX);
            Assert.AreEqual(10, order.CellY);
        }

        [Test]
        public void Tick_StopCommand_ClearsOrder()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState());
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(unit, 0, 3, 4));
            system.Tick(world);
            commands.Enqueue(SimCommand.Stop(unit, 0));
            system.Tick(world);

            Assert.IsFalse(world.GetUnitRef(unit).Order.HasOrder);
        }

        [Test]
        public void Tick_WrongOwner_IgnoresCommand()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState(ownerPlayer: 0));
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(unit, 1, 7, 8));
            system.Tick(world);

            Assert.IsFalse(world.GetUnitRef(unit).Order.HasOrder);
            Assert.AreEqual(0, commands.Count);
        }

        [Test]
        public void Tick_DeadUnit_IgnoresCommand()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState(health: 0f));
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(unit, 0, 7, 8));
            system.Tick(world);

            Assert.IsFalse(world.GetUnitRef(unit).Order.HasOrder);
        }

        [Test]
        public void Tick_UnknownUnit_DoesNotThrowAndDrainsQueue()
        {
            var world = new World(4, 8);
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(EntityId.Invalid, 0, 1, 1));
            system.Tick(world);

            Assert.AreEqual(0, commands.Count);
        }

        [Test]
        public void Tick_QueuedMove_AppendsWhileCurrentOrderIsActive()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState());
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(unit, 0, 1, 1));
            commands.Enqueue(SimCommand.Move(unit, 0, 2, 2, queued: true));
            system.Tick(world);

            UnitState state = world.GetUnitRef(unit);
            Assert.AreEqual(1, state.Order.CellX);
            Assert.AreEqual(1, state.Order.CellY);
            Assert.AreEqual(1, world.Orders.Count(unit));
            Assert.IsTrue(world.Orders.TryDequeue(unit, out UnitOrder queued));
            Assert.AreEqual(2, queued.CellX);
            Assert.AreEqual(2, queued.CellY);
        }

        [Test]
        public void Tick_QueuedMoveWhileIdle_StartsImmediately()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState());
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(unit, 0, 2, 2, queued: true));
            system.Tick(world);

            UnitOrder order = world.GetUnitRef(unit).Order;
            Assert.AreEqual(2, order.CellX);
            Assert.AreEqual(2, order.CellY);
            Assert.AreEqual(0, world.Orders.Count(unit));
        }

        [Test]
        public void Tick_NonQueuedMove_ClearsQueuedOrders()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState());
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(unit, 0, 1, 1));
            commands.Enqueue(SimCommand.Move(unit, 0, 2, 2, queued: true));
            commands.Enqueue(SimCommand.Move(unit, 0, 3, 3));
            system.Tick(world);

            UnitOrder order = world.GetUnitRef(unit).Order;
            Assert.AreEqual(3, order.CellX);
            Assert.AreEqual(3, order.CellY);
            Assert.AreEqual(0, world.Orders.Count(unit));
        }

        [Test]
        public void Tick_Stop_ClearsQueuedOrders()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState());
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(unit, 0, 1, 1));
            commands.Enqueue(SimCommand.Move(unit, 0, 2, 2, queued: true));
            commands.Enqueue(SimCommand.Stop(unit, 0));
            system.Tick(world);

            Assert.IsFalse(world.GetUnitRef(unit).Order.HasOrder);
            Assert.AreEqual(0, world.Orders.Count(unit));
        }

        [Test]
        public void Tick_MultipleCommands_LastOneWins()
        {
            var world = new World(4, 8);
            EntityId unit = world.CreateUnit(SimTestData.WorkerState());
            var commands = new SimCommandQueue(4);
            var system = new UnitCommandSystem(commands);

            commands.Enqueue(SimCommand.Move(unit, 0, 1, 1));
            commands.Enqueue(SimCommand.Move(unit, 0, 2, 2));
            system.Tick(world);

            UnitOrder order = world.GetUnitRef(unit).Order;
            Assert.AreEqual(2, order.CellX);
            Assert.AreEqual(2, order.CellY);
        }

        [Test]
        public void Constructor_NullQueue_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new UnitCommandSystem(null));
        }
    }
}

using System;
using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class GameLoopTests
    {
        [Test]
        public void Advance_BelowTick_DoesNotTick()
        {
            var world = new World(4, 4);
            var loop = new GameLoop(new SimulationPipeline(world), 0.05f);

            int ticks = loop.Advance(0.049f);

            Assert.AreEqual(0, ticks);
            Assert.AreEqual(0, world.Tick);
        }

        [Test]
        public void Advance_ExactTick_ProducesOneTick()
        {
            var world = new World(4, 4);
            var loop = new GameLoop(new SimulationPipeline(world), 0.05f);

            int ticks = loop.Advance(0.05f);

            Assert.AreEqual(1, ticks);
            Assert.AreEqual(1, world.Tick);
        }

        [Test]
        public void Advance_AccumulatesPartialTicks()
        {
            var world = new World(4, 4);
            var loop = new GameLoop(new SimulationPipeline(world), 0.05f);

            Assert.AreEqual(0, loop.Advance(0.03f));
            Assert.AreEqual(1, loop.Advance(0.03f));
            Assert.AreEqual(1, world.Tick);
        }

        [Test]
        public void Advance_HugeDelta_ClampsCatchUp()
        {
            var world = new World(4, 4);
            var loop = new GameLoop(new SimulationPipeline(world), 0.05f, 4);

            int ticks = loop.Advance(10f);

            Assert.AreEqual(4, ticks);
            Assert.AreEqual(4, world.Tick);
        }

        [Test]
        public void Advance_NegativeDelta_Throws()
        {
            var loop = new GameLoop(new SimulationPipeline(new World(4, 4)), 0.05f);

            Assert.Throws<ArgumentOutOfRangeException>(() => loop.Advance(-0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => loop.Advance(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => loop.Advance(float.PositiveInfinity));
        }

        [Test]
        public void Constructor_InvalidArguments_Throw()
        {
            var pipeline = new SimulationPipeline(new World(4, 4));

            Assert.Throws<ArgumentNullException>(() => new GameLoop(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameLoop(pipeline, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameLoop(pipeline, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameLoop(pipeline, 0.05f, 0));
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class SimulationPipelineTests
    {
        [Test]
        public void Tick_CallsSystemsInRegistrationOrder()
        {
            var world = new World(4, 4);
            var pipeline = new SimulationPipeline(world);
            var calls = new List<string>();

            pipeline.AddSystem(new RecordingSystem("first", calls));
            pipeline.AddSystem(new RecordingSystem("second", calls));

            pipeline.Tick();

            Assert.AreEqual(2, calls.Count);
            Assert.AreEqual("first:1", calls[0]);
            Assert.AreEqual("second:1", calls[1]);
        }

        [Test]
        public void Tick_IncrementsWorldTickBeforeSystemsRun()
        {
            var world = new World(4, 4);
            var pipeline = new SimulationPipeline(world);
            var calls = new List<string>();

            pipeline.AddSystem(new RecordingSystem("system", calls));

            pipeline.Tick();
            pipeline.Tick();

            Assert.AreEqual(2, world.Tick);
            Assert.AreEqual("system:1", calls[0]);
            Assert.AreEqual("system:2", calls[1]);
        }

        [Test]
        public void Tick_WithoutSystems_StillAdvancesTime()
        {
            var world = new World(4, 4);
            var pipeline = new SimulationPipeline(world);

            pipeline.Tick();

            Assert.AreEqual(1, world.Tick);
        }

        [Test]
        public void AddSystem_AfterFirstTick_Throws()
        {
            var world = new World(4, 4);
            var pipeline = new SimulationPipeline(world);
            pipeline.Tick();

            Assert.Throws<InvalidOperationException>(
                () => pipeline.AddSystem(new RecordingSystem("late", new List<string>())));
        }

        [Test]
        public void AddSystem_Null_Throws()
        {
            var pipeline = new SimulationPipeline(new World(4, 4));

            Assert.Throws<ArgumentNullException>(() => pipeline.AddSystem(null));
        }

        [Test]
        public void Constructor_NullWorld_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new SimulationPipeline(null));
        }

        private sealed class RecordingSystem : ISimSystem
        {
            private readonly string _name;
            private readonly List<string> _calls;

            public RecordingSystem(string name, List<string> calls)
            {
                _name = name;
                _calls = calls;
            }

            public void Tick(World world)
            {
                _calls.Add(_name + ":" + world.Tick);
            }
        }
    }
}

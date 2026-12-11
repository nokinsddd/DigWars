using System;
using NUnit.Framework;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Terrain
{
    [TestFixture]
    public sealed class DeterministicRandomTests
    {
        [Test]
        public void SameSeed_ProducesSameSequence()
        {
            var first = new DeterministicRandom(42);
            var second = new DeterministicRandom(42);

            for (int i = 0; i < 256; i++)
            {
                Assert.AreEqual(first.NextUInt(), second.NextUInt());
            }
        }

        [Test]
        public void DifferentSeed_ProducesDifferentSequence()
        {
            var first = new DeterministicRandom(42);
            var second = new DeterministicRandom(43);
            bool foundDifference = false;

            for (int i = 0; i < 256; i++)
            {
                if (first.NextUInt() != second.NextUInt())
                {
                    foundDifference = true;
                }
            }

            Assert.IsTrue(foundDifference);
        }

        [Test]
        public void NextInt_StaysInRange()
        {
            var random = new DeterministicRandom(7);

            for (int i = 0; i < 1000; i++)
            {
                int value = random.NextInt(-3, 5);
                Assert.GreaterOrEqual(value, -3);
                Assert.Less(value, 5);
            }
        }

        [Test]
        public void NextFloat_StaysInUnitInterval()
        {
            var random = new DeterministicRandom(7);

            for (int i = 0; i < 1000; i++)
            {
                float value = random.NextFloat();
                Assert.GreaterOrEqual(value, 0f);
                Assert.Less(value, 1f);
            }
        }

        [Test]
        public void Constructor_ZeroSeed_StillProducesValues()
        {
            var random = new DeterministicRandom(0);
            Assert.AreNotEqual(0u, random.NextUInt());
        }
    }
}

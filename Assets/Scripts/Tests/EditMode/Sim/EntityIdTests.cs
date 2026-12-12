using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class EntityIdTests
    {
        [Test]
        public void Default_IsInvalid()
        {
            Assert.IsFalse(default(EntityId).IsValid);
        }

        [Test]
        public void Invalid_HasNegativeIndexAndZeroGeneration()
        {
            Assert.AreEqual(-1, EntityId.Invalid.Index);
            Assert.AreEqual(0, EntityId.Invalid.Generation);
            Assert.IsFalse(EntityId.Invalid.IsValid);
        }

        [Test]
        public void Constructor_StoresIndexAndGeneration()
        {
            var id = new EntityId(7, 3);

            Assert.AreEqual(7, id.Index);
            Assert.AreEqual(3, id.Generation);
            Assert.IsTrue(id.IsValid);
        }

        [Test]
        public void Equality_ComparesIndexAndGeneration()
        {
            var first = new EntityId(7, 3);
            var same = new EntityId(7, 3);
            var otherGeneration = new EntityId(7, 4);
            var otherIndex = new EntityId(8, 3);

            Assert.IsTrue(first == same);
            Assert.IsFalse(first != same);
            Assert.IsTrue(first != otherGeneration);
            Assert.IsTrue(first != otherIndex);
            Assert.AreEqual(first.GetHashCode(), same.GetHashCode());
        }

        [Test]
        public void Constructor_NegativeIndexBelowInvalid_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new EntityId(-2, 1));
        }
    }
}

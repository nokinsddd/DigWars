using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Economy
{
    [TestFixture]
    public sealed class ResourceYieldTests
    {
        [Test]
        public void GetResource_MapsVeinTypes()
        {
            var yield = new ResourceYield(10, 20);

            Assert.AreEqual(ResourceType.Gold, yield.GetResource(TerrainCellType.GoldVein));
            Assert.AreEqual(ResourceType.Metal, yield.GetResource(TerrainCellType.MetalVein));
            Assert.AreEqual(ResourceType.None, yield.GetResource(TerrainCellType.Earth));
        }

        [Test]
        public void GetAmount_ReturnsConfiguredValues()
        {
            var yield = new ResourceYield(10, 20);

            Assert.AreEqual(10, yield.GetAmount(ResourceType.Gold));
            Assert.AreEqual(20, yield.GetAmount(ResourceType.Metal));
            Assert.AreEqual(0, yield.GetAmount(ResourceType.None));
        }

        [Test]
        public void Constructor_NegativeValues_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new ResourceYield(-1, 10));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new ResourceYield(10, -1));
        }
    }
}

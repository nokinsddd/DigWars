using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Economy
{
    [TestFixture]
    public sealed class MiningRatesTests
    {
        [Test]
        public void GetResource_MapsVeinTypes()
        {
            var rates = new MiningRates(5f, 10f, 100f);

            Assert.AreEqual(
                ResourceType.Gold,
                rates.GetResource(TerrainCellType.GoldVein));
            Assert.AreEqual(
                ResourceType.Metal,
                rates.GetResource(TerrainCellType.MetalVein));
            Assert.AreEqual(
                ResourceType.None,
                rates.GetResource(TerrainCellType.Earth));
        }

        [Test]
        public void GetResourcePerSecond_ReturnsConfiguredRates()
        {
            var rates = new MiningRates(5f, 10f, 100f);

            Assert.AreEqual(5f, rates.GetResourcePerSecond(ResourceType.Gold));
            Assert.AreEqual(10f, rates.GetResourcePerSecond(ResourceType.Metal));
            Assert.AreEqual(0f, rates.GetResourcePerSecond(ResourceType.None));
        }

        [Test]
        public void GetCellDamagePerSecond_UsesVeinAndEarthRates()
        {
            var rates = new MiningRates(5f, 10f, 100f);

            Assert.AreEqual(5f, rates.GetCellDamagePerSecond(TerrainCellType.GoldVein));
            Assert.AreEqual(10f, rates.GetCellDamagePerSecond(TerrainCellType.MetalVein));
            Assert.AreEqual(100f, rates.GetCellDamagePerSecond(TerrainCellType.Earth));
            Assert.AreEqual(0f, rates.GetCellDamagePerSecond(TerrainCellType.Empty));
        }

        [Test]
        public void Constructor_NegativeOrNonFinite_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new MiningRates(-1f, 10f, 100f));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new MiningRates(5f, -1f, 100f));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new MiningRates(5f, 10f, -1f));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new MiningRates(float.NaN, 10f, 100f));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => new MiningRates(5f, float.PositiveInfinity, 100f));
        }
    }
}

using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Tech;
using PvpRts.Tests.EditMode.Sim;

namespace PvpRts.Tests.EditMode.Tech
{
    [TestFixture]
    public sealed class ResearchSystemTests
    {
        [Test]
        public void TryStartResearch_WithoutScienceCenter_ReturnsFalse()
        {
            var world = new World(16, 8);
            var system = CreateSystem();
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);

            Assert.IsFalse(system.TryStartResearch(world, 0, 0));
        }

        [Test]
        public void TryStartResearch_SpendsResourcesAndCompletes()
        {
            var world = new World(16, 8);
            var buildings = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildings);
            factory.CreateBuilding(
                world,
                SimTestData.ScienceCenterId,
                0,
                4,
                4,
                isConstructed: true);
            world.AddResource(0, ResourceType.Gold, 200);
            world.AddResource(0, ResourceType.Metal, 100);
            var system = CreateSystem();

            Assert.IsTrue(system.TryStartResearch(world, 0, 0));
            Assert.AreEqual(100, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(50, world.GetResource(0, ResourceType.Metal));
            Assert.AreEqual(0, system.GetCurrentTechIndex(0));

            for (int i = 0; i < 20; i++)
            {
                system.Tick(world);
            }

            Assert.IsTrue(system.IsResearched(0, 0));
            Assert.AreEqual(-1, system.GetCurrentTechIndex(0));
            Assert.AreEqual(1.5f, world.Modifiers.GetMiningSpeedMultiplier(0));
        }

        [Test]
        public void TryStartResearch_MissingPrerequisite_ReturnsFalse()
        {
            var world = new World(16, 8);
            var buildings = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildings);
            factory.CreateBuilding(
                world,
                SimTestData.ScienceCenterId,
                0,
                4,
                4,
                isConstructed: true);
            world.AddResource(0, ResourceType.Gold, 200);
            var system = CreateSystem();

            Assert.IsFalse(system.TryStartResearch(world, 0, 1));
        }

        [Test]
        public void TryStartResearch_InsufficientResources_ReturnsFalse()
        {
            var world = new World(16, 8);
            var buildings = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildings);
            factory.CreateBuilding(
                world,
                SimTestData.ScienceCenterId,
                0,
                4,
                4,
                isConstructed: true);
            var system = CreateSystem();

            Assert.IsFalse(system.TryStartResearch(world, 0, 0));
            Assert.AreEqual(-1, system.GetCurrentTechIndex(0));
        }

        [Test]
        public void UnlockInstantly_UnlocksWithoutCenterOrPrerequisites_AppliesEffects()
        {
            var world = new World(16, 8);
            var system = CreateSystem();

            Assert.IsTrue(system.UnlockInstantly(world, 0, 1));

            Assert.IsTrue(system.IsResearched(0, 1));
            Assert.IsFalse(system.IsResearched(0, 0));
            Assert.AreEqual(20, world.Modifiers.GetCargoCapacity(0, 10));
            Assert.IsFalse(system.UnlockInstantly(world, 0, 1));
            Assert.AreEqual(-1, system.GetCurrentTechIndex(0));
        }

        [Test]
        public void UnlockInstantly_InvalidPlayerOrIndex_IsRejected()
        {
            var world = new World(16, 8);
            var system = CreateSystem();

            Assert.IsFalse(system.UnlockInstantly(world, 0, -1));
            Assert.IsFalse(system.UnlockInstantly(world, 0, 99));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => system.UnlockInstantly(world, 99, 0));
        }

        private static ResearchSystem CreateSystem()
        {
            var techs = new TechCatalog(new[]
            {
                new TechDefinition(
                    "tech.first",
                    "First",
                    "",
                    TechBranch.Drilling,
                    100,
                    50,
                    1f,
                    new int[0],
                    new[] { new TechEffect(TechEffectType.MiningSpeedMultiplier, 0.5f) }),
                new TechDefinition(
                    "tech.second",
                    "Second",
                    "",
                    TechBranch.Drilling,
                    50,
                    0,
                    1f,
                    new[] { 0 },
                    new[] { new TechEffect(TechEffectType.CargoCapacityBonus, 10f) })
            });
            return new ResearchSystem(techs, SimTestData.BuildingCatalog());
        }
    }
}

using System;
using NUnit.Framework;
using PvpRts.Core.Tech;

namespace PvpRts.Tests.EditMode.Tech
{
    [TestFixture]
    public sealed class TechCatalogTests
    {
        [Test]
        public void Catalog_StoresDefinitionsAndResolvesIds()
        {
            TechDefinition first = CreateTech("tech.first", new int[0]);
            TechDefinition second = CreateTech("tech.second", new[] { 0 });
            var catalog = new TechCatalog(new[] { first, second });

            Assert.AreEqual(2, catalog.Count);
            Assert.AreEqual(0, catalog.IndexOf("tech.first"));
            Assert.AreEqual(1, catalog.IndexOf("tech.second"));
            Assert.AreSame(first, catalog.Get(0));
            Assert.IsTrue(catalog.TryGet("tech.second", out TechDefinition found));
            Assert.AreSame(second, found);
            Assert.AreEqual(0, second.Prerequisites[0]);
        }

        [Test]
        public void Catalog_DuplicateId_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TechCatalog(new[]
            {
                CreateTech("tech.same", new int[0]),
                CreateTech("tech.same", new int[0])
            }));
        }

        [Test]
        public void Catalog_UnknownPrerequisite_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TechCatalog(new[]
            {
                CreateTech("tech.first", new[] { 99 })
            }));
        }

        [Test]
        public void Catalog_PrerequisiteCycle_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TechCatalog(new[]
            {
                CreateTech("tech.a", new[] { 1 }),
                CreateTech("tech.b", new[] { 0 })
            }));
        }

        [Test]
        public void Definition_NegativeCost_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TechDefinition(
                "tech.bad",
                "Bad",
                "",
                TechBranch.Drilling,
                -1,
                0,
                1f,
                new int[0],
                new TechEffect[0]));
        }

        private static TechDefinition CreateTech(string id, int[] prerequisites)
        {
            return new TechDefinition(
                id,
                id,
                "",
                TechBranch.Drilling,
                10,
                5,
                1f,
                prerequisites,
                new[] { new TechEffect(TechEffectType.MiningSpeedMultiplier, 0.5f) });
        }
    }
}

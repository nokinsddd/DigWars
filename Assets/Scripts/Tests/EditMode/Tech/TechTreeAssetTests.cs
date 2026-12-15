using System;
using NUnit.Framework;
using PvpRts.Core.Tech;
using PvpRts.Game.Data;
using UnityEditor;

namespace PvpRts.Tests.EditMode.Tech
{
    [TestFixture]
    public sealed class TechTreeAssetTests
    {
        private const string TechTreePath =
            "Assets/Data/Factions/Dwarves/Tech/SO_TechTree.asset";
        private const string EconomyPath =
            "Assets/Data/Economy/SO_Economy.asset";
        private const string GuildCharterId = "tech.dwarf_guild_charter";

        [Test]
        public void Catalog_IsSingleRootedAndFullyConnected()
        {
            TechCatalog catalog = LoadCatalog();

            Assert.GreaterOrEqual(catalog.Count, 50);
            int root = catalog.IndexOf(GuildCharterId);
            Assert.GreaterOrEqual(root, 0, "Guild Charter root is missing.");

            int roots = 0;
            int multiPrerequisite = 0;
            for (int i = 0; i < catalog.Count; i++)
            {
                TechDefinition definition = catalog.Get(i);
                if (definition.Prerequisites.Length == 0)
                {
                    roots++;
                }
                else
                {
                    Assert.Greater(
                        definition.Prerequisites.Length,
                        0,
                        $"Tech '{definition.Id}' has no prerequisite.");
                }

                if (definition.Prerequisites.Length >= 2)
                {
                    multiPrerequisite++;
                }
            }

            Assert.AreEqual(1, roots, "The tech tree must have exactly one root.");
            Assert.GreaterOrEqual(
                multiPrerequisite,
                10,
                "The tree needs more cross-branch convergence points.");
        }

        [Test]
        public void FinalUnits_RequireDeepResearchPaths()
        {
            TechCatalog catalog = LoadCatalog();
            var memo = new float[catalog.Count];
            for (int i = 0; i < memo.Length; i++)
            {
                memo[i] = -1f;
            }

            Assert.Greater(
                LongestResearchPath(catalog, catalog.IndexOf("tech.dwarf_steam_walker"), memo),
                300f,
                "Steam Walker must not be reachable in five minutes.");
            Assert.Greater(
                LongestResearchPath(catalog, catalog.IndexOf("tech.dwarf_armored_doctrine"), memo),
                400f,
                "Steam Ironclad must be a late-game unit.");
            Assert.Greater(
                LongestResearchPath(catalog, catalog.IndexOf("tech.dwarf_rivet_cannon"), memo),
                400f,
                "Rivet Cannon must be a late-game unit.");
            Assert.Greater(
                LongestResearchPath(catalog, catalog.IndexOf("tech.dwarf_deep_core_mining"), memo),
                300f,
                "Deep Core Mining must require a long economic investment.");
        }

        [Test]
        public void Branches_HaveDistinctProgression()
        {
            TechCatalog catalog = LoadCatalog();
            var counts = new int[6];
            for (int i = 0; i < catalog.Count; i++)
            {
                counts[(int)catalog.Get(i).Branch]++;
            }

            Assert.GreaterOrEqual(counts[(int)TechBranch.Drilling], 8);
            Assert.GreaterOrEqual(counts[(int)TechBranch.Siege], 12);
            Assert.GreaterOrEqual(counts[(int)TechBranch.Industry], 10);
            Assert.GreaterOrEqual(counts[(int)TechBranch.Tunneling], 8);
            Assert.GreaterOrEqual(counts[(int)TechBranch.Command], 5);
        }

        [Test]
        public void Economy_IsSlowerThanPreviousBaseline()
        {
            EconomySettingsAsset economy =
                AssetDatabase.LoadAssetAtPath<EconomySettingsAsset>(EconomyPath);
            Assert.IsNotNull(economy);
            Assert.Less(economy.ToMiningRates().GoldPerSecond, 5f);
            Assert.Less(economy.ToMiningRates().MetalPerSecond, 10f);
            Assert.Less(economy.StartingMetal, 250);
        }

        private static TechCatalog LoadCatalog()
        {
            TechTreeAsset asset =
                AssetDatabase.LoadAssetAtPath<TechTreeAsset>(TechTreePath);
            Assert.IsNotNull(asset, "Tech tree asset is missing.");
            return asset.ToCatalog();
        }

        private static float LongestResearchPath(
            TechCatalog catalog,
            int index,
            float[] memo)
        {
            Assert.GreaterOrEqual(index, 0, "Required technology is missing.");
            if (memo[index] >= 0f)
            {
                return memo[index];
            }

            TechDefinition definition = catalog.Get(index);
            float longestPrerequisite = 0f;
            for (int i = 0; i < definition.Prerequisites.Length; i++)
            {
                longestPrerequisite = Math.Max(
                    longestPrerequisite,
                    LongestResearchPath(
                        catalog,
                        definition.Prerequisites[i],
                        memo));
            }

            memo[index] = longestPrerequisite + definition.ResearchSeconds;
            return memo[index];
        }
    }
}

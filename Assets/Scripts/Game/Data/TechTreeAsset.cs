using System;
using System.Collections.Generic;
using PvpRts.Core.Tech;
using UnityEngine;

namespace PvpRts.Game.Data
{
    /// <summary>
    /// ScriptableObject-дерево технологий. Prerequisites задаются стабильными id,
    /// Core получает каталог с индексами.
    /// </summary>
    [CreateAssetMenu(menuName = "PvpRts/Tech Tree", fileName = "SO_TechTree")]
    public sealed class TechTreeAsset : ScriptableObject
    {
        [Serializable]
        public sealed class EffectData
        {
            public TechEffectType Type;
            public float Value = 1f;
        }

        [Serializable]
        public sealed class TechData
        {
            public string Id = "tech.dwarf_example";
            public string DisplayName = "Example";
            [TextArea] public string Description = "";
            public TechBranch Branch = TechBranch.Drilling;
            public int GoldCost;
            public int MetalCost;
            public float ResearchSeconds = 10f;
            public string[] Prerequisites = Array.Empty<string>();
            public EffectData[] Effects = Array.Empty<EffectData>();
        }

        [SerializeField] private TechData[] _techs = Array.Empty<TechData>();

        public TechCatalog ToCatalog()
        {
            TechData[] techs = _techs ?? Array.Empty<TechData>();
            var indexById = new Dictionary<string, int>(
                techs.Length,
                StringComparer.Ordinal);

            for (int i = 0; i < techs.Length; i++)
            {
                TechData data = techs[i];
                if (data == null || string.IsNullOrWhiteSpace(data.Id))
                {
                    throw new InvalidOperationException(
                        $"Tech at index {i} has no id.");
                }

                if (indexById.ContainsKey(data.Id))
                {
                    throw new InvalidOperationException(
                        $"Duplicate tech id '{data.Id}'.");
                }

                indexById.Add(data.Id, i);
            }

            var definitions = new TechDefinition[techs.Length];
            for (int i = 0; i < techs.Length; i++)
            {
                TechData data = techs[i];
                string[] prerequisiteIds =
                    data.Prerequisites ?? Array.Empty<string>();
                var prerequisites = new int[prerequisiteIds.Length];
                for (int j = 0; j < prerequisiteIds.Length; j++)
                {
                    if (!indexById.TryGetValue(
                            prerequisiteIds[j],
                            out int prerequisiteIndex))
                    {
                        throw new InvalidOperationException(
                            $"Tech '{data.Id}' has unknown prerequisite "
                            + $"'{prerequisiteIds[j]}'.");
                    }

                    prerequisites[j] = prerequisiteIndex;
                }

                EffectData[] effectData = data.Effects ?? Array.Empty<EffectData>();
                var effects = new TechEffect[effectData.Length];
                for (int j = 0; j < effectData.Length; j++)
                {
                    effects[j] = new TechEffect(
                        effectData[j].Type,
                        effectData[j].Value);
                }

                definitions[i] = new TechDefinition(
                    data.Id,
                    data.DisplayName,
                    data.Description,
                    data.Branch,
                    data.GoldCost,
                    data.MetalCost,
                    data.ResearchSeconds,
                    prerequisites,
                    effects);
            }

            return new TechCatalog(definitions);
        }
    }
}

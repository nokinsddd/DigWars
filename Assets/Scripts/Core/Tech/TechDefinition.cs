using System;
using System.Collections.Generic;

namespace PvpRts.Core.Tech
{
    /// <summary>
    /// Неизменяемое определение технологии. Стоимость и время приходят из SO-ассета.
    /// </summary>
    public sealed class TechDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public TechBranch Branch { get; }
        public int GoldCost { get; }
        public int MetalCost { get; }
        public float ResearchSeconds { get; }
        public int[] Prerequisites { get; }
        public TechEffect[] Effects { get; }

        public TechDefinition(
            string id,
            string displayName,
            string description,
            TechBranch branch,
            int goldCost,
            int metalCost,
            float researchSeconds,
            int[] prerequisites,
            TechEffect[] effects)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Tech id must not be empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException(
                    "Tech display name must not be empty.",
                    nameof(displayName));
            }

            if (branch == TechBranch.None)
            {
                throw new ArgumentException("Tech branch must not be None.", nameof(branch));
            }

            if (goldCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(goldCost));
            }

            if (metalCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(metalCost));
            }

            if (researchSeconds <= 0f
                || float.IsNaN(researchSeconds)
                || float.IsInfinity(researchSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(researchSeconds));
            }

            if (prerequisites == null)
            {
                throw new ArgumentNullException(nameof(prerequisites));
            }

            if (effects == null)
            {
                throw new ArgumentNullException(nameof(effects));
            }

            for (int i = 0; i < prerequisites.Length; i++)
            {
                if (prerequisites[i] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(prerequisites));
                }

                for (int j = i + 1; j < prerequisites.Length; j++)
                {
                    if (prerequisites[i] == prerequisites[j])
                    {
                        throw new ArgumentException(
                            "Tech prerequisites must be unique.",
                            nameof(prerequisites));
                    }
                }
            }

            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i].Type == TechEffectType.None
                    || effects[i].Value <= 0f
                    || float.IsNaN(effects[i].Value)
                    || float.IsInfinity(effects[i].Value))
                {
                    throw new ArgumentException(
                        "Tech effects need a type and a positive finite value.",
                        nameof(effects));
                }
            }

            Id = id;
            DisplayName = displayName;
            Description = description ?? string.Empty;
            Branch = branch;
            GoldCost = goldCost;
            MetalCost = metalCost;
            ResearchSeconds = researchSeconds;
            Prerequisites = Copy(prerequisites);
            Effects = Copy(effects);
        }

        private static int[] Copy(int[] source)
        {
            var copy = new int[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        private static TechEffect[] Copy(TechEffect[] source)
        {
            var copy = new TechEffect[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }
    }
}

using System;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Economy
{
    /// <summary>
    /// Скорости добычи: сколько ресурса рабочий вынимает из жилы за секунду
    /// и какой урон в секунду наносит грунту. Прочность жилы равна запасу ресурса,
    /// поэтому скорость добычи одновременно уменьшает HP клетки.
    /// </summary>
    public sealed class MiningRates
    {
        public float GoldPerSecond { get; }
        public float MetalPerSecond { get; }
        public float EarthDamagePerSecond { get; }

        public MiningRates(
            float goldPerSecond,
            float metalPerSecond,
            float earthDamagePerSecond)
        {
            if (!IsNonNegativeFinite(goldPerSecond))
            {
                throw new ArgumentOutOfRangeException(nameof(goldPerSecond));
            }

            if (!IsNonNegativeFinite(metalPerSecond))
            {
                throw new ArgumentOutOfRangeException(nameof(metalPerSecond));
            }

            if (!IsNonNegativeFinite(earthDamagePerSecond))
            {
                throw new ArgumentOutOfRangeException(nameof(earthDamagePerSecond));
            }

            GoldPerSecond = goldPerSecond;
            MetalPerSecond = metalPerSecond;
            EarthDamagePerSecond = earthDamagePerSecond;
        }

        public ResourceType GetResource(TerrainCellType cellType)
        {
            switch (cellType)
            {
                case TerrainCellType.GoldVein:
                    return ResourceType.Gold;
                case TerrainCellType.MetalVein:
                    return ResourceType.Metal;
                default:
                    return ResourceType.None;
            }
        }

        public float GetResourcePerSecond(ResourceType resourceType)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    return GoldPerSecond;
                case ResourceType.Metal:
                    return MetalPerSecond;
                default:
                    return 0f;
            }
        }

        public float GetCellDamagePerSecond(TerrainCellType cellType)
        {
            switch (cellType)
            {
                case TerrainCellType.GoldVein:
                    return GoldPerSecond;
                case TerrainCellType.MetalVein:
                    return MetalPerSecond;
                case TerrainCellType.Earth:
                    return EarthDamagePerSecond;
                default:
                    return 0f;
            }
        }

        private static bool IsNonNegativeFinite(float value)
        {
            return value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}

using System;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Economy
{
    /// <summary>
    /// Сколько ресурса даёт одна выкопанная клетка жилы.
    /// </summary>
    public sealed class ResourceYield
    {
        public int GoldPerCell { get; }
        public int MetalPerCell { get; }

        public ResourceYield(int goldPerCell, int metalPerCell)
        {
            if (goldPerCell < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(goldPerCell));
            }

            if (metalPerCell < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(metalPerCell));
            }

            GoldPerCell = goldPerCell;
            MetalPerCell = metalPerCell;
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

        public int GetAmount(ResourceType resourceType)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    return GoldPerCell;
                case ResourceType.Metal:
                    return MetalPerCell;
                default:
                    return 0;
            }
        }
    }
}

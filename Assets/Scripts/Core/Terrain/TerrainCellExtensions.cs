namespace PvpRts.Core.Terrain
{
    public static class TerrainCellExtensions
    {
        public static bool IsDiggable(this TerrainCellType type)
        {
            return type == TerrainCellType.Earth
                || type == TerrainCellType.GoldVein
                || type == TerrainCellType.MetalVein;
        }

        public static TerrainResourceType ToResourceType(this TerrainCellType type)
        {
            switch (type)
            {
                case TerrainCellType.GoldVein:
                    return TerrainResourceType.Gold;
                case TerrainCellType.MetalVein:
                    return TerrainResourceType.Metal;
                default:
                    return TerrainResourceType.None;
            }
        }
    }
}

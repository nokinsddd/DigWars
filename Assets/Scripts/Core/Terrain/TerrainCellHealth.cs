namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Прочность породы. У жилы HP — это запас ресурса: у золота 750 HP = 750 золота,
    /// у металла 1500 HP = 1500 металла. Bedrock не копается.
    /// </summary>
    public static class TerrainCellHealth
    {
        public const int Earth = 300;
        public const int GoldVein = 750;
        public const int MetalVein = 1500;

        public static int GetMaxHealth(TerrainCellType type)
        {
            switch (type)
            {
                case TerrainCellType.Earth:
                    return Earth;
                case TerrainCellType.GoldVein:
                    return GoldVein;
                case TerrainCellType.MetalVein:
                    return MetalVein;
                case TerrainCellType.Bedrock:
                    return 0;
                default:
                    return 0;
            }
        }

        public static bool IsIndestructible(TerrainCellType type)
        {
            return type == TerrainCellType.Bedrock;
        }
    }
}

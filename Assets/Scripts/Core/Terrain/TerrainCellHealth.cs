namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Прочность породы. У жилы HP — это запас ресурса: 1500 HP = 1500 руды.
    /// Bedrock не копается.
    /// </summary>
    public static class TerrainCellHealth
    {
        public const int Earth = 300;
        public const int Vein = 1500;

        public static int GetMaxHealth(TerrainCellType type)
        {
            switch (type)
            {
                case TerrainCellType.Earth:
                    return Earth;
                case TerrainCellType.GoldVein:
                case TerrainCellType.MetalVein:
                    return Vein;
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

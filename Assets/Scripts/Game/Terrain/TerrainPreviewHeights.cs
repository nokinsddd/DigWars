using PvpRts.Core.Terrain;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Высоты верхних граней террейна — общие для мешей и оверлеев.
    /// </summary>
    public static class TerrainPreviewHeights
    {
        public const float Earth = 6f;
        public const float Vein = 6.6f;
        public const float Bedrock = 7.6f;

        /// <summary>
        /// Неисследованные клетки рисуются плоским полотном на этой высоте:
        /// рельеф не читается, но по нему можно кликать и размечать раскопки.
        /// </summary>
        public const float FogFloor = 0.02f;

        public static float GetTopHeight(TerrainCellType type)
        {
            switch (type)
            {
                case TerrainCellType.Bedrock:
                    return Bedrock;
                case TerrainCellType.GoldVein:
                case TerrainCellType.MetalVein:
                    return Vein;
                case TerrainCellType.Earth:
                    return Earth;
                default:
                    return 0f;
            }
        }
    }
}

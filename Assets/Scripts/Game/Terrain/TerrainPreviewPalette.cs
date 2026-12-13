using PvpRts.Core.Terrain;
using UnityEngine;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Единая палитра для сцены и EditorWindow: цвета не должны расходиться.
    /// </summary>
    public static class TerrainPreviewPalette
    {
        public static readonly Color32 Empty = new Color32(38, 35, 31, 255);
        public static readonly Color32 EarthTop = new Color32(91, 70, 54, 255);
        public static readonly Color32 EarthSide = new Color32(62, 47, 37, 255);
        public static readonly Color32 GoldTop = new Color32(201, 162, 39, 255);
        public static readonly Color32 GoldSide = new Color32(138, 111, 26, 255);
        public static readonly Color32 MetalTop = new Color32(126, 140, 153, 255);
        public static readonly Color32 MetalSide = new Color32(85, 97, 107, 255);
        public static readonly Color32 BedrockTop = new Color32(26, 25, 24, 255);
        public static readonly Color32 BedrockSide = new Color32(12, 11, 10, 255);

        /// <summary>
        /// Сплошное полотно неисследованной земли: без шахматки и рельефа.
        /// </summary>
        public static readonly Color32 FogCloth = new Color32(20, 17, 14, 255);

        private static readonly Color32[] SpawnColors =
        {
            new Color32(180, 68, 42, 255),
            new Color32(46, 110, 142, 255),
            new Color32(201, 162, 39, 255),
            new Color32(79, 122, 74, 255)
        };

        public static Color32 GetTopColor(TerrainCellType type)
        {
            switch (type)
            {
                case TerrainCellType.Earth:
                    return EarthTop;
                case TerrainCellType.GoldVein:
                    return GoldTop;
                case TerrainCellType.MetalVein:
                    return MetalTop;
                case TerrainCellType.Bedrock:
                    return BedrockTop;
                default:
                    return Empty;
            }
        }

        public static Color32 GetSideColor(TerrainCellType type)
        {
            switch (type)
            {
                case TerrainCellType.Earth:
                    return EarthSide;
                case TerrainCellType.GoldVein:
                    return GoldSide;
                case TerrainCellType.MetalVein:
                    return MetalSide;
                case TerrainCellType.Bedrock:
                    return BedrockSide;
                default:
                    return Empty;
            }
        }

        public static Color32 GetPreviewColor(TerrainCellType type)
        {
            return type == TerrainCellType.Empty ? Empty : GetTopColor(type);
        }

        public static Color32 GetSpawnColor(int playerIndex)
        {
            int index = playerIndex % SpawnColors.Length;
            if (index < 0)
            {
                index += SpawnColors.Length;
            }

            return SpawnColors[index];
        }
    }
}

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Тип ячейки плоской сетки террейна.
    /// </summary>
    public enum TerrainCellType : byte
    {
        Empty = 0,
        Earth = 1,
        GoldVein = 2,
        MetalVein = 3,
        Bedrock = 4
    }
}

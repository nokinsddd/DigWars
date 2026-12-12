namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Стартовая точка игрока: центр его полости.
    /// </summary>
    public readonly struct TerrainSpawn
    {
        public int PlayerIndex { get; }
        public int CellX { get; }
        public int CellY { get; }
        public float WorldX { get; }
        public float WorldY { get; }

        public TerrainSpawn(int playerIndex, int cellX, int cellY, float worldX, float worldY)
        {
            PlayerIndex = playerIndex;
            CellX = cellX;
            CellY = cellY;
            WorldX = worldX;
            WorldY = worldY;
        }

        public static TerrainSpawn FromCell(TerrainGrid grid, int playerIndex, int cellX, int cellY)
        {
            return new TerrainSpawn(
                playerIndex,
                cellX,
                cellY,
                grid.CellToWorldX(cellX, cellY),
                grid.CellToWorldZ(cellX, cellY));
        }
    }
}

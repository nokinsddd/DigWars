namespace PvpRts.Core.Terrain
{
    /// Одна клетка пути. X/Y — координаты в TerrainGrid.
    public readonly struct TerrainPathStep
    {
        public int X { get; }
        public int Y { get; }

        public TerrainPathStep(int x, int y)
        {
            X = x;
            Y = y;
        }
    }
}

using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Гексагональные области на offset-сетке.
    /// </summary>
    public static class TerrainHexArea
    {
        /// <summary>
        /// Собирает все клетки в радиусе hex-distance от центра.
        /// </summary>
        public static void GetDisk(
            TerrainGrid grid,
            int centerX,
            int centerY,
            int radius,
            List<int> cells)
        {
            if (cells == null)
            {
                throw new System.ArgumentNullException(nameof(cells));
            }

            cells.Clear();
            if (grid == null || radius < 0)
            {
                return;
            }

            int margin = radius * 2 + 1;
            int minX = System.Math.Max(0, centerX - margin);
            int maxX = System.Math.Min(grid.Width - 1, centerX + margin);
            int minY = System.Math.Max(0, centerY - margin);
            int maxY = System.Math.Min(grid.Height - 1, centerY + margin);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (TerrainHex.Distance(centerX, centerY, x, y) <= radius)
                    {
                        cells.Add(grid.IndexOf(x, y));
                    }
                }
            }
        }
    }
}

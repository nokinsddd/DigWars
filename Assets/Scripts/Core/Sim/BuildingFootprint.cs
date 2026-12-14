using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Геометрия многоячеечного здания: якорная клетка и соседние клетки,
    /// заданные направлениями от якоря.
    public static class BuildingFootprint
    {
        public static int GetCellCount(BuildingDefinition definition)
        {
            return 1 + definition.FootprintDirections.Length;
        }

        public static void GetCell(
            BuildingDefinition definition,
            int originX,
            int originY,
            int index,
            out int cellX,
            out int cellY)
        {
            if (index == 0)
            {
                cellX = originX;
                cellY = originY;
                return;
            }

            TerrainHex.GetNeighbor(
                originX,
                originY,
                definition.FootprintDirections[index - 1],
                out cellX,
                out cellY);
        }

        public static bool ContainsCell(
            BuildingDefinition definition,
            int originX,
            int originY,
            int cellX,
            int cellY)
        {
            int count = GetCellCount(definition);
            for (int i = 0; i < count; i++)
            {
                GetCell(definition, originX, originY, i, out int x, out int y);
                if (x == cellX && y == cellY)
                {
                    return true;
                }
            }

            return false;
        }

        public static int GetDistance(
            BuildingDefinition definition,
            int originX,
            int originY,
            int cellX,
            int cellY)
        {
            int count = GetCellCount(definition);
            int best = int.MaxValue;
            for (int i = 0; i < count; i++)
            {
                GetCell(definition, originX, originY, i, out int x, out int y);
                int distance = TerrainHex.Distance(x, y, cellX, cellY);
                if (distance < best)
                {
                    best = distance;
                }
            }

            return best;
        }

        public static void GetNearestCell(
            BuildingDefinition definition,
            int originX,
            int originY,
            int cellX,
            int cellY,
            out int nearestX,
            out int nearestY)
        {
            int count = GetCellCount(definition);
            int best = int.MaxValue;
            nearestX = originX;
            nearestY = originY;
            for (int i = 0; i < count; i++)
            {
                GetCell(definition, originX, originY, i, out int x, out int y);
                int distance = TerrainHex.Distance(x, y, cellX, cellY);
                if (distance < best)
                {
                    best = distance;
                    nearestX = x;
                    nearestY = y;
                }
            }
        }
    }
}

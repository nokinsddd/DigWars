using System;
using System.Collections.Generic;
using PvpRts.Core.Sim;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Обновляет мировую позицию юнита по текущему сегменту пути.
    /// Высота добавляется представлением.
    /// </summary>
    internal static class UnitPathHelper
    {
        public static void UpdateWorldPosition(
            ref UnitState unit,
            TerrainGrid grid,
            IReadOnlyList<TerrainPathStep> path)
        {
            if (path == null
                || path.Count == 0
                || unit.PathIndex < 0
                || unit.PathIndex >= path.Count)
            {
                unit.WorldX = grid.CellToWorldX(unit.CellX, unit.CellY);
                unit.WorldZ = grid.CellToWorldZ(unit.CellX, unit.CellY);
                return;
            }

            TerrainPathStep current = path[unit.PathIndex];
            float currentX = grid.CellToWorldX(current.X, current.Y);
            float currentZ = grid.CellToWorldZ(current.X, current.Y);

            if (unit.PathIndex + 1 < path.Count && unit.MoveProgress > 0f)
            {
                TerrainPathStep next = path[unit.PathIndex + 1];
                float t = Math.Max(0f, Math.Min(1f, unit.MoveProgress));
                unit.WorldX = currentX + (grid.CellToWorldX(next.X, next.Y) - currentX) * t;
                unit.WorldZ = currentZ + (grid.CellToWorldZ(next.X, next.Y) - currentZ) * t;
                return;
            }

            unit.WorldX = currentX;
            unit.WorldZ = currentZ;
        }
    }
}

using System;
using System.Collections.Generic;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Планировщик подхода к цели копания. Ищет ближайшую точку рядом с целью,
    /// а если подхода нет — маршрут с прокладкой тоннеля через грунт.
    /// </summary>
    public sealed class TerrainDigPlanner
    {
        private readonly TerrainGrid _grid;
        private readonly TerrainPathfinder _pathfinder;
        private readonly List<TerrainPathStep> _pathBuffer = new List<TerrainPathStep>(64);
        private readonly List<TerrainPathStep> _bestPath = new List<TerrainPathStep>(64);

        public TerrainDigPlanner(TerrainGrid grid, TerrainPathfinder pathfinder)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
        }

        public bool TryPlan(
            UnitState unit,
            int targetX,
            int targetY,
            List<TerrainPathStep> path,
            bool[] blocked = null)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            path.Clear();

            if (!_grid.InBounds(targetX, targetY)
                || !_grid.IsDiggable(targetX, targetY))
            {
                return false;
            }

            _bestPath.Clear();
            int bestLength = int.MaxValue;

            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                _grid.GetNeighbor(targetX, targetY, direction, out int standX, out int standY);
                if (!_grid.IsWalkable(standX, standY))
                {
                    continue;
                }

                if (!_pathfinder.FindPath(
                        unit.CellX,
                        unit.CellY,
                        standX,
                        standY,
                        _pathBuffer,
                        blocked))
                {
                    continue;
                }

                if (_pathBuffer.Count >= bestLength)
                {
                    continue;
                }

                bestLength = _pathBuffer.Count;
                _bestPath.Clear();
                _bestPath.AddRange(_pathBuffer);
            }

            if (bestLength != int.MaxValue)
            {
                path.AddRange(_bestPath);
                return true;
            }

            return _pathfinder.FindPathAllowingDig(
                unit.CellX,
                unit.CellY,
                targetX,
                targetY,
                path,
                blocked);
        }
    }
}

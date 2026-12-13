using System;
using System.Collections.Generic;
using PvpRts.Core.Sim;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Движение по сегментам пути. Начало первого сегмента может не совпадать
    /// с центром клетки: при смене приказа юнит продолжает путь из текущей
    /// мировой позиции, а не телепортируется назад в центр.
    /// MoveProgress хранится в клетках пройденного расстояния по текущему сегменту.
    /// </summary>
    internal static class UnitPathHelper
    {
        private const float MinSegmentLength = 0.0001f;

        public static void BeginPath(
            ref UnitState unit,
            TerrainGrid grid,
            IReadOnlyList<TerrainPathStep> path,
            bool keepWorldPosition,
            bool resetIndex = true)
        {
            if (resetIndex)
            {
                unit.PathIndex = 0;
            }

            unit.MoveProgress = 0f;

            float startX;
            float startZ;

            if (keepWorldPosition)
            {
                startX = unit.WorldX;
                startZ = unit.WorldZ;
            }
            else if (path != null
                && unit.PathIndex >= 0
                && unit.PathIndex < path.Count)
            {
                TerrainPathStep current = path[unit.PathIndex];
                startX = grid.CellToWorldX(current.X, current.Y);
                startZ = grid.CellToWorldZ(current.X, current.Y);
            }
            else
            {
                startX = grid.CellToWorldX(unit.CellX, unit.CellY);
                startZ = grid.CellToWorldZ(unit.CellX, unit.CellY);
            }

            SetSegmentStart(ref unit, grid, path, startX, startZ);
            UpdateWorldPosition(ref unit, grid, path);
        }

        /// <summary>
        /// Продвигает юнита по пути за один тик. Возвращает true, когда путь пройден.
        /// </summary>
        public static bool AdvanceAlongPath(
            ref UnitState unit,
            TerrainGrid grid,
            IReadOnlyList<TerrainPathStep> path,
            float speedCellsPerSecond)
        {
            if (path == null || path.Count <= 1 || unit.PathIndex >= path.Count - 1)
            {
                return true;
            }

            if (!IsNextWalkable(grid, path, unit.PathIndex))
            {
                return false;
            }

            float segmentLength = unit.MoveSegmentLengthCells;
            if (segmentLength <= MinSegmentLength)
            {
                SetSegmentFromCell(ref unit, grid, path);
                segmentLength = unit.MoveSegmentLengthCells;
            }

            unit.MoveProgress += speedCellsPerSecond * SimulationTime.TickSeconds;

            while (unit.MoveProgress >= segmentLength
                && unit.PathIndex < path.Count - 1)
            {
                if (!IsNextWalkable(grid, path, unit.PathIndex))
                {
                    break;
                }

                unit.MoveProgress -= segmentLength;
                unit.PathIndex++;
                TerrainPathStep step = path[unit.PathIndex];
                unit.CellX = step.X;
                unit.CellY = step.Y;

                if (unit.PathIndex >= path.Count - 1)
                {
                    break;
                }

                SetSegmentFromCell(ref unit, grid, path);
                segmentLength = unit.MoveSegmentLengthCells;
            }

            UpdateWorldPosition(ref unit, grid, path);
            return unit.PathIndex >= path.Count - 1;
        }

        private static bool IsNextWalkable(
            TerrainGrid grid,
            IReadOnlyList<TerrainPathStep> path,
            int pathIndex)
        {
            if (path == null || pathIndex + 1 >= path.Count)
            {
                return false;
            }

            TerrainPathStep next = path[pathIndex + 1];
            return grid.IsWalkable(next.X, next.Y);
        }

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

            if (unit.PathIndex + 1 >= path.Count
                || unit.MoveSegmentLengthCells <= MinSegmentLength)
            {
                TerrainPathStep current = path[unit.PathIndex];
                unit.WorldX = grid.CellToWorldX(current.X, current.Y);
                unit.WorldZ = grid.CellToWorldZ(current.X, current.Y);
                return;
            }

            TerrainPathStep next = path[unit.PathIndex + 1];
            float nextX = grid.CellToWorldX(next.X, next.Y);
            float nextZ = grid.CellToWorldZ(next.X, next.Y);
            float t = Math.Max(
                0f,
                Math.Min(1f, unit.MoveProgress / unit.MoveSegmentLengthCells));
            unit.WorldX = unit.MoveSegmentStartX
                + (nextX - unit.MoveSegmentStartX) * t;
            unit.WorldZ = unit.MoveSegmentStartZ
                + (nextZ - unit.MoveSegmentStartZ) * t;
        }

        private static void SetSegmentFromCell(
            ref UnitState unit,
            TerrainGrid grid,
            IReadOnlyList<TerrainPathStep> path)
        {
            float startX;
            float startZ;

            if (path != null
                && unit.PathIndex >= 0
                && unit.PathIndex < path.Count)
            {
                TerrainPathStep current = path[unit.PathIndex];
                startX = grid.CellToWorldX(current.X, current.Y);
                startZ = grid.CellToWorldZ(current.X, current.Y);
            }
            else
            {
                startX = grid.CellToWorldX(unit.CellX, unit.CellY);
                startZ = grid.CellToWorldZ(unit.CellX, unit.CellY);
            }

            SetSegmentStart(ref unit, grid, path, startX, startZ);
        }

        private static void SetSegmentStart(
            ref UnitState unit,
            TerrainGrid grid,
            IReadOnlyList<TerrainPathStep> path,
            float startX,
            float startZ)
        {
            unit.MoveSegmentStartX = startX;
            unit.MoveSegmentStartZ = startZ;

            if (path == null || unit.PathIndex + 1 >= path.Count)
            {
                unit.MoveSegmentLengthCells = 0f;
                return;
            }

            TerrainPathStep next = path[unit.PathIndex + 1];
            float nextX = grid.CellToWorldX(next.X, next.Y);
            float nextZ = grid.CellToWorldZ(next.X, next.Y);
            float dx = nextX - startX;
            float dz = nextZ - startZ;
            float step = TerrainHex.Sqrt3 * grid.CellSize;
            float length = (float)Math.Sqrt(dx * dx + dz * dz) / step;
            unit.MoveSegmentLengthCells = Math.Max(MinSegmentLength, length);
        }
    }
}

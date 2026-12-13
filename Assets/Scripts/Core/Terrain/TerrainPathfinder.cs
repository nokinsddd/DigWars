using System;
using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Детерминированный A* по пустым клеткам. Буферы переиспользуются,
    /// путь пишется в переданный список — в тике не должно быть аллокаций.
    /// </summary>
    public sealed class TerrainPathfinder
    {
        private const int MaxExpandedNodes = 200000;
        private const int DigCost = 4;

        private readonly TerrainGrid _grid;
        private readonly int[] _gScore;
        private readonly int[] _fScore;
        private readonly int[] _cameFrom;
        private readonly byte[] _state;
        private readonly int[] _heap;
        private readonly int[] _touched;
        private int _heapCount;
        private int _touchedCount;

        public TerrainPathfinder(TerrainGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            int cellCount = grid.CellCount;
            _gScore = new int[cellCount];
            _fScore = new int[cellCount];
            _cameFrom = new int[cellCount];
            _state = new byte[cellCount];
            _heap = new int[cellCount * 4];
            _touched = new int[cellCount];

            for (int i = 0; i < cellCount; i++)
            {
                _gScore[i] = int.MaxValue;
                _fScore[i] = int.MaxValue;
                _cameFrom[i] = -1;
            }
        }

        public bool FindPath(
            int startX,
            int startY,
            int goalX,
            int goalY,
            List<TerrainPathStep> path,
            bool[] blocked = null)
        {
            return FindPathInternal(
                startX,
                startY,
                goalX,
                goalY,
                path,
                false,
                blocked);
        }

        /// <summary>
        /// Путь с прокладкой через грунт: пустая клетка стоит 1, копаемая — DigCost.
        /// Нужен рабочему, когда до цели нельзя дойти по готовым тоннелям.
        /// </summary>
        public bool FindPathAllowingDig(
            int startX,
            int startY,
            int goalX,
            int goalY,
            List<TerrainPathStep> path,
            bool[] blocked = null)
        {
            return FindPathInternal(
                startX,
                startY,
                goalX,
                goalY,
                path,
                true,
                blocked);
        }

        private bool FindPathInternal(
            int startX,
            int startY,
            int goalX,
            int goalY,
            List<TerrainPathStep> path,
            bool allowDig,
            bool[] blocked)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            path.Clear();

            if (!_grid.InBounds(startX, startY)
                || !_grid.InBounds(goalX, goalY)
                || !_grid.IsWalkable(startX, startY))
            {
                return false;
            }

            bool goalIsValid = allowDig
                ? _grid.IsWalkable(goalX, goalY) || _grid.IsDiggable(goalX, goalY)
                : _grid.IsWalkable(goalX, goalY);

            if (!goalIsValid)
            {
                return false;
            }

            int start = _grid.IndexOf(startX, startY);
            int goal = _grid.IndexOf(goalX, goalY);
            if (blocked != null
                && start != goal
                && _grid.IsWalkable(goalX, goalY)
                && blocked[goal])
            {
                return false;
            }
            if (start == goal)
            {
                path.Add(new TerrainPathStep(startX, startY));
                return true;
            }

            ResetScores();
            _gScore[start] = 0;
            _fScore[start] = Heuristic(startX, startY, goalX, goalY);
            _cameFrom[start] = -1;
            _state[start] = 1;
            _touched[_touchedCount++] = start;
            Push(start);

            int expanded = 0;

            while (_heapCount > 0)
            {
                int current = Pop();
                if (_state[current] == 2)
                {
                    continue;
                }

                if (current == goal)
                {
                    Reconstruct(start, goal, path);
                    return true;
                }

                _state[current] = 2;
                expanded++;
                if (expanded > MaxExpandedNodes)
                {
                    return false;
                }

                int x = current % _grid.Width;
                int y = current / _grid.Width;
                for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
                {
                    _grid.GetNeighbor(x, y, direction, out int nx, out int ny);
                    TryRelax(
                        current,
                        nx,
                        ny,
                        goalX,
                        goalY,
                        allowDig,
                        blocked);
                }
            }

            return false;
        }

        /// <summary>
        /// Ищет ближайшую проходимую клетку в радиусе maxRadius.
        /// Нужен для приказа копать: рабочему надо встать рядом с целиной.
        /// </summary>
        public bool TryFindNearestWalkable(
            int targetX,
            int targetY,
            int maxRadius,
            out int walkableX,
            out int walkableY)
        {
            walkableX = targetX;
            walkableY = targetY;

            if (_grid.InBounds(targetX, targetY) && _grid.IsWalkable(targetX, targetY))
            {
                return true;
            }

            int bestDistance = int.MaxValue;
            bool found = false;

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        int x = targetX + dx;
                        int y = targetY + dy;
                        if (!_grid.InBounds(x, y) || !_grid.IsWalkable(x, y))
                        {
                            continue;
                        }

                        int distance = TerrainHex.Distance(targetX, targetY, x, y);
                        if (distance < bestDistance
                            || (distance == bestDistance
                                && (y < walkableY || (y == walkableY && x < walkableX))))
                        {
                            bestDistance = distance;
                            walkableX = x;
                            walkableY = y;
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    return true;
                }
            }

            return false;
        }

        private void TryRelax(
            int current,
            int x,
            int y,
            int goalX,
            int goalY,
            bool allowDig,
            bool[] blocked)
        {
            if (!_grid.InBounds(x, y))
            {
                return;
            }

            TerrainCellType cell = _grid.GetCell(x, y);
            int stepCost;

            if (cell == TerrainCellType.Empty)
            {
                if (blocked != null && blocked[_grid.IndexOf(x, y)])
                {
                    return;
                }

                stepCost = 1;
            }
            else if (allowDig && cell.IsDiggable())
            {
                stepCost = DigCost;
            }
            else
            {
                return;
            }

            int index = _grid.IndexOf(x, y);
            if (_state[index] == 2)
            {
                return;
            }

            int tentative = _gScore[current] + stepCost;
            if (tentative >= _gScore[index])
            {
                return;
            }

            if (_gScore[index] == int.MaxValue)
            {
                _touched[_touchedCount++] = index;
            }

            _gScore[index] = tentative;
            _fScore[index] = tentative + Heuristic(x, y, goalX, goalY);
            _cameFrom[index] = current;
            _state[index] = 1;
            Push(index);
        }

        private void Reconstruct(int start, int goal, List<TerrainPathStep> path)
        {
            int current = goal;
            while (current != -1)
            {
                path.Add(new TerrainPathStep(current % _grid.Width, current / _grid.Width));
                if (current == start)
                {
                    break;
                }

                current = _cameFrom[current];
            }

            path.Reverse();
        }

        private void ResetScores()
        {
            for (int i = 0; i < _touchedCount; i++)
            {
                int index = _touched[i];
                _gScore[index] = int.MaxValue;
                _fScore[index] = int.MaxValue;
                _cameFrom[index] = -1;
                _state[index] = 0;
            }

            _touchedCount = 0;
            _heapCount = 0;
        }

        private void Push(int index)
        {
            _heap[_heapCount] = index;
            int child = _heapCount;
            _heapCount++;

            while (child > 0)
            {
                int parent = (child - 1) / 2;
                if (!IsLower(child, parent))
                {
                    break;
                }

                int temp = _heap[parent];
                _heap[parent] = _heap[child];
                _heap[child] = temp;
                child = parent;
            }
        }

        private int Pop()
        {
            int result = _heap[0];
            _heapCount--;
            _heap[0] = _heap[_heapCount];

            int parent = 0;
            while (true)
            {
                int left = parent * 2 + 1;
                if (left >= _heapCount)
                {
                    break;
                }

                int right = left + 1;
                int best = left;
                if (right < _heapCount && IsLower(right, left))
                {
                    best = right;
                }

                if (!IsLower(best, parent))
                {
                    break;
                }

                int temp = _heap[parent];
                _heap[parent] = _heap[best];
                _heap[best] = temp;
                parent = best;
            }

            return result;
        }

        private bool IsLower(int a, int b)
        {
            int nodeA = _heap[a];
            int nodeB = _heap[b];

            if (_fScore[nodeA] != _fScore[nodeB])
            {
                return _fScore[nodeA] < _fScore[nodeB];
            }

            int heuristicA = _fScore[nodeA] - _gScore[nodeA];
            int heuristicB = _fScore[nodeB] - _gScore[nodeB];
            if (heuristicA != heuristicB)
            {
                return heuristicA < heuristicB;
            }

            return nodeA < nodeB;
        }

        private static int Heuristic(int x, int y, int goalX, int goalY)
        {
            return TerrainHex.Distance(x, y, goalX, goalY);
        }
    }
}

using System;
using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Песочница симуляции: рабочие, движение по путям и копание.
    /// Время фиксированное — снаружи вызывается Tick() с частотой 20 Гц.
    /// </summary>
    public sealed class TerrainSandbox
    {
        public const float FixedDelta = 0.05f;
        public const float MoveSpeedCellsPerSecond = 2.5f;
        public const float DigSeconds = 1.2f;

        private readonly TerrainMap _map;
        private readonly TerrainGrid _grid;
        private readonly TerrainPathfinder _pathfinder;
        private readonly List<WorkerState> _workers = new List<WorkerState>();
        private readonly List<TerrainPathStep> _pathBuffer = new List<TerrainPathStep>();
        private readonly List<TerrainPathStep> _bestDigPath = new List<TerrainPathStep>();
        private readonly HashSet<int> _designatedCells = new HashSet<int>();
        private readonly int[] _assignedWorkerByCell;
        private readonly List<int> _assignmentCandidates = new List<int>();
        private readonly List<int> _cancelCells = new List<int>();
        private int _designationVersion;
        private int _nextWorkerId;

        public TerrainMap Map
        {
            get { return _map; }
        }

        public TerrainGrid Grid
        {
            get { return _grid; }
        }

        public IReadOnlyList<WorkerState> Workers
        {
            get { return _workers; }
        }

        public event Action<WorkerState, TerrainCellType> CellDug;

        public TerrainSandbox(TerrainMap map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _grid = map.Grid;
            _pathfinder = new TerrainPathfinder(_grid);
            _assignedWorkerByCell = new int[_grid.CellCount];

            for (int i = 0; i < _assignedWorkerByCell.Length; i++)
            {
                _assignedWorkerByCell[i] = -1;
            }
        }

        public int DesignationCount
        {
            get { return _designatedCells.Count; }
        }

        public int DesignationVersion
        {
            get { return _designationVersion; }
        }

        public int DesignateDigArea(int minX, int minY, int maxX, int maxY)
        {
            if (minX > maxX)
            {
                int temp = minX;
                minX = maxX;
                maxX = temp;
            }

            if (minY > maxY)
            {
                int temp = minY;
                minY = maxY;
                maxY = temp;
            }

            minX = Math.Max(0, minX);
            minY = Math.Max(0, minY);
            maxX = Math.Min(_grid.Width - 1, maxX);
            maxY = Math.Min(_grid.Height - 1, maxY);

            int added = 0;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (!_grid.IsDiggable(x, y))
                    {
                        continue;
                    }

                    if (_designatedCells.Add(_grid.IndexOf(x, y)))
                    {
                        added++;
                    }
                }
            }

            if (added > 0)
            {
                _designationVersion++;
            }

            return added;
        }

        public void CopyDesignatedCells(List<int> buffer)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            buffer.Clear();
            foreach (int cell in _designatedCells)
            {
                buffer.Add(cell);
            }
        }

        public int CancelDesignationArea(int minX, int minY, int maxX, int maxY)
        {
            if (minX > maxX)
            {
                int temp = minX;
                minX = maxX;
                maxX = temp;
            }

            if (minY > maxY)
            {
                int temp = minY;
                minY = maxY;
                maxY = temp;
            }

            minX = Math.Max(0, minX);
            minY = Math.Max(0, minY);
            maxX = Math.Min(_grid.Width - 1, maxX);
            maxY = Math.Min(_grid.Height - 1, maxY);

            _cancelCells.Clear();
            foreach (int cell in _designatedCells)
            {
                int x = cell % _grid.Width;
                int y = cell / _grid.Width;
                if (x >= minX && x <= maxX && y >= minY && y <= maxY)
                {
                    _cancelCells.Add(cell);
                }
            }

            return CancelDesignations(_cancelCells);
        }

        public int CancelAllDesignations()
        {
            _cancelCells.Clear();
            _cancelCells.AddRange(_designatedCells);
            return CancelDesignations(_cancelCells);
        }

        private int CancelDesignations(List<int> cells)
        {
            int removed = 0;

            for (int i = 0; i < cells.Count; i++)
            {
                int cellIndex = cells[i];
                if (!_designatedCells.Contains(cellIndex))
                {
                    continue;
                }

                int workerId = _assignedWorkerByCell[cellIndex];
                if (workerId >= 0)
                {
                    CancelWorkerTask(GetWorker(workerId), cellIndex);
                }

                RemoveDesignation(cellIndex);
                removed++;
            }

            return removed;
        }

        private void CancelWorkerTask(WorkerState worker, int cellIndex)
        {
            if (worker == null || worker.AssignedDigCell != cellIndex)
            {
                return;
            }

            ClearAssignment(worker);

            if (worker.Action == WorkerAction.MovingToDig
                || worker.Action == WorkerAction.Digging)
            {
                worker.Action = WorkerAction.Idle;
                worker.Path.Clear();
                worker.PathIndex = 0;
                worker.MoveProgress = 0f;
                worker.DigProgress = 0f;
                worker.IsTunneling = false;
                worker.DigCellX = -1;
                worker.DigCellY = -1;
                UpdateWorldPosition(worker);
            }
        }

        public WorkerState SpawnWorker(int team, int cellX, int cellY)
        {
            if (!_grid.IsWalkable(cellX, cellY))
            {
                throw new ArgumentException($"Cell ({cellX}, {cellY}) is not walkable.");
            }

            var worker = new WorkerState(_nextWorkerId++, team, cellX, cellY);
            UpdateWorldPosition(worker);
            _workers.Add(worker);
            return worker;
        }

        public WorkerState GetWorker(int workerId)
        {
            for (int i = 0; i < _workers.Count; i++)
            {
                if (_workers[i].Id == workerId)
                {
                    return _workers[i];
                }
            }

            return null;
        }

        public bool MoveWorker(int workerId, int targetX, int targetY)
        {
            WorkerState worker = GetWorker(workerId);
            if (worker == null)
            {
                return false;
            }

            ClearAssignment(worker);

            if (!_grid.IsWalkable(targetX, targetY))
            {
                return false;
            }

            if (!_pathfinder.FindPath(worker.CellX, worker.CellY, targetX, targetY, worker.Path))
            {
                return false;
            }

            worker.TargetCellX = targetX;
            worker.TargetCellY = targetY;
            worker.DigCellX = -1;
            worker.DigCellY = -1;
            worker.DigProgress = 0f;
            worker.MoveProgress = 0f;
            worker.IsTunneling = false;

            if (worker.Path.Count <= 1)
            {
                worker.PathIndex = 0;
                worker.Action = WorkerAction.Idle;
            }
            else
            {
                worker.PathIndex = 0;
                worker.Action = WorkerAction.Moving;
            }

            UpdateWorldPosition(worker);
            return true;
        }

        public bool DigWorker(int workerId, int targetX, int targetY)
        {
            WorkerState worker = GetWorker(workerId);
            if (worker == null || !_grid.IsDiggable(targetX, targetY))
            {
                return false;
            }

            ClearAssignment(worker);
            RemoveDesignation(_grid.IndexOf(targetX, targetY));

            if (!TryFindDigStand(worker, targetX, targetY, out int standX, out int standY))
            {
                return false;
            }

            worker.Path.Clear();
            worker.Path.AddRange(_bestDigPath);

            worker.TargetCellX = targetX;
            worker.TargetCellY = targetY;
            worker.DigCellX = targetX;
            worker.DigCellY = targetY;
            worker.DigProgress = 0f;
            worker.MoveProgress = 0f;
            worker.IsTunneling = false;

            if (worker.Path.Count <= 1)
            {
                worker.PathIndex = 0;
                worker.Action = WorkerAction.Digging;
            }
            else
            {
                worker.PathIndex = 0;
                worker.Action = WorkerAction.MovingToDig;
            }

            UpdateWorldPosition(worker);
            return true;
        }

        private bool TryFindDigStand(
            WorkerState worker,
            int targetX,
            int targetY,
            out int standX,
            out int standY)
        {
            standX = -1;
            standY = -1;
            int bestLength = int.MaxValue;
            bool found = false;

            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                _grid.GetNeighbor(targetX, targetY, direction, out int standCellX, out int standCellY);
                TryDigStandFrom(
                    worker,
                    standCellX,
                    standCellY,
                    ref bestLength,
                    ref standX,
                    ref standY,
                    ref found);
            }

            if (found)
            {
                return true;
            }

            if (!_grid.IsDiggable(targetX, targetY))
            {
                return false;
            }

            if (!_pathfinder.FindPathAllowingDig(
                    worker.CellX,
                    worker.CellY,
                    targetX,
                    targetY,
                    _pathBuffer))
            {
                return false;
            }

            _bestDigPath.Clear();
            _bestDigPath.AddRange(_pathBuffer);
            standX = targetX;
            standY = targetY;
            return true;
        }

        private void TryDigStandFrom(
            WorkerState worker,
            int cellX,
            int cellY,
            ref int bestLength,
            ref int standX,
            ref int standY,
            ref bool found)
        {
            if (!_grid.IsWalkable(cellX, cellY))
            {
                return;
            }

            if (!_pathfinder.FindPath(worker.CellX, worker.CellY, cellX, cellY, _pathBuffer))
            {
                return;
            }

            if (_pathBuffer.Count >= bestLength)
            {
                return;
            }

            bestLength = _pathBuffer.Count;
            _bestDigPath.Clear();
            _bestDigPath.AddRange(_pathBuffer);
            standX = cellX;
            standY = cellY;
            found = true;
        }

        public void Tick()
        {
            for (int i = 0; i < _workers.Count; i++)
            {
                WorkerState worker = _workers[i];

                if (worker.Action == WorkerAction.Moving
                    || worker.Action == WorkerAction.MovingToDig)
                {
                    AdvanceMovement(worker);
                }

                if (worker.Action == WorkerAction.Digging)
                {
                    AdvanceDigging(worker);
                }
            }

            AssignIdleWorkers();
        }

        private void AssignIdleWorkers()
        {
            if (_designatedCells.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _workers.Count; i++)
            {
                WorkerState worker = _workers[i];
                if (worker.Action == WorkerAction.Idle && worker.AssignedDigCell < 0)
                {
                    TryAssignNearestDesignation(worker);
                }
            }
        }

        private bool TryAssignNearestDesignation(WorkerState worker)
        {
            _assignmentCandidates.Clear();
            int maxAttempts = Math.Min(8, _designatedCells.Count);

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                int bestCell = -1;
                int bestDistance = int.MaxValue;

                foreach (int cell in _designatedCells)
                {
                    if (_assignedWorkerByCell[cell] != -1
                        || _assignmentCandidates.Contains(cell))
                    {
                        continue;
                    }

                    int x = cell % _grid.Width;
                    int y = cell / _grid.Width;
                    int distance = Math.Abs(x - worker.CellX) + Math.Abs(y - worker.CellY);

                    if (distance < bestDistance
                        || (distance == bestDistance && (bestCell < 0 || cell < bestCell)))
                    {
                        bestDistance = distance;
                        bestCell = cell;
                    }
                }

                if (bestCell < 0)
                {
                    return false;
                }

                _assignmentCandidates.Add(bestCell);
                int targetX = bestCell % _grid.Width;
                int targetY = bestCell / _grid.Width;

                if (!_grid.IsDiggable(targetX, targetY))
                {
                    RemoveDesignation(bestCell);
                    continue;
                }

                if (!TryFindDigStand(worker, targetX, targetY, out _, out _))
                {
                    continue;
                }

                worker.Path.Clear();
                worker.Path.AddRange(_bestDigPath);
                worker.TargetCellX = targetX;
                worker.TargetCellY = targetY;
                worker.DigCellX = targetX;
                worker.DigCellY = targetY;
                worker.DigProgress = 0f;
                worker.MoveProgress = 0f;
                worker.PathIndex = 0;
                worker.Action = worker.Path.Count <= 1
                    ? WorkerAction.Digging
                    : WorkerAction.MovingToDig;
                worker.IsTunneling = false;
                worker.AssignedDigCell = bestCell;
                _assignedWorkerByCell[bestCell] = worker.Id;
                UpdateWorldPosition(worker);
                return true;
            }

            return false;
        }

        private void ClearAssignment(WorkerState worker)
        {
            int cell = worker.AssignedDigCell;
            if (cell < 0)
            {
                return;
            }

            if (_assignedWorkerByCell[cell] == worker.Id)
            {
                _assignedWorkerByCell[cell] = -1;
            }

            worker.AssignedDigCell = -1;
        }

        private void RemoveDesignation(int cellIndex)
        {
            if (cellIndex < 0 || cellIndex >= _assignedWorkerByCell.Length)
            {
                return;
            }

            _assignedWorkerByCell[cellIndex] = -1;
            if (_designatedCells.Remove(cellIndex))
            {
                _designationVersion++;
            }
        }

        private void AdvanceMovement(WorkerState worker)
        {
            if (worker.Path.Count <= 1 || worker.PathIndex >= worker.Path.Count)
            {
                worker.Action = WorkerAction.Idle;
                worker.IsTunneling = false;
                worker.MoveProgress = 0f;
                UpdateWorldPosition(worker);
                return;
            }

            int nextIndex = worker.PathIndex + 1;
            if (nextIndex < worker.Path.Count)
            {
                TerrainPathStep next = worker.Path[nextIndex];
                if (!_grid.IsWalkable(next.X, next.Y))
                {
                    bool isFinalTarget = nextIndex == worker.Path.Count - 1;
                    worker.DigCellX = next.X;
                    worker.DigCellY = next.Y;
                    worker.Action = WorkerAction.Digging;
                    worker.IsTunneling = !isFinalTarget;
                    worker.DigProgress = 0f;
                    worker.MoveProgress = 0f;
                    return;
                }
            }

            worker.MoveProgress += MoveSpeedCellsPerSecond * FixedDelta;

            while (worker.MoveProgress >= 1f && worker.PathIndex < worker.Path.Count - 1)
            {
                worker.MoveProgress -= 1f;
                worker.PathIndex++;
                TerrainPathStep step = worker.Path[worker.PathIndex];
                worker.CellX = step.X;
                worker.CellY = step.Y;
            }

            if (worker.PathIndex >= worker.Path.Count - 1)
            {
                worker.MoveProgress = 0f;
                worker.IsTunneling = false;
                worker.Action = worker.Action == WorkerAction.MovingToDig
                    ? WorkerAction.Digging
                    : WorkerAction.Idle;
            }

            UpdateWorldPosition(worker);
        }

        private void AdvanceDigging(WorkerState worker)
        {
            worker.DigProgress += FixedDelta / DigSeconds;
            if (worker.DigProgress < 1f)
            {
                return;
            }

            worker.DigProgress = 0f;
            bool wasTunneling = worker.IsTunneling;
            worker.IsTunneling = false;
            int cellIndex = _grid.IndexOf(worker.DigCellX, worker.DigCellY);

            if (!wasTunneling)
            {
                ClearAssignment(worker);
            }

            RemoveDesignation(cellIndex);

            if (_grid.TryDig(worker.DigCellX, worker.DigCellY, out TerrainCellType dugCell))
            {
                CellDug?.Invoke(worker, dugCell);
            }

            if (wasTunneling && worker.PathIndex + 1 < worker.Path.Count)
            {
                worker.PathIndex++;
                TerrainPathStep step = worker.Path[worker.PathIndex];
                worker.CellX = step.X;
                worker.CellY = step.Y;
                worker.MoveProgress = 0f;
                worker.Action = WorkerAction.MovingToDig;
                worker.DigCellX = -1;
                worker.DigCellY = -1;
                UpdateWorldPosition(worker);
                return;
            }

            worker.Action = WorkerAction.Idle;
            worker.DigCellX = -1;
            worker.DigCellY = -1;
        }

        private void UpdateWorldPosition(WorkerState worker)
        {
            if (worker.Path.Count == 0 || worker.PathIndex >= worker.Path.Count)
            {
                worker.WorldX = _grid.CellToWorldX(worker.CellX, worker.CellY);
                worker.WorldZ = _grid.CellToWorldZ(worker.CellX, worker.CellY);
                return;
            }

            TerrainPathStep current = worker.Path[worker.PathIndex];
            float currentX = _grid.CellToWorldX(current.X, current.Y);
            float currentZ = _grid.CellToWorldZ(current.X, current.Y);

            if (worker.PathIndex + 1 < worker.Path.Count && worker.MoveProgress > 0f)
            {
                TerrainPathStep next = worker.Path[worker.PathIndex + 1];
                float t = Math.Max(0f, Math.Min(1f, worker.MoveProgress));
                worker.WorldX = currentX + (_grid.CellToWorldX(next.X, next.Y) - currentX) * t;
                worker.WorldZ = currentZ + (_grid.CellToWorldZ(next.X, next.Y) - currentZ) * t;
                return;
            }

            worker.WorldX = currentX;
            worker.WorldZ = currentZ;
        }
    }
}

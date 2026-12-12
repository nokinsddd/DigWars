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
            if (worker == null || !_grid.IsWalkable(targetX, targetY))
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

            TryDigStandFrom(worker, targetX - 1, targetY, ref bestLength, ref standX, ref standY, ref found);
            TryDigStandFrom(worker, targetX + 1, targetY, ref bestLength, ref standX, ref standY, ref found);
            TryDigStandFrom(worker, targetX, targetY - 1, ref bestLength, ref standX, ref standY, ref found);
            TryDigStandFrom(worker, targetX, targetY + 1, ref bestLength, ref standX, ref standY, ref found);

            return found;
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
        }

        private void AdvanceMovement(WorkerState worker)
        {
            if (worker.Path.Count <= 1 || worker.PathIndex >= worker.Path.Count)
            {
                worker.Action = WorkerAction.Idle;
                worker.MoveProgress = 0f;
                UpdateWorldPosition(worker);
                return;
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
            if (_grid.TryDig(worker.DigCellX, worker.DigCellY, out TerrainCellType dugCell))
            {
                CellDug?.Invoke(worker, dugCell);
            }

            worker.Action = WorkerAction.Idle;
            worker.DigCellX = -1;
            worker.DigCellY = -1;
        }

        private void UpdateWorldPosition(WorkerState worker)
        {
            if (worker.Path.Count == 0 || worker.PathIndex >= worker.Path.Count)
            {
                worker.WorldX = _grid.CellToWorldX(worker.CellX);
                worker.WorldZ = _grid.CellToWorldY(worker.CellY);
                return;
            }

            TerrainPathStep current = worker.Path[worker.PathIndex];
            float currentX = _grid.CellToWorldX(current.X);
            float currentZ = _grid.CellToWorldY(current.Y);

            if (worker.PathIndex + 1 < worker.Path.Count && worker.MoveProgress > 0f)
            {
                TerrainPathStep next = worker.Path[worker.PathIndex + 1];
                float t = Math.Max(0f, Math.Min(1f, worker.MoveProgress));
                worker.WorldX = currentX + (_grid.CellToWorldX(next.X) - currentX) * t;
                worker.WorldZ = currentZ + (_grid.CellToWorldY(next.Y) - currentZ) * t;
                return;
            }

            worker.WorldX = currentX;
            worker.WorldZ = currentZ;
        }
    }
}

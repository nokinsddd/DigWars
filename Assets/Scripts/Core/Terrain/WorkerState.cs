using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Состояние рабочего. Позиция в мире — X/Z (плоскость карты);
    /// высоту добавляет представление.
    /// </summary>
    public sealed class WorkerState
    {
        public const int CarryCapacity = 30;

        public int Id { get; }
        public int Team { get; }
        public WorkerAction Action { get; internal set; }
        public int CellX { get; internal set; }
        public int CellY { get; internal set; }
        public int TargetCellX { get; internal set; }
        public int TargetCellY { get; internal set; }
        public int DigCellX { get; internal set; }
        public int DigCellY { get; internal set; }
        public float WorldX { get; internal set; }
        public float WorldZ { get; internal set; }
        public float MoveProgress { get; internal set; }
        public float DigProgress { get; internal set; }
        public TerrainResourceType CarriedType { get; internal set; }
        public int CarriedAmount { get; internal set; }

        internal int AssignedDigCell { get; set; } = -1;
        internal bool IsTunneling { get; set; }

        internal readonly List<TerrainPathStep> Path = new List<TerrainPathStep>();
        internal int PathIndex;

        public IReadOnlyList<TerrainPathStep> CurrentPath
        {
            get { return Path; }
        }

        public WorkerState(int id, int team, int cellX, int cellY)
        {
            Id = id;
            Team = team;
            CellX = cellX;
            CellY = cellY;
            TargetCellX = cellX;
            TargetCellY = cellY;
            DigCellX = -1;
            DigCellY = -1;
            Action = WorkerAction.Idle;
            CarriedType = TerrainResourceType.None;
        }
    }
}

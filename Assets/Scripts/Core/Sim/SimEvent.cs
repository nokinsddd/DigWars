using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Доменное событие тика. Поля CellX/CellY/Value интерпретируются по типу события.
    /// События копятся за тик и разбираются представлением после симуляции.
    /// </summary>
    public readonly struct SimEvent
    {
        public SimEventType Type { get; }
        public EntityId Entity { get; }
        public int CellX { get; }
        public int CellY { get; }
        public int Value { get; }

        public SimEvent(
            SimEventType type,
            EntityId entity,
            int cellX = 0,
            int cellY = 0,
            int value = 0)
        {
            Type = type;
            Entity = entity;
            CellX = cellX;
            CellY = cellY;
            Value = value;
        }

        public static SimEvent CellDug(
            EntityId worker,
            int cellX,
            int cellY,
            TerrainCellType cellType)
        {
            return new SimEvent(SimEventType.CellDug, worker, cellX, cellY, (int)cellType);
        }
    }
}

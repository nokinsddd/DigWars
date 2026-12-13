namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Заявка юнита на клетку. Хранится вместе с UnitState, чтобы системы
    /// могли читать приказ без отдельных очередей в горячем пути.
    /// </summary>
    public readonly struct UnitOrder
    {
        public static readonly UnitOrder None = default;

        public UnitOrderType Type { get; }
        public int CellX { get; }
        public int CellY { get; }
        public EntityId Building { get; }
        public EntityId Target { get; }

        public bool HasOrder
        {
            get { return Type != UnitOrderType.None; }
        }

        public UnitOrder(
            UnitOrderType type,
            int cellX,
            int cellY,
            EntityId building = default,
            EntityId target = default)
        {
            Type = type;
            CellX = cellX;
            CellY = cellY;
            Building = building;
            Target = target;
        }
    }
}

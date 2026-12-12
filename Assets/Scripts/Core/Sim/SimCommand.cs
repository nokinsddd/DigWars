namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Приказ игрока. Приказ — структура, чтобы очередь не аллоцировала.
    /// Валидация владения и целей выполняется серверной системой команд.
    /// </summary>
    public readonly struct SimCommand
    {
        public SimCommandType Type { get; }
        public EntityId Unit { get; }
        public int Player { get; }
        public int CellX { get; }
        public int CellY { get; }

        public SimCommand(
            SimCommandType type,
            EntityId unit,
            int player,
            int cellX = 0,
            int cellY = 0)
        {
            Type = type;
            Unit = unit;
            Player = player;
            CellX = cellX;
            CellY = cellY;
        }

        public static SimCommand Move(EntityId unit, int player, int cellX, int cellY)
        {
            return new SimCommand(SimCommandType.Move, unit, player, cellX, cellY);
        }

        public static SimCommand Dig(EntityId unit, int player, int cellX, int cellY)
        {
            return new SimCommand(SimCommandType.Dig, unit, player, cellX, cellY);
        }

        public static SimCommand Stop(EntityId unit, int player)
        {
            return new SimCommand(SimCommandType.Stop, unit, player);
        }
    }
}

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
        public EntityId Target { get; }
        public bool Queued { get; }

        public SimCommand(
            SimCommandType type,
            EntityId unit,
            int player,
            int cellX = 0,
            int cellY = 0,
            EntityId target = default,
            bool queued = false)
        {
            Type = type;
            Unit = unit;
            Player = player;
            CellX = cellX;
            CellY = cellY;
            Target = target;
            Queued = queued;
        }

        public static SimCommand Move(
            EntityId unit,
            int player,
            int cellX,
            int cellY,
            bool queued = false)
        {
            return new SimCommand(
                SimCommandType.Move,
                unit,
                player,
                cellX,
                cellY,
                queued: queued);
        }

        public static SimCommand Dig(
            EntityId unit,
            int player,
            int cellX,
            int cellY,
            bool queued = false)
        {
            return new SimCommand(
                SimCommandType.Dig,
                unit,
                player,
                cellX,
                cellY,
                queued: queued);
        }

        public static SimCommand Attack(
            EntityId unit,
            int player,
            EntityId target,
            int cellX,
            int cellY,
            bool queued = false)
        {
            return new SimCommand(
                SimCommandType.Attack,
                unit,
                player,
                cellX,
                cellY,
                target,
                queued);
        }

        public static SimCommand Stop(EntityId unit, int player)
        {
            return new SimCommand(SimCommandType.Stop, unit, player);
        }
    }
}

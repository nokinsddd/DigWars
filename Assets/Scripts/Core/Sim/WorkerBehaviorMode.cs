namespace PvpRts.Core.Sim
{
    /// Режим поведения рабочего: автономный сам ищет работу,
    /// ручной — выполняет только выданный приказ и затем останавливается.
    public enum WorkerBehaviorMode : byte
    {
        Autonomous = 0,
        Manual = 1
    }
}

namespace PvpRts.Core.Sim
{
    /// Типы приказов, которые принимает симуляция.
    public enum SimCommandType : byte
    {
        None = 0,
        Move = 1,
        Dig = 2,
        Stop = 3,
        Attack = 4
    }
}

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Типы доменных событий. Enum расширяется по мере появления геймплея.
    /// </summary>
    public enum SimEventType : byte
    {
        None = 0,
        CellDug = 1,
        EntitySpawned = 2,
        EntityDestroyed = 3
    }
}

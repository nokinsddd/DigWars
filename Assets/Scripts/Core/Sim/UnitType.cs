namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Тип юнита. В MVP реализуются рабочий и пехотинец; остальные типы добавляются данными.
    /// </summary>
    public enum UnitType : byte
    {
        None = 0,
        Worker = 1,
        Infantry = 2,
        DrillingMachine = 3,
        SteamWalker = 4
    }
}

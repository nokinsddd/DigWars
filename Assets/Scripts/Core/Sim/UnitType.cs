namespace PvpRts.Core.Sim
{
    /// Тип юнита. В MVP реализуются рабочий и пехотинец; остальные типы добавляются данными.
    public enum UnitType : byte
    {
        None = 0,
        Worker = 1,
        Infantry = 2,
        DrillingMachine = 3,
        SteamWalker = 4,
        SteamLance = 5,
        SteamTank = 6,
        Shieldbearer = 7,
        SteamBorer = 8,
        SteamRepeater = 9,
        RivetCannon = 10,
        TunnelScout = 11
    }
}

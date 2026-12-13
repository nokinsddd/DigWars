namespace PvpRts.Core.Sim
{
    /// Роли зданий. В MVP обязательны главная база и станция переработки.
    public enum BuildingType : byte
    {
        None = 0,
        MainBase = 1,
        Refinery = 2,
        Barracks = 3,
        Generator = 4,
        ScienceCenter = 5,
        Hangar = 6
    }
}

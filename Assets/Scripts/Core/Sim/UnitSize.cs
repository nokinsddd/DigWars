namespace PvpRts.Core.Sim
{
    /// Габарит юнита для занятия клеток: обычные войска до трёх в клетке,
    /// крупная техника — одна, huge-юниты занимают несколько клеток.
    public enum UnitSize : byte
    {
        Small = 0,
        Large = 1,
        Huge = 2
    }
}

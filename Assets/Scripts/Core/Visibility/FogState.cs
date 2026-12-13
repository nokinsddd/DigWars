namespace PvpRts.Core.Visibility
{
    /// Состояние клетки в тумане войны для конкретного игрока.
    public enum FogState : byte
    {
        Unexplored = 0,
        Explored = 1,
        Visible = 2
    }
}

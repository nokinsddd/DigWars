namespace PvpRts.Core.Visibility
{
    /// <summary>
    /// Состояние клетки в тумане войны для конкретного игрока.
    /// </summary>
    public enum FogState : byte
    {
        Unexplored = 0,
        Explored = 1,
        Visible = 2
    }
}

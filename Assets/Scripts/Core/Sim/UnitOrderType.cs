namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Текущая заявка юнита. Системы движения и копания интерпретируют её по типу.
    /// </summary>
    public enum UnitOrderType : byte
    {
        None = 0,
        Move = 1,
        Dig = 2,
        Build = 3,
        Attack = 4
    }
}

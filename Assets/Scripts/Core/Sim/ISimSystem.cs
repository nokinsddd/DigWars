namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Одна детерминированная система симуляции. Вызывается один раз за тик.
    /// </summary>
    public interface ISimSystem
    {
        void Tick(World world);
    }
}

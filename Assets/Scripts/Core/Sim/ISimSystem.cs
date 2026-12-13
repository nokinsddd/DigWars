namespace PvpRts.Core.Sim
{
    /// Одна детерминированная система симуляции. Вызывается один раз за тик.
    public interface ISimSystem
    {
        void Tick(World world);
    }
}

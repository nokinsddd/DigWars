namespace PvpRts.Core.Tech
{
    /// <summary>
    /// Тип эффекта изученной технологии.
    /// </summary>
    public enum TechEffectType : byte
    {
        None = 0,
        MiningSpeedMultiplier = 1,
        CargoCapacityBonus = 2,
        AttackDamageBonus = 3,
        AttackRangeBonus = 4
    }
}

namespace PvpRts.Core.Tech
{
    /// Тип эффекта изученной технологии.
    public enum TechEffectType : byte
    {
        None = 0,
        MiningSpeedMultiplier = 1,
        CargoCapacityBonus = 2,
        AttackDamageBonus = 3,
        AttackRangeBonus = 4,
        PipeCostReduction = 5,
        RefinerySpeedMultiplier = 6
    }
}

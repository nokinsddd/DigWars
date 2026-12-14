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
        RefinerySpeedMultiplier = 6,
        MoveSpeedMultiplier = 7,
        SightRadiusBonus = 8,
        InfantryDamageReduction = 9,
        VehicleDamageReduction = 10,
        SteamLanceDamageBonus = 11,
        BuildingDamageBonus = 12,
        EnergyProductionMultiplier = 13,
        RefineryCostReduction = 14,
        BuildSpeedMultiplier = 15,
        WorkerSpeedMultiplier = 16
    }
}

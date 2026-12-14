using System;
using NUnit.Framework;
using PvpRts.Core.Sim;
using PvpRts.Core.Tech;

namespace PvpRts.Tests.EditMode.Tech
{
    [TestFixture]
    public sealed class PlayerModifiersTests
    {
        [Test]
        public void Apply_AddsMiningCargoDamageAndRangeBonuses()
        {
            var modifiers = new PlayerModifiers();

            modifiers.Apply(0, TechEffectType.MiningSpeedMultiplier, 0.5f);
            modifiers.Apply(0, TechEffectType.CargoCapacityBonus, 15f);
            modifiers.Apply(0, TechEffectType.AttackDamageBonus, 6f);
            modifiers.Apply(0, TechEffectType.AttackRangeBonus, 1f);

            Assert.AreEqual(1.5f, modifiers.GetMiningSpeedMultiplier(0));
            Assert.AreEqual(45, modifiers.GetCargoCapacity(0, 30));
            Assert.AreEqual(24, modifiers.GetAttackDamage(0, 18));
            Assert.AreEqual(2, modifiers.GetAttackRange(0, 1));
            Assert.AreEqual(1f, modifiers.GetMiningSpeedMultiplier(1));
        }

        [Test]
        public void Apply_PipeAndRefineryBonuses()
        {
            var modifiers = new PlayerModifiers();

            modifiers.Apply(0, TechEffectType.PipeCostReduction, 1f);
            modifiers.Apply(0, TechEffectType.RefinerySpeedMultiplier, 0.5f);

            Assert.AreEqual(1, modifiers.GetPipeCost(0, 2));
            Assert.AreEqual(1, modifiers.GetPipeCost(0, 1));
            Assert.AreEqual(1.5f, modifiers.GetRefinerySpeedMultiplier(0));
            Assert.AreEqual(2, modifiers.GetPipeCost(1, 2));
            Assert.AreEqual(1f, modifiers.GetRefinerySpeedMultiplier(1));
        }

        [Test]
        public void Apply_TunnelAndIndustryBonuses()
        {
            var modifiers = new PlayerModifiers();

            modifiers.Apply(0, TechEffectType.MoveSpeedMultiplier, 0.15f);
            modifiers.Apply(0, TechEffectType.WorkerSpeedMultiplier, 0.15f);
            modifiers.Apply(0, TechEffectType.SightRadiusBonus, 1f);
            modifiers.Apply(0, TechEffectType.InfantryDamageReduction, 0.2f);
            modifiers.Apply(0, TechEffectType.VehicleDamageReduction, 0.15f);
            modifiers.Apply(0, TechEffectType.SteamLanceDamageBonus, 10f);
            modifiers.Apply(0, TechEffectType.BuildingDamageBonus, 0.25f);
            modifiers.Apply(0, TechEffectType.EnergyProductionMultiplier, 0.25f);
            modifiers.Apply(0, TechEffectType.RefineryCostReduction, 0.2f);
            modifiers.Apply(0, TechEffectType.BuildSpeedMultiplier, 0.25f);

            Assert.AreEqual(1.3f, modifiers.GetMoveSpeedMultiplier(0, UnitType.Worker));
            Assert.AreEqual(1.15f, modifiers.GetMoveSpeedMultiplier(0, UnitType.Infantry));
            Assert.AreEqual(1, modifiers.GetSightRadiusBonus(0));
            Assert.AreEqual(0.8f, modifiers.GetDamageTakenMultiplier(0, UnitType.Infantry));
            Assert.AreEqual(0.85f, modifiers.GetDamageTakenMultiplier(0, UnitType.SteamTank));
            Assert.AreEqual(1f, modifiers.GetDamageTakenMultiplier(0, UnitType.Worker));
            Assert.AreEqual(10, modifiers.GetSteamLanceDamageBonus(0));
            Assert.AreEqual(1.25f, modifiers.GetBuildingDamageMultiplier(0));
            Assert.AreEqual(1.25f, modifiers.GetEnergyProductionMultiplier(0));
            Assert.AreEqual(0.8f, modifiers.GetRefineryCostMultiplier(0));
            Assert.AreEqual(1.25f, modifiers.GetBuildSpeedMultiplier(0));
        }

        [Test]
        public void Apply_InvalidValue_Throws()
        {
            var modifiers = new PlayerModifiers();
            Assert.Throws<ArgumentOutOfRangeException>(
                () => modifiers.Apply(0, TechEffectType.CargoCapacityBonus, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => modifiers.Apply(4, TechEffectType.CargoCapacityBonus, 1f));
        }
    }
}

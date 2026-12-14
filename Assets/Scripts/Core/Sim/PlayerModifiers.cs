using System;
using PvpRts.Core.Tech;

namespace PvpRts.Core.Sim
{
    /// Боевые и экономические бонусы игрока от изученных технологий.
    /// Системы читают их поверх базовых значений из определений.
    public sealed class PlayerModifiers
    {
        public const int PlayerCapacity = 4;

        private readonly float[] _miningSpeedBonus = new float[PlayerCapacity];
        private readonly int[] _cargoCapacityBonus = new int[PlayerCapacity];
        private readonly int[] _attackDamageBonus = new int[PlayerCapacity];
        private readonly int[] _attackRangeBonus = new int[PlayerCapacity];
        private readonly int[] _pipeCostReduction = new int[PlayerCapacity];
        private readonly float[] _refinerySpeedBonus = new float[PlayerCapacity];
        private readonly float[] _moveSpeedBonus = new float[PlayerCapacity];
        private readonly float[] _workerSpeedBonus = new float[PlayerCapacity];
        private readonly int[] _sightRadiusBonus = new int[PlayerCapacity];
        private readonly float[] _infantryDamageReduction = new float[PlayerCapacity];
        private readonly float[] _vehicleDamageReduction = new float[PlayerCapacity];
        private readonly int[] _steamLanceDamageBonus = new int[PlayerCapacity];
        private readonly float[] _buildingDamageBonus = new float[PlayerCapacity];
        private readonly float[] _energyProductionBonus = new float[PlayerCapacity];
        private readonly float[] _refineryCostReduction = new float[PlayerCapacity];
        private readonly float[] _buildSpeedBonus = new float[PlayerCapacity];
        private readonly int[] _steamLanceRangeBonus = new int[PlayerCapacity];
        private readonly float[] _vehicleSpeedBonus = new float[PlayerCapacity];
        private readonly float[] _refineryBuildTimeReduction = new float[PlayerCapacity];
        private readonly float[] _veinYieldBonus = new float[PlayerCapacity];
        private readonly int[] _deepSurveyRadius = new int[PlayerCapacity];
        private readonly float[] _salvageRefundBonus = new float[PlayerCapacity];
        private readonly float[] _workerRepairRate = new float[PlayerCapacity];
        private readonly int[] _signalFlareRadius = new int[PlayerCapacity];

        public float GetMiningSpeedMultiplier(int player)
        {
            ValidatePlayer(player);
            return 1f + _miningSpeedBonus[player];
        }

        public int GetCargoCapacity(int player, int baseCapacity)
        {
            ValidatePlayer(player);
            int capacity = baseCapacity + _cargoCapacityBonus[player];
            return Math.Max(0, capacity);
        }

        public int GetAttackDamage(int player, int baseDamage)
        {
            ValidatePlayer(player);
            return baseDamage + _attackDamageBonus[player];
        }

        public int GetAttackRange(int player, int baseRange)
        {
            ValidatePlayer(player);
            return baseRange + _attackRangeBonus[player];
        }

        public int GetPipeCost(int player, int baseCost)
        {
            ValidatePlayer(player);
            return Math.Max(1, baseCost - _pipeCostReduction[player]);
        }

        public float GetRefinerySpeedMultiplier(int player)
        {
            ValidatePlayer(player);
            return 1f + _refinerySpeedBonus[player];
        }

        public float GetMoveSpeedMultiplier(int player, UnitType type)
        {
            ValidatePlayer(player);
            float multiplier = 1f + _moveSpeedBonus[player];
            if (type == UnitType.Worker)
            {
                multiplier += _workerSpeedBonus[player];
            }
            else if (type == UnitType.DrillingMachine
                || type == UnitType.SteamWalker
                || type == UnitType.SteamTank
                || type == UnitType.SteamBorer
                || type == UnitType.RivetCannon)
            {
                multiplier += _vehicleSpeedBonus[player];
            }

            return multiplier;
        }

        public int GetSightRadiusBonus(int player)
        {
            ValidatePlayer(player);
            return _sightRadiusBonus[player];
        }

        public float GetDamageTakenMultiplier(int player, UnitType type)
        {
            ValidatePlayer(player);
            float reduction = 0f;
            if (type == UnitType.Infantry
                || type == UnitType.Shieldbearer
                || type == UnitType.SteamRepeater
                || type == UnitType.TunnelScout)
            {
                reduction = _infantryDamageReduction[player];
            }
            else if (type == UnitType.DrillingMachine
                || type == UnitType.SteamWalker
                || type == UnitType.SteamTank
                || type == UnitType.SteamBorer
                || type == UnitType.RivetCannon)
            {
                reduction = _vehicleDamageReduction[player];
            }

            return Math.Max(0.1f, 1f - reduction);
        }

        public int GetSteamLanceDamageBonus(int player)
        {
            ValidatePlayer(player);
            return _steamLanceDamageBonus[player];
        }

        public float GetBuildingDamageMultiplier(int player)
        {
            ValidatePlayer(player);
            return 1f + _buildingDamageBonus[player];
        }

        public float GetEnergyProductionMultiplier(int player)
        {
            ValidatePlayer(player);
            return 1f + _energyProductionBonus[player];
        }

        public float GetRefineryCostMultiplier(int player)
        {
            ValidatePlayer(player);
            return Math.Max(0.5f, 1f - _refineryCostReduction[player]);
        }

        public float GetBuildSpeedMultiplier(int player)
        {
            ValidatePlayer(player);
            return 1f + _buildSpeedBonus[player];
        }

        public int GetSteamLanceRangeBonus(int player)
        {
            ValidatePlayer(player);
            return _steamLanceRangeBonus[player];
        }

        public float GetRefineryBuildTimeMultiplier(int player)
        {
            ValidatePlayer(player);
            return Math.Max(0.5f, 1f - _refineryBuildTimeReduction[player]);
        }

        public float GetVeinYieldMultiplier(int player)
        {
            ValidatePlayer(player);
            return 1f + _veinYieldBonus[player];
        }

        public int GetDeepSurveyRadius(int player)
        {
            ValidatePlayer(player);
            return _deepSurveyRadius[player];
        }

        public float GetSalvageRefundMultiplier(int player)
        {
            ValidatePlayer(player);
            return _salvageRefundBonus[player];
        }

        public float GetWorkerRepairRate(int player)
        {
            ValidatePlayer(player);
            return _workerRepairRate[player];
        }

        public int GetSignalFlareRadius(int player)
        {
            ValidatePlayer(player);
            return _signalFlareRadius[player];
        }

        public void Apply(int player, TechEffectType type, float value)
        {
            ValidatePlayer(player);
            if (value <= 0f || float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            switch (type)
            {
                case TechEffectType.MiningSpeedMultiplier:
                    _miningSpeedBonus[player] += value;
                    break;
                case TechEffectType.CargoCapacityBonus:
                    _cargoCapacityBonus[player] += Round(value);
                    break;
                case TechEffectType.AttackDamageBonus:
                    _attackDamageBonus[player] += Round(value);
                    break;
                case TechEffectType.AttackRangeBonus:
                    _attackRangeBonus[player] += Round(value);
                    break;
                case TechEffectType.PipeCostReduction:
                    _pipeCostReduction[player] += Round(value);
                    break;
                case TechEffectType.RefinerySpeedMultiplier:
                    _refinerySpeedBonus[player] += value;
                    break;
                case TechEffectType.MoveSpeedMultiplier:
                    _moveSpeedBonus[player] += value;
                    break;
                case TechEffectType.WorkerSpeedMultiplier:
                    _workerSpeedBonus[player] += value;
                    break;
                case TechEffectType.SightRadiusBonus:
                    _sightRadiusBonus[player] += Round(value);
                    break;
                case TechEffectType.InfantryDamageReduction:
                    _infantryDamageReduction[player] += value;
                    break;
                case TechEffectType.VehicleDamageReduction:
                    _vehicleDamageReduction[player] += value;
                    break;
                case TechEffectType.SteamLanceDamageBonus:
                    _steamLanceDamageBonus[player] += Round(value);
                    break;
                case TechEffectType.BuildingDamageBonus:
                    _buildingDamageBonus[player] += value;
                    break;
                case TechEffectType.EnergyProductionMultiplier:
                    _energyProductionBonus[player] += value;
                    break;
                case TechEffectType.RefineryCostReduction:
                    _refineryCostReduction[player] += value;
                    break;
                case TechEffectType.BuildSpeedMultiplier:
                    _buildSpeedBonus[player] += value;
                    break;
                case TechEffectType.SteamLanceRangeBonus:
                    _steamLanceRangeBonus[player] += Round(value);
                    break;
                case TechEffectType.VehicleSpeedMultiplier:
                    _vehicleSpeedBonus[player] += value;
                    break;
                case TechEffectType.RefineryBuildTimeReduction:
                    _refineryBuildTimeReduction[player] += value;
                    break;
                case TechEffectType.VeinYieldMultiplier:
                    _veinYieldBonus[player] += value;
                    break;
                case TechEffectType.DeepSurveyReveal:
                    _deepSurveyRadius[player] += Round(value);
                    break;
                case TechEffectType.SalvageRefundBonus:
                    _salvageRefundBonus[player] += value;
                    break;
                case TechEffectType.WorkerRepairRate:
                    _workerRepairRate[player] += value;
                    break;
                case TechEffectType.SignalFlareRadius:
                    _signalFlareRadius[player] += Round(value);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        private static int Round(float value)
        {
            return (int)Math.Round(value);
        }

        private static void ValidatePlayer(int player)
        {
            if (player < 0 || player >= PlayerCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(player));
            }
        }
    }
}

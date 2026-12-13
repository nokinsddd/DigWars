using System;
using PvpRts.Core.Tech;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Боевые и экономические бонусы игрока от изученных технологий.
    /// Системы читают их поверх базовых значений из определений.
    /// </summary>
    public sealed class PlayerModifiers
    {
        public const int PlayerCapacity = 4;

        private readonly float[] _miningSpeedBonus = new float[PlayerCapacity];
        private readonly int[] _cargoCapacityBonus = new int[PlayerCapacity];
        private readonly int[] _attackDamageBonus = new int[PlayerCapacity];
        private readonly int[] _attackRangeBonus = new int[PlayerCapacity];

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

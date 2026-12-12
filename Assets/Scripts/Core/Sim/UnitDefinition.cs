using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Неизменяемое определение юнита. Баланс приходит из данных, а не из кода.
    /// Скорость и радиус заданы в клетках и клетках в секунду.
    /// </summary>
    public sealed class UnitDefinition
    {
        public string Id { get; }
        public UnitType Type { get; }
        public float MaxHealth { get; }
        public float MoveSpeedCellsPerSecond { get; }
        public float RadiusCells { get; }
        public int CargoCapacity { get; }
        public float DigSeconds { get; }

        public UnitDefinition(
            string id,
            UnitType type,
            float maxHealth,
            float moveSpeedCellsPerSecond,
            float radiusCells,
            int cargoCapacity = 0,
            float digSeconds = 0f)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Unit definition id must not be empty.", nameof(id));
            }

            if (type == UnitType.None)
            {
                throw new ArgumentException("Unit type must not be None.", nameof(type));
            }

            if (!IsPositiveFinite(maxHealth))
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealth));
            }

            if (!IsPositiveFinite(moveSpeedCellsPerSecond))
            {
                throw new ArgumentOutOfRangeException(nameof(moveSpeedCellsPerSecond));
            }

            if (!IsPositiveFinite(radiusCells))
            {
                throw new ArgumentOutOfRangeException(nameof(radiusCells));
            }

            if (cargoCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cargoCapacity));
            }

            if (digSeconds < 0f
                || float.IsNaN(digSeconds)
                || float.IsInfinity(digSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(digSeconds));
            }

            Id = id;
            Type = type;
            MaxHealth = maxHealth;
            MoveSpeedCellsPerSecond = moveSpeedCellsPerSecond;
            RadiusCells = radiusCells;
            CargoCapacity = cargoCapacity;
            DigSeconds = digSeconds;
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}

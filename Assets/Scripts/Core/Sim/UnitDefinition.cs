using System;

namespace PvpRts.Core.Sim
{
    /// Неизменяемое определение юнита. Баланс приходит из данных, а не из кода.
    /// Скорость и радиус заданы в клетках и клетках в секунду.
    public sealed class UnitDefinition
    {
        public string Id { get; }
        public UnitType Type { get; }
        public float MaxHealth { get; }
        public float MoveSpeedCellsPerSecond { get; }
        public float RadiusCells { get; }
        public int CargoCapacity { get; }
        public bool CanDig { get; }
        public int GoldCost { get; }
        public int MetalCost { get; }
        public float ProductionSeconds { get; }
        public float BuildPower { get; }
        public int AttackDamage { get; }
        public int AttackRangeCells { get; }
        public float AttackCooldownSeconds { get; }
        public float SightRadiusCells { get; }
        public UnitSize Size { get; }
        public int FootprintRadiusCells { get; }
        public float DigSpeedMultiplier { get; }

        public UnitDefinition(
            string id,
            UnitType type,
            float maxHealth,
            float moveSpeedCellsPerSecond,
            float radiusCells,
            int cargoCapacity = 0,
            int goldCost = 0,
            int metalCost = 0,
            float productionSeconds = 0f,
            float buildPower = 0f,
            int attackDamage = 0,
            int attackRangeCells = 0,
            float attackCooldownSeconds = 0f,
            float sightRadiusCells = 4f,
            bool canDig = false,
            UnitSize size = UnitSize.Small,
            int footprintRadiusCells = 0,
            float digSpeedMultiplier = 1f)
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

            if (goldCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(goldCost));
            }

            if (metalCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(metalCost));
            }

            if (productionSeconds < 0f
                || float.IsNaN(productionSeconds)
                || float.IsInfinity(productionSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(productionSeconds));
            }

            if (buildPower < 0f
                || float.IsNaN(buildPower)
                || float.IsInfinity(buildPower))
            {
                throw new ArgumentOutOfRangeException(nameof(buildPower));
            }

            if (attackDamage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(attackDamage));
            }

            if (attackRangeCells < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(attackRangeCells));
            }

            if (attackCooldownSeconds < 0f
                || float.IsNaN(attackCooldownSeconds)
                || float.IsInfinity(attackCooldownSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(attackCooldownSeconds));
            }

            if (attackDamage > 0
                && (attackRangeCells <= 0 || attackCooldownSeconds <= 0f))
            {
                throw new ArgumentException(
                    "Attacking units need positive range and cooldown.");
            }

            if (sightRadiusCells < 0f
                || float.IsNaN(sightRadiusCells)
                || float.IsInfinity(sightRadiusCells))
            {
                throw new ArgumentOutOfRangeException(nameof(sightRadiusCells));
            }

            if (size != UnitSize.Small
                && size != UnitSize.Large
                && size != UnitSize.Huge)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }

            if (footprintRadiusCells < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(footprintRadiusCells));
            }

            if (!IsPositiveFinite(digSpeedMultiplier))
            {
                throw new ArgumentOutOfRangeException(nameof(digSpeedMultiplier));
            }

            Id = id;
            Type = type;
            MaxHealth = maxHealth;
            MoveSpeedCellsPerSecond = moveSpeedCellsPerSecond;
            RadiusCells = radiusCells;
            CargoCapacity = cargoCapacity;
            CanDig = canDig;
            GoldCost = goldCost;
            MetalCost = metalCost;
            ProductionSeconds = productionSeconds;
            BuildPower = buildPower;
            AttackDamage = attackDamage;
            AttackRangeCells = attackRangeCells;
            AttackCooldownSeconds = attackCooldownSeconds;
            SightRadiusCells = sightRadiusCells;
            Size = size;
            FootprintRadiusCells = footprintRadiusCells;
            DigSpeedMultiplier = digSpeedMultiplier;
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}

using System;

namespace PvpRts.Core.Sim
{
    /// Неизменяемое определение здания. Числа приходят из ScriptableObject.
    public sealed class BuildingDefinition
    {
        public string Id { get; }
        public BuildingType Type { get; }
        public float MaxHealth { get; }
        public bool IsResourceDropOff { get; }
        public int BufferCapacity { get; }
        public float ConversionPerSecond { get; }
        public int GoldCost { get; }
        public int MetalCost { get; }
        public float BuildSeconds { get; }
        public int EnergyProduction { get; }
        public int EnergyConsumption { get; }
        public float SightRadiusCells { get; }
        public float AuraRadiusCells { get; }
        public float AuraRefinerySpeedBonus { get; }
        public int[] FootprintDirections { get; }
        public int FootprintCellCount
        {
            get { return 1 + FootprintDirections.Length; }
        }

        public BuildingDefinition(
            string id,
            BuildingType type,
            float maxHealth,
            bool isResourceDropOff = false,
            int bufferCapacity = 0,
            float conversionPerSecond = 0f,
            int goldCost = 0,
            int metalCost = 0,
            float buildSeconds = 0f,
            int energyProduction = 0,
            int energyConsumption = 0,
            float sightRadiusCells = 5f,
            float auraRadiusCells = 0f,
            float auraRefinerySpeedBonus = 0f,
            int[] footprintDirections = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Building definition id must not be empty.", nameof(id));
            }

            if (type == BuildingType.None)
            {
                throw new ArgumentException("Building type must not be None.", nameof(type));
            }

            if (maxHealth <= 0f || float.IsNaN(maxHealth) || float.IsInfinity(maxHealth))
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealth));
            }

            if (bufferCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bufferCapacity));
            }

            if (conversionPerSecond < 0f
                || float.IsNaN(conversionPerSecond)
                || float.IsInfinity(conversionPerSecond))
            {
                throw new ArgumentOutOfRangeException(nameof(conversionPerSecond));
            }

            if (goldCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(goldCost));
            }

            if (metalCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(metalCost));
            }

            if (buildSeconds < 0f
                || float.IsNaN(buildSeconds)
                || float.IsInfinity(buildSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(buildSeconds));
            }

            if (energyProduction < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(energyProduction));
            }

            if (energyConsumption < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(energyConsumption));
            }

            if (sightRadiusCells < 0f
                || float.IsNaN(sightRadiusCells)
                || float.IsInfinity(sightRadiusCells))
            {
                throw new ArgumentOutOfRangeException(nameof(sightRadiusCells));
            }

            if (auraRadiusCells < 0f
                || float.IsNaN(auraRadiusCells)
                || float.IsInfinity(auraRadiusCells))
            {
                throw new ArgumentOutOfRangeException(nameof(auraRadiusCells));
            }

            if (auraRefinerySpeedBonus < 0f
                || float.IsNaN(auraRefinerySpeedBonus)
                || float.IsInfinity(auraRefinerySpeedBonus))
            {
                throw new ArgumentOutOfRangeException(nameof(auraRefinerySpeedBonus));
            }

            int[] directions = CopyFootprintDirections(footprintDirections);
            Id = id;
            Type = type;
            MaxHealth = maxHealth;
            IsResourceDropOff = isResourceDropOff;
            BufferCapacity = bufferCapacity;
            ConversionPerSecond = conversionPerSecond;
            GoldCost = goldCost;
            MetalCost = metalCost;
            BuildSeconds = buildSeconds;
            EnergyProduction = energyProduction;
            EnergyConsumption = energyConsumption;
            SightRadiusCells = sightRadiusCells;
            AuraRadiusCells = auraRadiusCells;
            AuraRefinerySpeedBonus = auraRefinerySpeedBonus;
            FootprintDirections = directions;
        }

        private static int[] CopyFootprintDirections(int[] source)
        {
            if (source == null || source.Length == 0)
            {
                return new int[0];
            }

            var copy = new int[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                int direction = source[i];
                if (direction < 0
                    || direction >= PvpRts.Core.Terrain.TerrainHex.NeighborCount)
                {
                    throw new ArgumentOutOfRangeException(nameof(source));
                }

                for (int j = 0; j < i; j++)
                {
                    if (copy[j] == direction)
                    {
                        throw new ArgumentException(
                            "Building footprint directions must be unique.",
                            nameof(source));
                    }
                }

                copy[i] = direction;
            }

            return copy;
        }
    }
}

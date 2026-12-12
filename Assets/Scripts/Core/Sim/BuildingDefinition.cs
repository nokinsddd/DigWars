using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Неизменяемое определение здания. Числа приходят из ScriptableObject.
    /// </summary>
    public sealed class BuildingDefinition
    {
        public string Id { get; }
        public BuildingType Type { get; }
        public float MaxHealth { get; }
        public bool IsResourceDropOff { get; }
        public int BufferCapacity { get; }
        public float ConversionPerSecond { get; }

        public BuildingDefinition(
            string id,
            BuildingType type,
            float maxHealth,
            bool isResourceDropOff = false,
            int bufferCapacity = 0,
            float conversionPerSecond = 0f)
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

            Id = id;
            Type = type;
            MaxHealth = maxHealth;
            IsResourceDropOff = isResourceDropOff;
            BufferCapacity = bufferCapacity;
            ConversionPerSecond = conversionPerSecond;
        }
    }
}

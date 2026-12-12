using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Стабильная ссылка на сущность: индекс слота и поколение.
    /// Поколение отсекает обращения к уже удалённым сущностям.
    /// </summary>
    public readonly struct EntityId : IEquatable<EntityId>
    {
        public static readonly EntityId Invalid = new EntityId(-1, 0);

        public int Index { get; }
        public int Generation { get; }

        public bool IsValid
        {
            get { return Index >= 0 && Generation > 0; }
        }

        public EntityId(int index, int generation)
        {
            if (index < -1)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (generation < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(generation));
            }

            Index = index;
            Generation = generation;
        }

        public bool Equals(EntityId other)
        {
            return Index == other.Index && Generation == other.Generation;
        }

        public override bool Equals(object obj)
        {
            return obj is EntityId other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Index * 397) ^ Generation;
            }
        }

        public override string ToString()
        {
            return $"Entity({Index}:{Generation})";
        }

        public static bool operator ==(EntityId left, EntityId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(EntityId left, EntityId right)
        {
            return !left.Equals(right);
        }
    }
}

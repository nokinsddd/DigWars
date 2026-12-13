namespace PvpRts.Core.Tech
{
    /// Один эффект технологии. Значение интерпретируется по типу эффекта.
    public readonly struct TechEffect
    {
        public TechEffectType Type { get; }
        public float Value { get; }

        public TechEffect(TechEffectType type, float value)
        {
            Type = type;
            Value = value;
        }
    }
}

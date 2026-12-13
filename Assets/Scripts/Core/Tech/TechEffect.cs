namespace PvpRts.Core.Tech
{
    /// <summary>
    /// Один эффект технологии. Значение интерпретируется по типу эффекта.
    /// </summary>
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

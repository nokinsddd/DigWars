namespace PvpRts.Core.Economy
{
    /// <summary>
    /// Переносимые и складируемые ресурсы. Энергия — отдельный поток, не груз.
    /// </summary>
    public enum ResourceType : byte
    {
        None = 0,
        Gold = 1,
        Metal = 2
    }
}

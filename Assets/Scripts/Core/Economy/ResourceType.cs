namespace PvpRts.Core.Economy
{
    /// Переносимые и складируемые ресурсы. Энергия — отдельный поток, не груз.
    public enum ResourceType : byte
    {
        None = 0,
        Gold = 1,
        Metal = 2
    }
}

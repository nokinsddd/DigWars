namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Генератор дворфов — экономическое здание, производящее энергию.
    /// </summary>
    public sealed class DwarfGeneratorView : EconomyBuildingView
    {
        public override string DisplayName
        {
            get { return "Dwarf Generator"; }
        }

        public override string RoleLabel
        {
            get { return "Generator"; }
        }
    }
}

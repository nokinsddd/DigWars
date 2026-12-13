namespace PvpRts.Game.Terrain
{
    /// Генератор дворфов — экономическое здание, производящее энергию.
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

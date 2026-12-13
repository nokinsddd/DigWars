namespace PvpRts.Game.Terrain
{
    /// Станция переработки дворфов.
    public sealed class DwarfRefineryView : EconomyBuildingView
    {
        public override string DisplayName
        {
            get { return "Dwarf Refinery"; }
        }

        public override string RoleLabel
        {
            get { return "Refinery"; }
        }
    }
}

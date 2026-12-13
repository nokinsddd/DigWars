namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Станция переработки дворфов.
    /// </summary>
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

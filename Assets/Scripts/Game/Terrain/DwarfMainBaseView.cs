namespace PvpRts.Game.Terrain
{
    /// Главная база дворфов.
    public sealed class DwarfMainBaseView : EconomyBuildingView
    {
        public override string DisplayName
        {
            get { return "Dwarf Main Base"; }
        }

        public override string RoleLabel
        {
            get { return "Main Base"; }
        }
    }
}

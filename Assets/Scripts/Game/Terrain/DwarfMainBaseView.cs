namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Главная база дворфов.
    /// </summary>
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

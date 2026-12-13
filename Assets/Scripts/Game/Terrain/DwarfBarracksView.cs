namespace PvpRts.Game.Terrain
{
    /// Казарма дворфов — боевое здание.
    public sealed class DwarfBarracksView : CombatBuildingView
    {
        public override string DisplayName
        {
            get { return "Dwarf Barracks"; }
        }

        public override string RoleLabel
        {
            get { return "Barracks"; }
        }
    }
}

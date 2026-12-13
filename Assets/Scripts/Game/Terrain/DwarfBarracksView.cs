namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Казарма дворфов — боевое здание.
    /// </summary>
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

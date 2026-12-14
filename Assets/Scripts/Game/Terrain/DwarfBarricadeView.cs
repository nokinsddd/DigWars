namespace PvpRts.Game.Terrain
{
    /// Низкая шахтная баррикада, перекрывающая проход.
    public sealed class DwarfBarricadeView : BuildingView
    {
        public override string DisplayName
        {
            get { return "Mine Barricade"; }
        }

        public override string RoleLabel
        {
            get { return "Fortification"; }
        }
    }
}

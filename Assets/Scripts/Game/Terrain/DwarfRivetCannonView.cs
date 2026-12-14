namespace PvpRts.Game.Terrain
{
    /// Дворфская заклёпочная пушка — тяжёлое прямое орудие для тоннелей.
    public sealed class DwarfRivetCannonView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Rivet Cannon"; }
        }

        public override string RoleLabel
        {
            get { return "Siege gun"; }
        }
    }
}

namespace PvpRts.Game.Terrain
{
    /// Дворфский тоннельный разведчик с лампой и антенной.
    public sealed class DwarfTunnelScoutView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Tunnel Scout"; }
        }

        public override string RoleLabel
        {
            get { return "Recon"; }
        }
    }
}

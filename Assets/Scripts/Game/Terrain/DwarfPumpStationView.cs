namespace PvpRts.Game.Terrain
{
    /// Насосная станция: узел труб и ускорение refinery рядом.
    public sealed class DwarfPumpStationView : BuildingView
    {
        public override string DisplayName
        {
            get { return "Pump Station"; }
        }

        public override string RoleLabel
        {
            get { return "Pipeline node"; }
        }
    }
}

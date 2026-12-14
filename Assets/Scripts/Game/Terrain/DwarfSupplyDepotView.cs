namespace PvpRts.Game.Terrain
{
    /// Передовой склад снабжения для сброса руды.
    public sealed class DwarfSupplyDepotView : BuildingView
    {
        public override string DisplayName
        {
            get { return "Supply Depot"; }
        }

        public override string RoleLabel
        {
            get { return "Logistics"; }
        }
    }
}

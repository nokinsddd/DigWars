namespace PvpRts.Game.Terrain
{
    /// Ангар дворфов: производство буровых машин и техники.
    public sealed class DwarfHangarView : BuildingView
    {
        public override string DisplayName
        {
            get { return "Hangar"; }
        }

        public override string RoleLabel
        {
            get { return "Vehicle production"; }
        }
    }
}

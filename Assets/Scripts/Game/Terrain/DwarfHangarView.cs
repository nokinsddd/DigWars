namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Ангар дворфов: производство буровых машин и техники.
    /// </summary>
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

namespace PvpRts.Game.Terrain
{
    /// Научный центр дворфов: исследования и технологии.
    public sealed class DwarfScienceCenterView : BuildingView
    {
        public override string DisplayName
        {
            get { return "Science Center"; }
        }

        public override string RoleLabel
        {
            get { return "Research"; }
        }
    }
}

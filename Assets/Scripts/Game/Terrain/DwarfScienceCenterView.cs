namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Научный центр дворфов: исследования и технологии.
    /// </summary>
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

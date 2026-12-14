namespace PvpRts.Game.Terrain
{
    /// Слуховой пост: дальний обзор тоннелей.
    public sealed class DwarfListeningPostView : BuildingView
    {
        public override string DisplayName
        {
            get { return "Listening Post"; }
        }

        public override string RoleLabel
        {
            get { return "Detection"; }
        }
    }
}

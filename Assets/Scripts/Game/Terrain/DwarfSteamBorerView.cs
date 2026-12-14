namespace PvpRts.Game.Terrain
{
    /// Тяжёлый паровой проходчик для тоннелей.
    public sealed class DwarfSteamBorerView : UnitView
    {
        public override string DisplayName
        {
            get { return "Steam Borer"; }
        }

        public override string RoleLabel
        {
            get { return "Tunnel machine"; }
        }
    }
}

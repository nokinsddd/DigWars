namespace PvpRts.Game.Terrain
{
    /// Дворфский паровой шагоход — первый боевой юнит ангара.
    public sealed class SteamWalkerView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Steam Walker"; }
        }

        public override string RoleLabel
        {
            get { return "Walker"; }
        }
    }
}

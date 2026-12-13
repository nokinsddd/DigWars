namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Дворфский паровой шагоход — первый боевой юнит ангара.
    /// </summary>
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

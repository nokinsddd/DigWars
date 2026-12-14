namespace PvpRts.Game.Terrain
{
    /// Дворфский пулемётчик парового ружья — дальнобойная пехота.
    public sealed class DwarfSteamRepeaterView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Steam Repeater"; }
        }

        public override string RoleLabel
        {
            get { return "Ranged infantry"; }
        }
    }
}

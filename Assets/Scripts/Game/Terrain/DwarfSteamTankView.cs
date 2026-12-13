namespace PvpRts.Game.Terrain
{
    /// Дворфский паровой бронеход — тяжёлая техника ангара.
    public sealed class DwarfSteamTankView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Steam Ironclad"; }
        }

        public override string RoleLabel
        {
            get { return "Armored vehicle"; }
        }
    }
}

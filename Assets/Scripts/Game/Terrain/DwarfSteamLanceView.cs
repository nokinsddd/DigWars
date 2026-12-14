namespace PvpRts.Game.Terrain
{
    /// Дворфский расчёт парового копья — штурмовая пехота ближнего боя.
    /// Работает в тоннелях: не запускает снаряды в потолок, а бьёт струёй пара.
    public sealed class DwarfSteamLanceView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Steam Lance"; }
        }

        public override string RoleLabel
        {
            get { return "Pressure crew"; }
        }
    }
}

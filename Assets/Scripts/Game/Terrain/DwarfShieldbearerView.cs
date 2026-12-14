namespace PvpRts.Game.Terrain
{
    /// Тяжёлая пехота первого ряда с щитом.
    public sealed class DwarfShieldbearerView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Shieldbearer"; }
        }

        public override string RoleLabel
        {
            get { return "Heavy infantry"; }
        }
    }
}

namespace PvpRts.Game.Terrain
{
    /// Дворфский миномётный расчёт — осадная пехота с навесным огнём.
    public sealed class DwarfMortarView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Trench Mortar"; }
        }

        public override string RoleLabel
        {
            get { return "Siege crew"; }
        }
    }
}

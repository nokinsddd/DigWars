namespace PvpRts.Game.Terrain
{
    /// Дворфский пехотинец — конкретный боевой юнит MVP.
    public sealed class DwarfInfantryView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Dwarf Infantry"; }
        }

        public override string RoleLabel
        {
            get { return "Melee infantry"; }
        }
    }
}

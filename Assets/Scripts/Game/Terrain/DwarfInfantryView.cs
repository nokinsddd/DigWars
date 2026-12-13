namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Дворфский пехотинец — конкретный боевой юнит MVP.
    /// </summary>
    public sealed class DwarfInfantryView : CombatUnitView
    {
        public override string DisplayName
        {
            get { return "Dwarf Infantry"; }
        }

        public override string RoleLabel
        {
            get { return "Infantry"; }
        }
    }
}

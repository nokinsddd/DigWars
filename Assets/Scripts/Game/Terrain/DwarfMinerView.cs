namespace PvpRts.Game.Terrain
{
    /// Дворфский шахтёр — конкретный рабочий юнит MVP.
    public sealed class DwarfMinerView : WorkerUnitView
    {
        public override string DisplayName
        {
            get { return "Dwarf Miner"; }
        }

        public override string RoleLabel
        {
            get { return "Worker"; }
        }
    }
}

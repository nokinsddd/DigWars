namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Дворфский шахтёр — конкретный рабочий юнит MVP.
    /// </summary>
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

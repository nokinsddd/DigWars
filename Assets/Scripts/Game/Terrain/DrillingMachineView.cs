namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Буровая машина — рабочая техника из ангара.
    /// </summary>
    public sealed class DrillingMachineView : WorkerUnitView
    {
        public override string DisplayName
        {
            get { return "Drilling Machine"; }
        }

        public override string RoleLabel
        {
            get { return "Worker vehicle"; }
        }
    }
}

namespace PvpRts.Game.Terrain
{
    /// Буровая машина — рабочая техника из ангара.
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

using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    internal static class SimTestData
    {
        public const string WorkerId = "unit.test_worker";

        public static UnitDefinition WorkerDefinition()
        {
            return new UnitDefinition(
                WorkerId,
                UnitType.Worker,
                maxHealth: 100f,
                moveSpeedCellsPerSecond: 2f,
                radiusCells: 0.5f,
                cargoCapacity: 10);
        }

        public static UnitDefinitionCatalog WorkerCatalog()
        {
            return new UnitDefinitionCatalog(new[] { WorkerDefinition() });
        }
    }
}

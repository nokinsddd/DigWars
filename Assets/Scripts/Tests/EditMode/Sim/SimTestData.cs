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
                cargoCapacity: 10,
                digSeconds: 1.2f);
        }

        public static UnitDefinitionCatalog WorkerCatalog()
        {
            return new UnitDefinitionCatalog(new[] { WorkerDefinition() });
        }

        public static UnitState WorkerState(
            int ownerPlayer = 0,
            int cellX = 1,
            int cellY = 2,
            float health = 100f)
        {
            return new UnitState
            {
                OwnerPlayer = ownerPlayer,
                Type = UnitType.Worker,
                DefinitionIndex = 0,
                Health = health,
                MaxHealth = 100f,
                CellX = cellX,
                CellY = cellY
            };
        }
    }
}

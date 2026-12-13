using PvpRts.Core.Economy;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    internal static class SimTestData
    {
        public const string WorkerId = "unit.test_worker";
        public const string InfantryId = "unit.test_infantry";
        public const string RefineryId = "building.test_refinery";
        public const string MainBaseId = "building.test_main_base";
        public const string BarracksId = "building.test_barracks";
        public const string GeneratorId = "building.test_generator";

        public static UnitDefinition WorkerDefinition()
        {
            return new UnitDefinition(
                WorkerId,
                UnitType.Worker,
                maxHealth: 100f,
                moveSpeedCellsPerSecond: 2f,
                radiusCells: 0.5f,
                cargoCapacity: 10,
                digSeconds: 1.2f,
                goldCost: 50,
                metalCost: 0,
                productionSeconds: 6f,
                buildPower: 1f);
        }

        public static UnitDefinitionCatalog WorkerCatalog()
        {
            return new UnitDefinitionCatalog(new[] { WorkerDefinition() });
        }

        public static UnitDefinition InfantryDefinition()
        {
            return new UnitDefinition(
                InfantryId,
                UnitType.Infantry,
                maxHealth: 120f,
                moveSpeedCellsPerSecond: 2f,
                radiusCells: 0.5f,
                goldCost: 35,
                metalCost: 25,
                productionSeconds: 8f,
                attackDamage: 18,
                attackRangeCells: 1,
                attackCooldownSeconds: 1f);
        }

        public static UnitDefinitionCatalog CombatCatalog()
        {
            return new UnitDefinitionCatalog(new[]
            {
                WorkerDefinition(),
                InfantryDefinition()
            });
        }

        public static ResourceYield ResourceYield()
        {
            return new ResourceYield(10, 10);
        }

        public static BuildingDefinitionCatalog BuildingCatalog(
            int bufferCapacity = 100,
            float conversionPerSecond = 10f)
        {
            return new BuildingDefinitionCatalog(new[]
            {
                new BuildingDefinition(
                    RefineryId,
                    BuildingType.Refinery,
                    maxHealth: 100f,
                    isResourceDropOff: true,
                    bufferCapacity: bufferCapacity,
                    conversionPerSecond: conversionPerSecond,
                    energyConsumption: 10),
                new BuildingDefinition(
                    MainBaseId,
                    BuildingType.MainBase,
                    maxHealth: 2000f,
                    energyProduction: 40),
                new BuildingDefinition(
                    BarracksId,
                    BuildingType.Barracks,
                    maxHealth: 600f,
                    goldCost: 150,
                    metalCost: 75,
                    buildSeconds: 15f,
                    energyConsumption: 10),
                new BuildingDefinition(
                    GeneratorId,
                    BuildingType.Generator,
                    maxHealth: 500f,
                    goldCost: 80,
                    metalCost: 40,
                    buildSeconds: 10f,
                    energyProduction: 50)
            });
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

        public static UnitState InfantryState(
            int ownerPlayer = 0,
            int cellX = 1,
            int cellY = 2,
            float health = 120f)
        {
            return new UnitState
            {
                OwnerPlayer = ownerPlayer,
                Type = UnitType.Infantry,
                DefinitionIndex = 1,
                Health = health,
                MaxHealth = 120f,
                CellX = cellX,
                CellY = cellY
            };
        }
    }
}

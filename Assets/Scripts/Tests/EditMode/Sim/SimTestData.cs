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
        public const string ScienceCenterId = "building.test_science_center";
        public const string HangarId = "building.test_hangar";
        public const string DrillingMachineId = "unit.test_drilling_machine";
        public const string SteamWalkerId = "unit.test_steam_walker";
        public const string SteamLanceId = "unit.test_steam_lance";
        public const string SteamTankId = "unit.test_steam_tank";

        public static UnitDefinition WorkerDefinition()
        {
            return new UnitDefinition(
                WorkerId,
                UnitType.Worker,
                maxHealth: 100f,
                moveSpeedCellsPerSecond: 2f,
                radiusCells: 0.5f,
                cargoCapacity: 10,
                canDig: true,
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

        public static UnitDefinition DrillingMachineDefinition()
        {
            return new UnitDefinition(
                DrillingMachineId,
                UnitType.DrillingMachine,
                maxHealth: 250f,
                moveSpeedCellsPerSecond: 1.5f,
                radiusCells: 0.6f,
                cargoCapacity: 60,
                canDig: true,
                goldCost: 120,
                metalCost: 80,
                productionSeconds: 15f,
                buildPower: 2f,
                sightRadiusCells: 5f,
                size: UnitSize.Large);
        }

        public static UnitDefinition SteamWalkerDefinition()
        {
            return new UnitDefinition(
                SteamWalkerId,
                UnitType.SteamWalker,
                maxHealth: 600f,
                moveSpeedCellsPerSecond: 1.2f,
                radiusCells: 0.8f,
                goldCost: 220,
                metalCost: 160,
                productionSeconds: 28f,
                attackDamage: 40,
                attackRangeCells: 4,
                attackCooldownSeconds: 1.8f,
                sightRadiusCells: 7f,
                size: UnitSize.Large);
        }

        public static UnitDefinition SteamLanceDefinition()
        {
            return new UnitDefinition(
                SteamLanceId,
                UnitType.SteamLance,
                maxHealth: 100f,
                moveSpeedCellsPerSecond: 1.5f,
                radiusCells: 0.5f,
                goldCost: 60,
                metalCost: 45,
                productionSeconds: 10f,
                attackDamage: 50,
                attackRangeCells: 3,
                attackCooldownSeconds: 2.5f,
                sightRadiusCells: 6f);
        }

        public static UnitDefinition SteamTankDefinition()
        {
            return new UnitDefinition(
                SteamTankId,
                UnitType.SteamTank,
                maxHealth: 900f,
                moveSpeedCellsPerSecond: 1.1f,
                radiusCells: 0.8f,
                goldCost: 300,
                metalCost: 220,
                productionSeconds: 35f,
                attackDamage: 55,
                attackRangeCells: 4,
                attackCooldownSeconds: 2.2f,
                sightRadiusCells: 6f,
                size: UnitSize.Large);
        }

        public static UnitDefinitionCatalog FullCatalog()
        {
            return new UnitDefinitionCatalog(new[]
            {
                WorkerDefinition(),
                InfantryDefinition(),
                DrillingMachineDefinition(),
                SteamWalkerDefinition(),
                SteamLanceDefinition(),
                SteamTankDefinition()
            });
        }

        public static MiningRates MiningRates()
        {
            return new MiningRates(5f, 10f, 100f);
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
                    energyProduction: 50),
                new BuildingDefinition(
                    ScienceCenterId,
                    BuildingType.ScienceCenter,
                    maxHealth: 500f,
                    goldCost: 150,
                    metalCost: 100,
                    buildSeconds: 20f,
                    energyConsumption: 10),
                new BuildingDefinition(
                    HangarId,
                    BuildingType.Hangar,
                    maxHealth: 700f,
                    goldCost: 200,
                    metalCost: 100,
                    buildSeconds: 25f,
                    energyConsumption: 10)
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

        public static UnitState SteamWalkerState(
            int ownerPlayer = 0,
            int cellX = 1,
            int cellY = 2,
            float health = 600f)
        {
            return new UnitState
            {
                OwnerPlayer = ownerPlayer,
                Type = UnitType.SteamWalker,
                DefinitionIndex = 1,
                Health = health,
                MaxHealth = 600f,
                CellX = cellX,
                CellY = cellY
            };
        }
    }
}

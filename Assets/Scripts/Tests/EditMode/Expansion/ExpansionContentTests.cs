using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Tech;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;
using PvpRts.Tests.EditMode.Sim;

namespace PvpRts.Tests.EditMode.Expansion
{
    [TestFixture]
    public sealed class ExpansionContentTests
    {
        [Test]
        public void Modifiers_ApplyExpansionEffects()
        {
            var modifiers = new PlayerModifiers();
            modifiers.Apply(0, TechEffectType.SteamLanceRangeBonus, 1f);
            modifiers.Apply(0, TechEffectType.VehicleSpeedMultiplier, 0.1f);
            modifiers.Apply(0, TechEffectType.RefineryBuildTimeReduction, 0.25f);
            modifiers.Apply(0, TechEffectType.VeinYieldMultiplier, 0.15f);
            modifiers.Apply(0, TechEffectType.DeepSurveyReveal, 16f);
            modifiers.Apply(0, TechEffectType.SalvageRefundBonus, 0.25f);
            modifiers.Apply(0, TechEffectType.WorkerRepairRate, 25f);
            modifiers.Apply(0, TechEffectType.SignalFlareRadius, 8f);
            modifiers.Apply(0, TechEffectType.InfantryDamageReduction, 0.2f);

            Assert.AreEqual(1, modifiers.GetSteamLanceRangeBonus(0));
            Assert.AreEqual(1.1f, modifiers.GetMoveSpeedMultiplier(0, UnitType.SteamTank));
            Assert.AreEqual(1f, modifiers.GetMoveSpeedMultiplier(0, UnitType.Worker));
            Assert.AreEqual(0.75f, modifiers.GetRefineryBuildTimeMultiplier(0));
            Assert.AreEqual(1.15f, modifiers.GetVeinYieldMultiplier(0));
            Assert.AreEqual(16, modifiers.GetDeepSurveyRadius(0));
            Assert.AreEqual(0.25f, modifiers.GetSalvageRefundMultiplier(0));
            Assert.AreEqual(25f, modifiers.GetWorkerRepairRate(0));
            Assert.AreEqual(8, modifiers.GetSignalFlareRadius(0));
            Assert.AreEqual(0.8f, modifiers.GetDamageTakenMultiplier(0, UnitType.Shieldbearer));
        }

        [Test]
        public void Fog_MarkExplored_RevealsCellOnce()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var fog = new FogOfWar(grid);

            Assert.IsTrue(fog.MarkExplored(0, 2, 3));
            Assert.AreEqual(FogState.Explored, fog.GetState(0, 2, 3));
            int version = fog.GetChunkVersion(0, 0, 0);
            Assert.IsFalse(fog.MarkExplored(0, 2, 3));
            Assert.AreEqual(version, fog.GetChunkVersion(0, 0, 0));
            Assert.AreEqual(FogState.Unexplored, fog.GetState(1, 2, 3));
        }

        [Test]
        public void TerrainDig_OreSorter_AddsBonusYield()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            world.Modifiers.Apply(0, TechEffectType.VeinYieldMultiplier, 0.15f);
            world.Modifiers.Apply(0, TechEffectType.CargoCapacityBonus, 40f);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);
            var system = new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());

            for (int i = 0; i < 80; i++)
            {
                system.Tick(world);
            }

            UnitState worker = world.GetUnitRef(id);
            Assert.AreEqual(730, grid.GetCellHealth(3, 2));
            Assert.AreEqual(23, worker.CargoAmount);
            Assert.AreEqual(ResourceType.Gold, worker.CargoType);
        }

        [Test]
        public void TerrainGrid_CollapseEmptyCell_TurnsIntoEarth()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);

            Assert.IsTrue(grid.TryCollapseToEarth(2, 2));
            Assert.AreEqual(TerrainCellType.Earth, grid.GetCell(2, 2));
            Assert.AreEqual(300, grid.GetCellHealth(2, 2));
            Assert.IsFalse(grid.TryCollapseToEarth(2, 2));
        }

        [Test]
        public void Combat_SalvageCrews_RefundsDestroyedBuildingCost()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var unitCatalog = SimTestData.FullCatalog();
            var buildingCatalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildingCatalog);
            EntityId barracks = factory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                1,
                3,
                2,
                isConstructed: true);
            world.GetBuildingRef(barracks).Health = 10f;
            world.Modifiers.Apply(0, TechEffectType.SalvageRefundBonus, 0.25f);
            EntityId attacker = world.CreateUnit(
                SimTestData.InfantryState(cellX: 2, cellY: 2));
            world.GetUnitRef(attacker).Order = new UnitOrder(
                UnitOrderType.Attack,
                3,
                2,
                default,
                barracks);
            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                unitCatalog,
                buildings: buildingCatalog);

            for (int i = 0; i < 80; i++)
            {
                system.Tick(world);
            }

            Assert.IsFalse(world.IsAlive(barracks));
            Assert.AreEqual(38, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(19, world.GetResource(0, ResourceType.Metal));
        }

        [Test]
        public void Refinery_SupplyDepot_ConvertsWithoutPipeConnection()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            world.InitializePipes(grid);
            var catalog = new BuildingDefinitionCatalog(new[]
            {
                new BuildingDefinition(
                    "building.test_supply_depot",
                    BuildingType.SupplyDepot,
                    maxHealth: 400f,
                    isResourceDropOff: true,
                    bufferCapacity: 50,
                    conversionPerSecond: 20f)
            });
            var factory = new BuildingFactory(catalog);
            EntityId depot = factory.CreateBuilding(
                world,
                "building.test_supply_depot",
                0,
                4,
                2);
            world.GetBuildingRef(depot).BufferGold = 10;

            var system = new RefineryConversionSystem(catalog);
            system.Tick(world);

            Assert.AreEqual(1, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(9, world.GetBuildingRef(depot).BufferGold);
        }

        [Test]
        public void Refinery_PumpStationAura_IncreasesConversion()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            var catalog = new BuildingDefinitionCatalog(new[]
            {
                new BuildingDefinition(
                    "building.test_refinery",
                    BuildingType.Refinery,
                    maxHealth: 800f,
                    isResourceDropOff: true,
                    bufferCapacity: 100,
                    conversionPerSecond: 20f),
                new BuildingDefinition(
                    "building.test_pump",
                    BuildingType.PumpStation,
                    maxHealth: 450f,
                    goldCost: 80,
                    metalCost: 50,
                    buildSeconds: 15f,
                    auraRadiusCells: 3f,
                    auraRefinerySpeedBonus: 0.25f)
            });
            var factory = new BuildingFactory(catalog);
            EntityId refinery = factory.CreateBuilding(
                world,
                "building.test_refinery",
                0,
                4,
                2);
            factory.CreateBuilding(world, "building.test_pump", 0, 5, 2);
            world.GetBuildingRef(refinery).BufferGold = 100;

            var system = new RefineryConversionSystem(catalog);
            for (int i = 0; i < 10; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(12, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(88, world.GetBuildingRef(refinery).BufferGold);
        }

        [Test]
        public void WorkerRepair_WithTech_HealsAdjacentBuilding()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            var buildingCatalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildingCatalog);
            EntityId barracks = factory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                0,
                4,
                2,
                isConstructed: true);
            ref BuildingState building = ref world.GetBuildingRef(barracks);
            building.Health = 500f;
            world.CreateUnit(SimTestData.WorkerState(cellX: 3, cellY: 2));
            world.Modifiers.Apply(0, TechEffectType.WorkerRepairRate, 25f);
            var system = new WorkerRepairSystem(SimTestData.WorkerCatalog());

            for (int i = 0; i < 20; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(525f, world.GetBuildingRef(barracks).Health, 0.01f);
        }

        [Test]
        public void SignalFlare_RevealsAreaThenExpires()
        {
            var grid = new TerrainGrid(24, 24, 4f, 8);
            var world = new World(8, 8);
            var units = SimTestData.WorkerCatalog();
            var fog = new FogOfWar(grid);
            var system = new VisionSystem(
                grid,
                fog,
                units,
                SimTestData.BuildingCatalog());
            world.CreateUnit(SimTestData.WorkerState(cellX: 5, cellY: 5));

            Assert.IsTrue(system.TryLaunchFlare(
                world,
                0,
                12,
                5,
                3f,
                1f,
                25f));
            Assert.Greater(system.GetFlareCooldownRemaining(0), 0f);
            Assert.IsFalse(system.TryLaunchFlare(world, 0, 5, 12, 3f, 1f, 25f));

            system.Tick(world);
            Assert.IsTrue(fog.IsVisible(0, 12, 5));

            for (int i = 0; i < 25; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(FogState.Explored, fog.GetState(0, 12, 5));
            Assert.AreEqual(0, system.ActiveFlareCount);
        }

        [Test]
        public void Research_DeepSurvey_RevealsVeinNearExploredTunnel()
        {
            var grid = new TerrainGrid(32, 32, 4f, 8);
            grid.SetCell(20, 5, TerrainCellType.GoldVein);
            grid.SetCell(30, 5, TerrainCellType.MetalVein);
            var fog = new FogOfWar(grid);
            fog.MarkExplored(0, 16, 5);
            var world = new World(16, 8);
            var buildings = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildings);
            factory.CreateBuilding(
                world,
                SimTestData.ScienceCenterId,
                0,
                2,
                2,
                isConstructed: true);
            var techs = new TechCatalog(new[]
            {
                new TechDefinition(
                    "tech.deep_survey",
                    "Deep Survey",
                    "",
                    TechBranch.Drilling,
                    0,
                    0,
                    0.1f,
                    new int[0],
                    new[] { new TechEffect(TechEffectType.DeepSurveyReveal, 4f) })
            });
            var system = new ResearchSystem(techs, buildings);
            system.SetSurveyMap(grid, fog);

            Assert.IsTrue(system.TryStartResearch(world, 0, 0));
            system.Tick(world);
            system.Tick(world);

            Assert.IsTrue(system.IsResearched(0, 0));
            Assert.IsTrue(fog.IsExplored(0, 20, 5));
            Assert.IsFalse(fog.IsExplored(0, 30, 5));
        }

        [Test]
        public void BuildingFootprint_Directions_BlockAllFootprintCells()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            world.InitializeOccupancy(grid);
            var mainBase = new BuildingDefinition(
                "building.test_base",
                BuildingType.MainBase,
                maxHealth: 2000f,
                footprintDirections: new[] { 0, 1, 2, 3, 4, 5 });
            var barracks = new BuildingDefinition(
                "building.test_barracks",
                BuildingType.Barracks,
                maxHealth: 600f,
                footprintDirections: new[] { 0, 1 });
            var hangar = new BuildingDefinition(
                "building.test_hangar",
                BuildingType.Hangar,
                maxHealth: 700f,
                footprintDirections: new[] { 0, 1, 2 });

            Assert.AreEqual(7, BuildingFootprint.GetCellCount(mainBase));
            Assert.AreEqual(3, BuildingFootprint.GetCellCount(barracks));
            Assert.AreEqual(4, BuildingFootprint.GetCellCount(hangar));

            var catalog = new BuildingDefinitionCatalog(new[]
            {
                mainBase,
                barracks,
                hangar
            });
            var factory = new BuildingFactory(catalog);
            factory.CreateBuilding(
                world,
                "building.test_base",
                0,
                8,
                8,
                isConstructed: true);
            world.Occupancy.Rebuild(
                world,
                SimTestData.WorkerCatalog(),
                catalog);

            bool[] blocked = world.Occupancy.GetBlockedMask(UnitSize.Small);
            for (int i = 0; i < BuildingFootprint.GetCellCount(mainBase); i++)
            {
                BuildingFootprint.GetCell(
                    mainBase,
                    8,
                    8,
                    i,
                    out int x,
                    out int y);
                Assert.IsTrue(blocked[grid.IndexOf(x, y)]);
            }

            BuildingFootprint.GetCell(mainBase, 8, 8, 1, out int nx, out int ny);
            Assert.IsFalse(blocked[grid.IndexOf(nx + 2, ny)]);
        }

        [Test]
        public void Construction_MultiCellFootprint_RejectsOverlap()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var barracks = new BuildingDefinition(
                "building.test_barracks",
                BuildingType.Barracks,
                maxHealth: 600f,
                goldCost: 10,
                metalCost: 10,
                buildSeconds: 1f,
                footprintDirections: new[] { 0, 1 });
            var catalog = new BuildingDefinitionCatalog(new[] { barracks });
            var factory = new BuildingFactory(catalog);
            var construction = new ConstructionSystem(grid, catalog, factory);
            world.AddResource(0, ResourceType.Gold, 100);
            world.AddResource(0, ResourceType.Metal, 100);

            Assert.IsTrue(construction.TryPlaceBuilding(
                world,
                "building.test_barracks",
                0,
                5,
                5,
                out EntityId first));
            Assert.IsFalse(construction.CanPlaceBuilding(
                world,
                "building.test_barracks",
                0,
                5,
                5));
            BuildingFootprint.GetCell(barracks, 5, 5, 1, out int secondX, out int secondY);
            Assert.IsFalse(construction.CanPlaceBuilding(
                world,
                "building.test_barracks",
                0,
                secondX,
                secondY));
            Assert.IsTrue(construction.TryPlaceBuilding(
                world,
                "building.test_barracks",
                0,
                11,
                11,
                out EntityId secondPlacement));
            Assert.AreNotEqual(first, secondPlacement);
        }

        [Test]
        public void Production_RepeaterCannonAndScout_AreProduced()
        {
            var grid = new TerrainGrid(20, 20, 4f, 8);
            var world = new World(16, 16);
            var repeater = new UnitDefinition(
                "unit.test_steam_repeater",
                UnitType.SteamRepeater,
                maxHealth: 95f,
                moveSpeedCellsPerSecond: 2.3f,
                radiusCells: 0.45f,
                goldCost: 55,
                metalCost: 35,
                productionSeconds: 1f,
                attackDamage: 11,
                attackRangeCells: 4,
                attackCooldownSeconds: 0.55f);
            var cannon = new UnitDefinition(
                "unit.test_rivet_cannon",
                UnitType.RivetCannon,
                maxHealth: 500f,
                moveSpeedCellsPerSecond: 0.9f,
                radiusCells: 0.9f,
                goldCost: 260,
                metalCost: 200,
                productionSeconds: 1f,
                attackDamage: 85,
                attackRangeCells: 5,
                attackCooldownSeconds: 3.2f,
                size: UnitSize.Large);
            var scout = new UnitDefinition(
                "unit.test_tunnel_scout",
                UnitType.TunnelScout,
                maxHealth: 75f,
                moveSpeedCellsPerSecond: 3.2f,
                radiusCells: 0.45f,
                goldCost: 40,
                metalCost: 20,
                productionSeconds: 1f,
                attackDamage: 12,
                attackRangeCells: 2,
                attackCooldownSeconds: 0.9f,
                sightRadiusCells: 9f);
            var units = new UnitDefinitionCatalog(new[]
            {
                SimTestData.WorkerDefinition(),
                repeater,
                cannon,
                scout
            });
            var unitFactory = new UnitFactory(units);
            var buildings = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildings);
            EntityId barracks = buildingFactory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                0,
                4,
                4,
                isConstructed: true);
            EntityId secondBarracks = buildingFactory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                0,
                6,
                2,
                isConstructed: true);
            EntityId hangar = buildingFactory.CreateBuilding(
                world,
                SimTestData.HangarId,
                0,
                10,
                4,
                isConstructed: true);
            world.AddResource(0, ResourceType.Gold, 1000);
            world.AddResource(0, ResourceType.Metal, 1000);
            var system = new ProductionSystem(grid, units, unitFactory, unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                barracks,
                0,
                "unit.test_steam_repeater"));
            Assert.IsTrue(system.TryQueueUnit(
                world,
                secondBarracks,
                0,
                "unit.test_tunnel_scout"));
            Assert.IsTrue(system.TryQueueUnit(
                world,
                hangar,
                0,
                "unit.test_rivet_cannon"));
            for (int i = 0; i < 60; i++)
            {
                system.Tick(world);
            }

            bool hasRepeater = false;
            bool hasScout = false;
            bool hasCannon = false;
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitType type = world.GetUnitAt(i).Type;
                hasRepeater |= type == UnitType.SteamRepeater;
                hasScout |= type == UnitType.TunnelScout;
                hasCannon |= type == UnitType.RivetCannon;
            }

            Assert.IsTrue(hasRepeater);
            Assert.IsTrue(hasScout);
            Assert.IsTrue(hasCannon);
        }

        [Test]
        public void Production_ShieldbearerAndSteamBorer_AreProduced()
        {
            var grid = new TerrainGrid(20, 20, 4f, 8);
            var world = new World(16, 16);
            var shieldbearer = new UnitDefinition(
                "unit.test_shieldbearer",
                UnitType.Shieldbearer,
                maxHealth: 260f,
                moveSpeedCellsPerSecond: 1.8f,
                radiusCells: 0.6f,
                goldCost: 75,
                metalCost: 60,
                productionSeconds: 1f,
                attackDamage: 16,
                attackRangeCells: 1,
                attackCooldownSeconds: 1.4f,
                size: UnitSize.Large);
            var borer = new UnitDefinition(
                "unit.test_steam_borer",
                UnitType.SteamBorer,
                maxHealth: 450f,
                moveSpeedCellsPerSecond: 1f,
                radiusCells: 1f,
                cargoCapacity: 120,
                goldCost: 180,
                metalCost: 140,
                productionSeconds: 1f,
                buildPower: 3f,
                canDig: true,
                size: UnitSize.Large,
                digSpeedMultiplier: 2f);
            var units = new UnitDefinitionCatalog(new[]
            {
                SimTestData.WorkerDefinition(),
                shieldbearer,
                borer
            });
            var unitFactory = new UnitFactory(units);
            var buildings = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildings);
            EntityId barracks = buildingFactory.CreateBuilding(
                world,
                SimTestData.BarracksId,
                0,
                4,
                4,
                isConstructed: true);
            EntityId hangar = buildingFactory.CreateBuilding(
                world,
                SimTestData.HangarId,
                0,
                10,
                4,
                isConstructed: true);
            world.AddResource(0, ResourceType.Gold, 500);
            world.AddResource(0, ResourceType.Metal, 500);
            var system = new ProductionSystem(grid, units, unitFactory, unitCap: 10);

            Assert.IsTrue(system.TryQueueUnit(
                world,
                barracks,
                0,
                "unit.test_shieldbearer"));
            Assert.IsTrue(system.TryQueueUnit(
                world,
                hangar,
                0,
                "unit.test_steam_borer"));
            for (int i = 0; i < 40; i++)
            {
                system.Tick(world);
            }

            bool hasShieldbearer = false;
            bool hasBorer = false;
            for (int i = 0; i < world.UnitCount; i++)
            {
                hasShieldbearer |= world.GetUnitAt(i).Type == UnitType.Shieldbearer;
                hasBorer |= world.GetUnitAt(i).Type == UnitType.SteamBorer;
            }

            Assert.IsTrue(hasShieldbearer);
            Assert.IsTrue(hasBorer);
        }
    }
}

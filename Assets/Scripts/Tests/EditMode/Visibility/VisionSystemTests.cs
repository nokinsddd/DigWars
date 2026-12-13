using NUnit.Framework;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;
using PvpRts.Tests.EditMode.Sim;

namespace PvpRts.Tests.EditMode.Visibility
{
    [TestFixture]
    public sealed class VisionSystemTests
    {
        [Test]
        public void Tick_WorkerRevealsCellsWithinRadius()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var units = UnitCatalog(sightRadiusCells: 2f);
            var fog = new FogOfWar(grid);
            var system = new VisionSystem(grid, fog, units, EmptyBuildingCatalog());
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 5, cellY: 5));

            system.Tick(world);

            Assert.IsTrue(fog.IsVisible(0, 5, 5));
            Assert.IsTrue(fog.IsVisible(0, 7, 5));
            Assert.IsTrue(fog.IsVisible(0, 5, 7));
            Assert.IsFalse(fog.IsVisible(0, 8, 5));
            Assert.AreEqual(FogState.Visible, fog.GetState(0, 5, 5));
            Assert.IsTrue(world.IsAlive(id));
        }

        [Test]
        public void Tick_SamePosition_DoesNotChangeFogVersion()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var units = UnitCatalog(sightRadiusCells: 2f);
            var fog = new FogOfWar(grid);
            var system = new VisionSystem(grid, fog, units, EmptyBuildingCatalog());
            world.CreateUnit(SimTestData.WorkerState(cellX: 5, cellY: 5));

            system.Tick(world);
            int version = fog.GetChunkVersion(0, 0, 0);

            system.Tick(world);

            Assert.AreEqual(version, fog.GetChunkVersion(0, 0, 0));
        }

        [Test]
        public void Tick_UnitMoves_OldCellsBecomeExplored()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var units = UnitCatalog(sightRadiusCells: 2f);
            var fog = new FogOfWar(grid);
            var system = new VisionSystem(grid, fog, units, EmptyBuildingCatalog());
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 5, cellY: 5));

            system.Tick(world);

            world.GetUnitRef(id).CellX = 10;
            world.GetUnitRef(id).CellY = 5;
            system.Tick(world);

            Assert.AreEqual(FogState.Explored, fog.GetState(0, 5, 5));
            Assert.AreEqual(FogState.Visible, fog.GetState(0, 10, 5));
            Assert.IsFalse(fog.IsVisible(0, 5, 5));
        }

        [Test]
        public void Tick_EnemyInsideVision_IsVisibleAndOutside_IsHidden()
        {
            var grid = new TerrainGrid(20, 20, 4f, 8);
            var world = new World(16, 8);
            var units = UnitCatalog(sightRadiusCells: 2f);
            var fog = new FogOfWar(grid);
            var system = new VisionSystem(grid, fog, units, EmptyBuildingCatalog());
            world.CreateUnit(SimTestData.WorkerState(
                ownerPlayer: 0,
                cellX: 5,
                cellY: 5));
            EntityId enemy = world.CreateUnit(SimTestData.WorkerState(
                ownerPlayer: 1,
                cellX: 12,
                cellY: 5));

            system.Tick(world);

            Assert.IsFalse(fog.IsVisible(0, 12, 5));

            world.GetUnitRef(enemy).CellX = 6;
            system.Tick(world);

            Assert.IsTrue(fog.IsVisible(0, 6, 5));
        }

        [Test]
        public void Tick_PlayerVisionIsIndependent()
        {
            var grid = new TerrainGrid(20, 20, 4f, 8);
            var world = new World(16, 8);
            var units = UnitCatalog(sightRadiusCells: 2f);
            var fog = new FogOfWar(grid);
            var system = new VisionSystem(grid, fog, units, EmptyBuildingCatalog());
            world.CreateUnit(SimTestData.WorkerState(
                ownerPlayer: 0,
                cellX: 5,
                cellY: 5));
            world.CreateUnit(SimTestData.WorkerState(
                ownerPlayer: 1,
                cellX: 12,
                cellY: 12));

            system.Tick(world);

            Assert.IsTrue(fog.IsVisible(0, 5, 5));
            Assert.IsFalse(fog.IsExplored(0, 12, 12));
            Assert.IsTrue(fog.IsVisible(1, 12, 12));
            Assert.IsFalse(fog.IsExplored(1, 5, 5));
        }

        [Test]
        public void Tick_BuildingRevealsSightRadius()
        {
            var grid = new TerrainGrid(20, 20, 4f, 8);
            var world = new World(16, 8);
            var buildings = BuildingCatalog(sightRadiusCells: 3f);
            var factory = new BuildingFactory(buildings);
            var fog = new FogOfWar(grid);
            var system = new VisionSystem(
                grid,
                fog,
                UnitCatalog(sightRadiusCells: 2f),
                buildings);

            factory.CreateBuilding(
                world,
                "building.test_watchtower",
                0,
                6,
                6);

            system.Tick(world);

            Assert.IsTrue(fog.IsVisible(0, 6, 6));
            Assert.IsTrue(fog.IsVisible(0, 9, 6));
            Assert.IsFalse(fog.IsVisible(0, 10, 6));
        }

        [Test]
        public void Tick_DestroyedUnitNoLongerGrantsVision()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 8);
            var units = UnitCatalog(sightRadiusCells: 2f);
            var fog = new FogOfWar(grid);
            var system = new VisionSystem(grid, fog, units, EmptyBuildingCatalog());
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 5, cellY: 5));

            system.Tick(world);
            world.DestroyEntity(id);
            system.Tick(world);

            Assert.AreEqual(FogState.Explored, fog.GetState(0, 5, 5));
            Assert.IsFalse(fog.IsVisible(0, 5, 5));
        }

        private static UnitDefinitionCatalog UnitCatalog(float sightRadiusCells)
        {
            return new UnitDefinitionCatalog(new[]
            {
                new UnitDefinition(
                    "unit.test_scout",
                    UnitType.Worker,
                    maxHealth: 100f,
                    moveSpeedCellsPerSecond: 2f,
                    radiusCells: 0.5f,
                    sightRadiusCells: sightRadiusCells)
            });
        }

        private static BuildingDefinitionCatalog EmptyBuildingCatalog()
        {
            return new BuildingDefinitionCatalog(new BuildingDefinition[0]);
        }

        private static BuildingDefinitionCatalog BuildingCatalog(float sightRadiusCells)
        {
            return new BuildingDefinitionCatalog(new[]
            {
                new BuildingDefinition(
                    "building.test_watchtower",
                    BuildingType.MainBase,
                    maxHealth: 1000f,
                    sightRadiusCells: sightRadiusCells)
            });
        }
    }
}

using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;
using PvpRts.Tests.EditMode.Sim;

namespace PvpRts.Tests.EditMode.Economy
{
    [TestFixture]
    public sealed class EconomyLoopTests
    {
        [Test]
        public void DigHaulConvert_ConservesGold()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            grid.SetCellHealth(3, 2, 4);
            grid.SetCell(3, 3, TerrainCellType.GoldVein);
            grid.SetCellHealth(3, 3, 3);
            grid.SetCell(2, 3, TerrainCellType.GoldVein);
            grid.SetCellHealth(2, 3, 3);

            var world = new World(16, 16);
            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));

            var buildingCatalog = SimTestData.BuildingCatalog(
                bufferCapacity: 100,
                conversionPerSecond: 20f);
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId refinery = buildingFactory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                5,
                2);

            var unitCatalog = SimTestData.WorkerCatalog();
            var miningRates = SimTestData.MiningRates();
            var pathfinder = new TerrainPathfinder(grid);
            var planner = new TerrainDigPlanner(grid, pathfinder);
            var designation = new DigDesignationSystem(
                grid,
                planner,
                unitCatalog,
                miningRates);
            var movement = new WorkerMovementSystem(
                grid,
                pathfinder,
                unitCatalog);
            var digging = new TerrainDigSystem(
                grid,
                planner,
                unitCatalog,
                miningRates);
            var hauling = new WorkerHaulSystem(
                grid,
                pathfinder,
                buildingCatalog,
                unitCatalog,
                designation);
            var conversion = new RefineryConversionSystem(buildingCatalog);

            designation.DesignateArea(0, 2, 2, 3, 3);

            for (int i = 0; i < 800; i++)
            {
                designation.Tick(world);
                movement.Tick(world);
                digging.Tick(world);
                hauling.Tick(world);
                conversion.Tick(world);
            }

            int balance = world.GetResource(0, ResourceType.Gold);
            int buffer = world.GetBuildingRef(refinery).BufferGold;
            int cargo = world.GetUnitRef(worker).CargoAmount;

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 3));
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(2, 3));
            Assert.AreEqual(0, designation.DesignationCount);
            Assert.AreEqual(10, balance + buffer + cargo);
        }
    }
}

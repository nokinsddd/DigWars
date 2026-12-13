using NUnit.Framework;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class UnitOccupancyTests
    {
        [Test]
        public void SmallUnits_ShareCellUpToThree()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var world = new World(8, 8);
            var catalog = CreateCatalog();
            world.InitializeOccupancy(grid);

            for (int i = 0; i < UnitOccupancy.SmallUnitsPerCell; i++)
            {
                world.CreateUnit(CreateState(0, 2, 2));
            }

            world.Occupancy.Rebuild(world, catalog);

            Assert.AreEqual(3, world.Occupancy.GetSmallCount(2, 2));
            Assert.IsFalse(world.Occupancy.CanOccupy(
                catalog.Get(0),
                2,
                2));
            Assert.IsFalse(world.Occupancy.CanOccupy(
                catalog.Get(1),
                2,
                2));
            Assert.IsTrue(world.Occupancy.GetBlockedMask(UnitSize.Small)[grid.IndexOf(2, 2)]);
            Assert.IsTrue(world.Occupancy.GetBlockedMask(UnitSize.Large)[grid.IndexOf(2, 2)]);
        }

        [Test]
        public void LargeUnit_BlocksCellForEveryone()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var world = new World(8, 8);
            var catalog = CreateCatalog();
            world.InitializeOccupancy(grid);
            world.CreateUnit(CreateState(1, 3, 3));
            world.Occupancy.Rebuild(world, catalog);

            Assert.IsFalse(world.Occupancy.CanOccupy(catalog.Get(0), 3, 3));
            Assert.IsFalse(world.Occupancy.CanOccupy(catalog.Get(1), 3, 3));
        }

        [Test]
        public void HugeUnit_OccupiesFootprintCells()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var world = new World(8, 8);
            var catalog = CreateCatalog();
            world.InitializeOccupancy(grid);
            world.CreateUnit(CreateState(2, 4, 4));
            world.Occupancy.Rebuild(world, catalog);

            Assert.AreEqual(1, world.Occupancy.GetLargeCount(4, 4));
            Assert.AreEqual(1, world.Occupancy.GetLargeCount(5, 4));
            Assert.IsFalse(world.Occupancy.CanOccupy(catalog.Get(0), 5, 4));
            Assert.IsTrue(world.Occupancy.CanOccupy(catalog.Get(0), 6, 4));
        }

        [Test]
        public void Building_BlocksCellAndNearestFreeCell()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var world = new World(8, 8);
            var catalog = CreateCatalog();
            world.InitializeOccupancy(grid);
            var factory = new BuildingFactory(SimTestData.BuildingCatalog());
            factory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                0,
                2,
                2);

            world.Occupancy.Rebuild(world, catalog);

            Assert.IsFalse(world.Occupancy.CanOccupy(catalog.Get(0), 2, 2));
            Assert.IsTrue(world.Occupancy.GetBlockedMask(UnitSize.Small)[grid.IndexOf(2, 2)]);
            Assert.IsTrue(world.Occupancy.FindNearestFreeCell(
                catalog.Get(0),
                2,
                2,
                4,
                out int x,
                out int y));
            Assert.IsFalse(x == 2 && y == 2);
        }

        [Test]
        public void FindNearestFreeCell_SkipsFullCell()
        {
            var grid = new TerrainGrid(8, 8, 4f, 4);
            var world = new World(8, 8);
            var catalog = CreateCatalog();
            world.InitializeOccupancy(grid);
            world.CreateUnit(CreateState(1, 2, 2));
            world.Occupancy.Rebuild(world, catalog);

            Assert.IsTrue(world.Occupancy.FindNearestFreeCell(
                catalog.Get(1),
                2,
                2,
                3,
                out int x,
                out int y));
            Assert.AreNotEqual(2, x);
            Assert.AreNotEqual(2, y);
        }

        private static UnitDefinitionCatalog CreateCatalog()
        {
            return new UnitDefinitionCatalog(new[]
            {
                new UnitDefinition(
                    "unit.small",
                    UnitType.Worker,
                    100f,
                    2f,
                    0.5f),
                new UnitDefinition(
                    "unit.large",
                    UnitType.DrillingMachine,
                    200f,
                    1.5f,
                    0.8f,
                    size: UnitSize.Large),
                new UnitDefinition(
                    "unit.huge",
                    UnitType.SteamWalker,
                    600f,
                    1f,
                    1.2f,
                    size: UnitSize.Huge,
                    footprintRadiusCells: 1)
            });
        }

        private static UnitState CreateState(int definitionIndex, int x, int y)
        {
            return new UnitState
            {
                OwnerPlayer = 0,
                Type = definitionIndex == 1
                    ? UnitType.DrillingMachine
                    : definitionIndex == 2
                        ? UnitType.SteamWalker
                        : UnitType.Worker,
                DefinitionIndex = definitionIndex,
                Health = 100f,
                MaxHealth = 100f,
                CellX = x,
                CellY = y
            };
        }
    }
}

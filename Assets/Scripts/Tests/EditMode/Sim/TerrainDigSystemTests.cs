using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class TerrainDigSystemTests
    {
        [Test]
        public void Tick_DigAdjacentEarth_TakesThreeSeconds()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 40; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(300 - 200, grid.GetCellHealth(3, 2));
            Assert.AreEqual(TerrainCellType.Earth, grid.GetCell(3, 2));

            for (int i = 0; i < 30; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(0, grid.GetCellHealth(3, 2));
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_DigGoldVein_ExtractsFivePerSecond()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 20; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(745, grid.GetCellHealth(3, 2));
            Assert.AreEqual(ResourceType.Gold, unit.CargoType);
            Assert.AreEqual(5, unit.CargoAmount);

            for (int i = 0; i < 20; i++)
            {
                system.Tick(world);
            }

            unit = world.GetUnitRef(id);
            Assert.AreEqual(TerrainCellType.GoldVein, grid.GetCell(3, 2));
            Assert.AreEqual(740, grid.GetCellHealth(3, 2));
            Assert.AreEqual(10, unit.CargoAmount);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_DigMetalVein_ExtractsTenPerSecond()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.MetalVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 20; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(1490, grid.GetCellHealth(3, 2));
            Assert.AreEqual(ResourceType.Metal, unit.CargoType);
            Assert.AreEqual(10, unit.CargoAmount);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_DigVeinToZero_ConservesResourceAndPublishesEvent()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            grid.SetCellHealth(3, 2, 5);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 40; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.AreEqual(0, grid.GetCellHealth(3, 2));
            Assert.AreEqual(5, unit.CargoAmount);
            Assert.IsTrue(world.Events.TryDequeue(out SimEvent simEvent));
            Assert.AreEqual(SimEventType.CellDug, simEvent.Type);
            Assert.AreEqual(3, simEvent.CellX);
            Assert.AreEqual(2, simEvent.CellY);
            Assert.AreEqual((int)TerrainCellType.GoldVein, simEvent.Value);
        }

        [Test]
        public void Tick_PartialCargo_FillsRemainingCapacityThenStops()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 5;
            unit.Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            var system = CreateSystem(grid);

            for (int i = 0; i < 20; i++)
            {
                system.Tick(world);
            }

            unit = ref world.GetUnitRef(id);
            Assert.AreEqual(745, grid.GetCellHealth(3, 2));
            Assert.AreEqual(10, unit.CargoAmount);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_DifferentCargoType_DoesNotStartDig()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.MetalVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 5;
            unit.Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            var system = CreateSystem(grid);

            system.Tick(world);

            Assert.AreEqual(TerrainCellType.MetalVein, grid.GetCell(3, 2));
            Assert.AreEqual(1500, grid.GetCellHealth(3, 2));
            Assert.IsFalse(world.GetUnitRef(id).Order.HasOrder);
        }

        [Test]
        public void Tick_UnreachableTarget_TunnelsThroughWall()
        {
            var grid = new TerrainGrid(10, 10, 4f, 8);
            for (int y = 0; y < grid.Height; y++)
            {
                grid.SetCell(5, y, TerrainCellType.Earth);
            }

            grid.SetCell(6, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 6, 2);

            for (int i = 0; i < 400; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(6, 2));
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_TwoWorkersOnSameCell_DigFaster()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId first = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            EntityId second = world.CreateUnit(SimTestData.WorkerState(cellX: 4, cellY: 2));
            var system = CreateSystem(grid);

            world.GetUnitRef(first).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);
            world.GetUnitRef(second).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 35; i++)
            {
                system.Tick(world);
            }

            Assert.AreEqual(TerrainCellType.Empty, grid.GetCell(3, 2));
            Assert.IsFalse(world.GetUnitRef(first).Order.HasOrder);
            Assert.IsFalse(world.GetUnitRef(second).Order.HasOrder);
        }

        [Test]
        public void Tick_OrderChangedFromDig_PreservesNewOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.Order = new UnitOrder(UnitOrderType.Build, 3, 2);
            unit.PreviousOrder = new UnitOrder(UnitOrderType.Dig, 4, 2);
            unit.Activity = UnitActivity.Digging;
            unit.DigCellX = 3;
            unit.DigCellY = 2;

            system.Tick(world);

            unit = ref world.GetUnitRef(id);
            Assert.AreEqual(UnitOrderType.Build, unit.Order.Type);
            Assert.AreEqual(UnitActivity.Idle, unit.Activity);
            Assert.AreEqual(UnitOrderType.Dig, unit.PreviousOrder.Type);
        }

        [Test]
        public void Tick_NonDigOrder_DoesNotDig()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.Earth);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Move, 3, 2);
            system.Tick(world);

            Assert.AreEqual(TerrainCellType.Earth, grid.GetCell(3, 2));
            Assert.AreEqual(300, grid.GetCellHealth(3, 2));
            Assert.AreEqual(UnitActivity.Idle, world.GetUnitRef(id).Activity);
        }

        [Test]
        public void Tick_MiningSpeedModifier_ExtractsFaster()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            world.Modifiers.Apply(
                0,
                PvpRts.Core.Tech.TechEffectType.MiningSpeedMultiplier,
                1f);
            var system = CreateSystem(grid);

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 24; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(740, grid.GetCellHealth(3, 2));
            Assert.AreEqual(10, unit.CargoAmount);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_CargoCapacityModifier_AllowsBiggerLoad()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            grid.SetCell(3, 2, TerrainCellType.GoldVein);
            var world = new World(8, 8);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            world.Modifiers.Apply(
                0,
                PvpRts.Core.Tech.TechEffectType.CargoCapacityBonus,
                10f);
            var system = CreateSystem(grid);

            world.GetUnitRef(id).Order = new UnitOrder(UnitOrderType.Dig, 3, 2);

            for (int i = 0; i < 84; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(id);
            Assert.AreEqual(730, grid.GetCellHealth(3, 2));
            Assert.AreEqual(20, unit.CargoAmount);
            Assert.IsFalse(unit.Order.HasOrder);
        }

        [Test]
        public void Tick_FarDigCell_DoesNotDamageRemoteTerrain()
        {
            var grid = new TerrainGrid(32, 32, 4f, 8);
            grid.SetCell(12, 2, TerrainCellType.Earth);
            var world = new World(32, 32);
            EntityId id = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            var system = CreateSystem(grid);
            ref UnitState unit = ref world.GetUnitRef(id);
            unit.Order = new UnitOrder(UnitOrderType.Dig, 12, 2);
            unit.TargetCellX = 12;
            unit.TargetCellY = 2;
            unit.DigCellX = 12;
            unit.DigCellY = 2;
            unit.Activity = UnitActivity.Digging;
            var path = system.Paths.GetPath(id);
            path.Add(new TerrainPathStep(2, 2));
            path.Add(new TerrainPathStep(12, 2));

            int before = grid.GetCellHealth(12, 2);
            system.Tick(world);

            Assert.AreEqual(before, grid.GetCellHealth(12, 2));
            Assert.AreEqual(UnitActivity.Idle, world.GetUnitRef(id).Activity);
            Assert.IsTrue(world.GetUnitRef(id).Order.HasOrder);
        }

        private static TerrainDigSystem CreateSystem(TerrainGrid grid)
        {
            return new TerrainDigSystem(
                grid,
                new TerrainPathfinder(grid),
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class WorkerHaulSystemTests
    {
        [Test]
        public void Tick_AdjacentToRefinery_DepositsCargo()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            EntityId refinery = factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                4,
                2);

            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 3, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(worker);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 10;
            unit.IsHauling = true;

            var system = new WorkerHaulSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog,
                SimTestData.WorkerCatalog());
            system.Tick(world);

            Assert.IsTrue(world.TryGetBuilding(refinery, out BuildingState building));
            Assert.AreEqual(10, building.BufferGold);
            Assert.AreEqual(0, world.GetUnitRef(worker).CargoAmount);
            Assert.AreEqual(ResourceType.None, world.GetUnitRef(worker).CargoType);
            Assert.IsFalse(world.GetUnitRef(worker).IsHauling);
        }

        [Test]
        public void Tick_FullBuffer_DepositsOnlyAvailableSpace()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            var catalog = SimTestData.BuildingCatalog(bufferCapacity: 5);
            var factory = new BuildingFactory(catalog);
            EntityId refinery = factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                4,
                2);

            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 3, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(worker);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 10;
            unit.IsHauling = true;

            var system = new WorkerHaulSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog,
                SimTestData.WorkerCatalog());
            system.Tick(world);

            Assert.IsTrue(world.TryGetBuilding(refinery, out BuildingState building));
            Assert.AreEqual(5, building.BufferGold);
            Assert.AreEqual(5, world.GetUnitRef(worker).CargoAmount);
            Assert.IsFalse(world.GetUnitRef(worker).IsHauling);
        }

        [Test]
        public void Tick_AfterUnloading_ReturnsToAssignedGoldCell()
        {
            var grid = new TerrainGrid(24, 24, 4f, 8);
            grid.SetCell(10, 5, TerrainCellType.GoldVein);
            grid.SetCell(7, 5, TerrainCellType.Earth);
            var world = new World(64, 64);
            var buildings = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildings);
            factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                5,
                5);
            var pathfinder = new TerrainPathfinder(grid);
            var planner = new TerrainDigPlanner(grid, pathfinder);
            var designations = new DigDesignationSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
            EntityId worker = world.CreateUnit(
                SimTestData.WorkerState(cellX: 10, cellY: 4));
            designations.DesignateCells(
                0,
                new List<int>
                {
                    grid.IndexOf(10, 5),
                    grid.IndexOf(7, 5)
                });
            var dig = new TerrainDigSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
            var movement = new WorkerMovementSystem(
                grid,
                pathfinder,
                SimTestData.WorkerCatalog());
            var haul = new WorkerHaulSystem(
                grid,
                pathfinder,
                buildings,
                SimTestData.WorkerCatalog(),
                designations);

            designations.Tick(world);
            UnitState unit = world.GetUnitRef(worker);
            Assert.AreEqual(10, unit.Order.CellX);
            Assert.AreEqual(5, unit.Order.CellY);
            for (int i = 0; i < 80 && world.GetUnitRef(worker).CargoAmount < 10; i++)
            {
                designations.Tick(world);
                dig.Tick(world);
            }

            Assert.AreEqual(10, world.GetUnitRef(worker).CargoAmount);
            for (int i = 0; i < 400; i++)
            {
                designations.Tick(world);
                movement.Tick(world);
                dig.Tick(world);
                haul.Tick(world);
                if (world.GetBuildingAt(0).BufferGold >= 10)
                {
                    break;
                }
            }

            Assert.AreEqual(0, world.GetUnitRef(worker).CargoAmount);
            Assert.AreEqual(10, world.GetBuildingAt(0).BufferGold);
            unit = world.GetUnitRef(worker);
            Assert.AreEqual(UnitOrderType.Dig, unit.Order.Type);
            Assert.AreEqual(10, unit.Order.CellX);
            Assert.AreEqual(5, unit.Order.CellY);
        }

        [Test]
        public void Tick_AfterUnloading_WhenAssignedTaskCancelled_PicksNearestFreeTask()
        {
            var grid = new TerrainGrid(24, 24, 4f, 8);
            grid.SetCell(10, 5, TerrainCellType.GoldVein);
            grid.SetCell(7, 5, TerrainCellType.Earth);
            var world = new World(64, 64);
            var buildings = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildings);
            factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                5,
                5);
            var pathfinder = new TerrainPathfinder(grid);
            var planner = new TerrainDigPlanner(grid, pathfinder);
            var designations = new DigDesignationSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
            EntityId worker = world.CreateUnit(
                SimTestData.WorkerState(cellX: 10, cellY: 4));
            designations.DesignateCells(
                0,
                new List<int>
                {
                    grid.IndexOf(10, 5),
                    grid.IndexOf(7, 5)
                });
            var dig = new TerrainDigSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
            var movement = new WorkerMovementSystem(
                grid,
                pathfinder,
                SimTestData.WorkerCatalog());
            var haul = new WorkerHaulSystem(
                grid,
                pathfinder,
                buildings,
                SimTestData.WorkerCatalog(),
                designations);

            designations.Tick(world);
            for (int i = 0; i < 80 && world.GetUnitRef(worker).CargoAmount < 10; i++)
            {
                designations.Tick(world);
                dig.Tick(world);
            }

            designations.CancelCells(
                world,
                new List<int> { grid.IndexOf(10, 5) });
            for (int i = 0; i < 400; i++)
            {
                designations.Tick(world);
                movement.Tick(world);
                dig.Tick(world);
                haul.Tick(world);
                if (world.GetBuildingAt(0).BufferGold >= 10)
                {
                    break;
                }
            }

            Assert.AreEqual(0, world.GetUnitRef(worker).CargoAmount);
            UnitState unit = world.GetUnitRef(worker);
            Assert.AreEqual(UnitOrderType.Dig, unit.Order.Type);
            Assert.AreEqual(7, unit.Order.CellX);
            Assert.AreEqual(5, unit.Order.CellY);
        }

        [Test]
        public void Tick_PartialMetalCargo_UnloadsThenMinesGold()
        {
            var grid = new TerrainGrid(24, 24, 4f, 8);
            grid.SetCell(10, 5, TerrainCellType.GoldVein);
            var world = new World(64, 64);
            var buildings = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildings);
            factory.CreateBuilding(
                world,
                SimTestData.RefineryId,
                0,
                5,
                5);
            var pathfinder = new TerrainPathfinder(grid);
            var planner = new TerrainDigPlanner(grid, pathfinder);
            var designations = new DigDesignationSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
            EntityId worker = world.CreateUnit(
                SimTestData.WorkerState(cellX: 8, cellY: 5));
            ref UnitState workerRef = ref world.GetUnitRef(worker);
            workerRef.CargoType = ResourceType.Metal;
            workerRef.CargoAmount = 1;
            designations.DesignateCells(
                0,
                new List<int> { grid.IndexOf(10, 5) });
            var movement = new WorkerMovementSystem(
                grid,
                pathfinder,
                SimTestData.WorkerCatalog());
            var haul = new WorkerHaulSystem(
                grid,
                pathfinder,
                buildings,
                SimTestData.WorkerCatalog(),
                designations);

            for (int i = 0; i < 300; i++)
            {
                designations.Tick(world);
                movement.Tick(world);
                haul.Tick(world);
                if (world.GetBuildingAt(0).BufferMetal >= 1
                    && world.GetUnitRef(worker).CargoAmount == 0)
                {
                    break;
                }
            }

            UnitState unit = world.GetUnitRef(worker);
            Assert.AreEqual(0, unit.CargoAmount);
            Assert.AreEqual(1, world.GetBuildingAt(0).BufferMetal);
            designations.Tick(world);
            unit = world.GetUnitRef(worker);
            Assert.AreEqual(UnitOrderType.Dig, unit.Order.Type);
            Assert.AreEqual(10, unit.Order.CellX);
            Assert.AreEqual(5, unit.Order.CellY);
        }

        [Test]
        public void Tick_ManualWorker_MidTask_ResumesAssignedCellAfterUnload()
        {
            var grid = new TerrainGrid(24, 24, 4f, 8);
            grid.SetCell(10, 5, TerrainCellType.GoldVein);
            var world = new World(64, 64);
            var buildings = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildings);
            factory.CreateBuilding(world, SimTestData.RefineryId, 0, 5, 5);
            var pathfinder = new TerrainPathfinder(grid);
            var planner = new TerrainDigPlanner(grid, pathfinder);
            var designations = new DigDesignationSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
            designations.DesignateCells(
                0,
                new List<int> { grid.IndexOf(10, 5) });
            EntityId worker = world.CreateUnit(
                SimTestData.WorkerState(cellX: 4, cellY: 5));
            ref UnitState unitRef = ref world.GetUnitRef(worker);
            unitRef.BehaviorMode = WorkerBehaviorMode.Manual;
            unitRef.CargoType = ResourceType.Gold;
            unitRef.CargoAmount = 10;
            unitRef.IsHauling = true;
            unitRef.AssignedDigOrder = new UnitOrder(
                UnitOrderType.Dig,
                10,
                5);
            var haul = new WorkerHaulSystem(
                grid,
                pathfinder,
                buildings,
                SimTestData.WorkerCatalog(),
                designations);

            haul.Tick(world);

            UnitState unit = world.GetUnitRef(worker);
            Assert.AreEqual(0, unit.CargoAmount);
            Assert.AreEqual(UnitOrderType.Dig, unit.Order.Type);
            Assert.AreEqual(10, unit.Order.CellX);
            Assert.AreEqual(5, unit.Order.CellY);
        }

        [Test]
        public void Tick_ManualWorker_FinishedTask_DoesNotTakeNewWork()
        {
            var grid = new TerrainGrid(24, 24, 4f, 8);
            grid.SetCell(7, 5, TerrainCellType.Earth);
            var world = new World(64, 64);
            var buildings = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(buildings);
            factory.CreateBuilding(world, SimTestData.RefineryId, 0, 5, 5);
            var pathfinder = new TerrainPathfinder(grid);
            var planner = new TerrainDigPlanner(grid, pathfinder);
            var designations = new DigDesignationSystem(
                grid,
                planner,
                SimTestData.WorkerCatalog(),
                SimTestData.MiningRates());
            designations.DesignateCells(
                0,
                new List<int> { grid.IndexOf(7, 5) });
            EntityId worker = world.CreateUnit(
                SimTestData.WorkerState(cellX: 4, cellY: 5));
            ref UnitState unitRef = ref world.GetUnitRef(worker);
            unitRef.BehaviorMode = WorkerBehaviorMode.Manual;
            unitRef.CargoType = ResourceType.Gold;
            unitRef.CargoAmount = 5;
            unitRef.IsHauling = true;
            unitRef.AssignedDigOrder = new UnitOrder(
                UnitOrderType.Dig,
                10,
                5);
            var haul = new WorkerHaulSystem(
                grid,
                pathfinder,
                buildings,
                SimTestData.WorkerCatalog(),
                designations);

            haul.Tick(world);

            UnitState unit = world.GetUnitRef(worker);
            Assert.AreEqual(0, unit.CargoAmount);
            Assert.IsFalse(unit.Order.HasOrder);
            Assert.AreEqual(UnitOrderType.None, unit.AssignedDigOrder.Type);
        }

        [Test]
        public void Tick_NoOrderWithCargo_StartsHaulOrder()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(8, 8);
            var catalog = SimTestData.BuildingCatalog();
            var factory = new BuildingFactory(catalog);
            factory.CreateBuilding(world, SimTestData.RefineryId, 0, 6, 2);

            EntityId worker = world.CreateUnit(SimTestData.WorkerState(cellX: 2, cellY: 2));
            ref UnitState unit = ref world.GetUnitRef(worker);
            unit.CargoType = ResourceType.Gold;
            unit.CargoAmount = 10;

            var system = new WorkerHaulSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog,
                SimTestData.WorkerCatalog());
            system.Tick(world);

            UnitState result = world.GetUnitRef(worker);
            Assert.IsTrue(result.IsHauling);
            Assert.AreEqual(UnitOrderType.Move, result.Order.Type);
        }
    }
}

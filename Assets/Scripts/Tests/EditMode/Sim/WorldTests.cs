using NUnit.Framework;
using PvpRts.Core.Economy;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class WorldTests
    {
        [Test]
        public void CreateEntity_ReturnsAliveId()
        {
            var world = new World(2, 4);

            EntityId id = world.CreateEntity();

            Assert.IsTrue(id.IsValid);
            Assert.IsTrue(world.IsAlive(id));
            Assert.AreEqual(1, world.EntityCount);
        }

        [Test]
        public void DestroyEntity_StaleIdBecomesInvalid()
        {
            var world = new World(2, 4);
            EntityId id = world.CreateEntity();

            Assert.IsTrue(world.DestroyEntity(id));
            Assert.IsFalse(world.IsAlive(id));
            Assert.AreEqual(0, world.EntityCount);
        }

        [Test]
        public void DestroyEntity_Twice_SecondReturnsFalse()
        {
            var world = new World(2, 4);
            EntityId id = world.CreateEntity();

            Assert.IsTrue(world.DestroyEntity(id));
            Assert.IsFalse(world.DestroyEntity(id));
        }

        [Test]
        public void CreateEntity_AfterDestroy_ReusesSlotWithNewGeneration()
        {
            var world = new World(2, 4);
            EntityId first = world.CreateEntity();
            world.DestroyEntity(first);

            EntityId second = world.CreateEntity();

            Assert.AreEqual(first.Index, second.Index);
            Assert.AreEqual(first.Generation + 1, second.Generation);
            Assert.IsFalse(world.IsAlive(first));
            Assert.IsTrue(world.IsAlive(second));
        }

        [Test]
        public void CreateEntity_BeyondCapacity_GrowsStorage()
        {
            var world = new World(2, 4);

            EntityId first = world.CreateEntity();
            EntityId second = world.CreateEntity();
            EntityId third = world.CreateEntity();

            Assert.GreaterOrEqual(world.EntityCapacity, 3);
            Assert.AreEqual(3, world.EntityCount);
            Assert.IsTrue(world.IsAlive(first));
            Assert.IsTrue(world.IsAlive(second));
            Assert.IsTrue(world.IsAlive(third));
        }

        [Test]
        public void World_ExposesEventQueue()
        {
            var world = new World(2, 8);

            Assert.IsNotNull(world.Events);
            Assert.AreEqual(8, world.Events.Capacity);
        }

        [Test]
        public void IsAlive_DefaultId_ReturnsFalse()
        {
            var world = new World(2, 4);

            Assert.IsFalse(world.IsAlive(default));
            Assert.IsFalse(world.IsAlive(EntityId.Invalid));
        }

        [Test]
        public void CreateUnit_AddsAliveUnit()
        {
            var world = new World(4, 8);

            EntityId id = world.CreateUnit(CreateWorkerState());

            Assert.IsTrue(world.IsAlive(id));
            Assert.AreEqual(1, world.UnitCount);
            Assert.AreEqual(1, world.EntityCount);
            Assert.IsTrue(world.TryGetUnit(id, out UnitState unit));
            Assert.AreEqual(id, unit.Id);
            Assert.IsTrue(unit.IsAlive);
        }

        [Test]
        public void CreateUnit_UnitsSpanExposesDenseUnits()
        {
            var world = new World(4, 8);

            EntityId first = world.CreateUnit(CreateWorkerState());
            EntityId second = world.CreateUnit(CreateWorkerState());

            Assert.AreEqual(2, world.Units.Length);
            Assert.AreEqual(first, world.Units[0].Id);
            Assert.AreEqual(second, world.Units[1].Id);
        }

        [Test]
        public void GetUnitRef_MutatesStoredState()
        {
            var world = new World(4, 8);
            EntityId id = world.CreateUnit(CreateWorkerState());

            ref UnitState unit = ref world.GetUnitRef(id);
            unit.Health = 25f;

            Assert.AreEqual(25f, world.GetUnitRef(id).Health);
        }

        [Test]
        public void DestroyEntity_RemovesUnit()
        {
            var world = new World(4, 8);
            EntityId id = world.CreateUnit(CreateWorkerState());

            Assert.IsTrue(world.DestroyEntity(id));

            Assert.AreEqual(0, world.UnitCount);
            Assert.AreEqual(0, world.EntityCount);
            Assert.IsFalse(world.TryGetUnit(id, out _));
        }

        [Test]
        public void DestroyEntity_NonUnitEntity_KeepsUnits()
        {
            var world = new World(4, 8);
            world.CreateUnit(CreateWorkerState());
            EntityId plainEntity = world.CreateEntity();

            Assert.IsTrue(world.DestroyEntity(plainEntity));
            Assert.AreEqual(1, world.UnitCount);
        }

        [Test]
        public void CreateUnit_AfterDestroy_ReusesUnitSlot()
        {
            var world = new World(4, 8);
            EntityId first = world.CreateUnit(CreateWorkerState());
            world.DestroyEntity(first);

            EntityId second = world.CreateUnit(CreateWorkerState());

            Assert.AreEqual(first.Index, second.Index);
            Assert.AreEqual(1, world.UnitCount);
            Assert.AreEqual(second, world.GetUnitAt(0).Id);
        }

        [Test]
        public void TryGetUnit_StaleId_ReturnsFalse()
        {
            var world = new World(4, 8);
            EntityId first = world.CreateUnit(CreateWorkerState());
            world.DestroyEntity(first);
            EntityId second = world.CreateUnit(CreateWorkerState());

            Assert.IsFalse(world.TryGetUnit(first, out _));
            Assert.IsTrue(world.TryGetUnit(second, out _));
        }

        [Test]
        public void GetUnitRef_StaleId_Throws()
        {
            var world = new World(4, 8);
            EntityId first = world.CreateUnit(CreateWorkerState());
            world.DestroyEntity(first);

            Assert.Throws<System.ArgumentException>(() => world.GetUnitRef(first));
        }

        [Test]
        public void GetUnitAt_OutOfRange_Throws()
        {
            var world = new World(4, 8);

            Assert.Throws<System.ArgumentOutOfRangeException>(() => world.GetUnitAt(0));
        }

        [Test]
        public void CreateUnit_InvalidState_Throws()
        {
            var world = new World(4, 8);
            UnitState state = CreateWorkerState();
            state.Type = UnitType.None;

            Assert.Throws<System.ArgumentException>(() => world.CreateUnit(state));

            state = CreateWorkerState();
            state.DefinitionIndex = -1;

            Assert.Throws<System.ArgumentException>(() => world.CreateUnit(state));
        }

        [Test]
        public void CreateUnit_BeyondCapacity_GrowsUnitStorage()
        {
            var world = new World(1, 8);

            world.CreateUnit(CreateWorkerState());
            world.CreateUnit(CreateWorkerState());

            Assert.AreEqual(2, world.UnitCount);
            Assert.GreaterOrEqual(world.UnitCapacity, 2);
        }

        [Test]
        public void CreateBuilding_AddsAliveBuilding()
        {
            var world = new World(4, 8);

            EntityId id = world.CreateBuilding(CreateRefineryState());

            Assert.IsTrue(world.IsAlive(id));
            Assert.AreEqual(1, world.BuildingCount);
            Assert.IsTrue(world.TryGetBuilding(id, out BuildingState building));
            Assert.AreEqual(id, building.Id);
            Assert.IsTrue(building.IsAlive);
        }

        [Test]
        public void DestroyEntity_RemovesBuilding()
        {
            var world = new World(4, 8);
            EntityId id = world.CreateBuilding(CreateRefineryState());

            Assert.IsTrue(world.DestroyEntity(id));

            Assert.AreEqual(0, world.BuildingCount);
            Assert.IsFalse(world.TryGetBuilding(id, out _));
        }

        [Test]
        public void CreateBuilding_AfterDestroy_ReusesBuildingSlot()
        {
            var world = new World(4, 8);
            EntityId first = world.CreateBuilding(CreateRefineryState());
            world.DestroyEntity(first);

            EntityId second = world.CreateBuilding(CreateRefineryState());

            Assert.AreEqual(first.Index, second.Index);
            Assert.AreEqual(1, world.BuildingCount);
            Assert.AreEqual(second, world.GetBuildingAt(0).Id);
        }

        [Test]
        public void Resources_AddAndSpend()
        {
            var world = new World(4, 8);

            world.AddResource(0, ResourceType.Gold, 30);
            world.AddResource(0, ResourceType.Metal, 10);

            Assert.AreEqual(30, world.GetResource(0, ResourceType.Gold));
            Assert.AreEqual(10, world.GetResource(0, ResourceType.Metal));
            Assert.IsFalse(world.TrySpendResource(0, ResourceType.Gold, 31));
            Assert.IsTrue(world.TrySpendResource(0, ResourceType.Gold, 20));
            Assert.AreEqual(10, world.GetResource(0, ResourceType.Gold));
        }

        private static BuildingState CreateRefineryState()
        {
            return new BuildingState
            {
                OwnerPlayer = 0,
                Type = BuildingType.Refinery,
                DefinitionIndex = 0,
                Health = 100f,
                MaxHealth = 100f,
                CellX = 3,
                CellY = 4
            };
        }

        private static UnitState CreateWorkerState()
        {
            return new UnitState
            {
                OwnerPlayer = 0,
                Type = UnitType.Worker,
                DefinitionIndex = 0,
                Health = 100f,
                MaxHealth = 100f,
                CellX = 1,
                CellY = 2
            };
        }
    }
}

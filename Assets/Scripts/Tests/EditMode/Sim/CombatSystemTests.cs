using NUnit.Framework;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class CombatSystemTests
    {
        [Test]
        public void Attack_InRange_KillsTargetAndPublishesDeath()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var catalog = SimTestData.CombatCatalog();
            EntityId attacker = world.CreateUnit(
                SimTestData.InfantryState(cellX: 2, cellY: 2));
            EntityId target = world.CreateUnit(
                SimTestData.WorkerState(ownerPlayer: 1, cellX: 3, cellY: 2));
            world.GetUnitRef(attacker).Order = new UnitOrder(
                UnitOrderType.Attack,
                3,
                2,
                default,
                target);

            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog);

            for (int i = 0; i < 150; i++)
            {
                system.Tick(world);
            }

            Assert.IsFalse(world.IsAlive(target));
            Assert.AreEqual(1, world.UnitCount);
            Assert.IsFalse(world.GetUnitRef(attacker).Order.HasOrder);

            bool died = false;
            while (world.Events.TryDequeue(out SimEvent simEvent))
            {
                if (simEvent.Type == SimEventType.UnitDied)
                {
                    died = true;
                }
            }

            Assert.IsTrue(died);
        }

        [Test]
        public void Attack_OutOfRange_MovesTowardTarget()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var catalog = SimTestData.CombatCatalog();
            EntityId attacker = world.CreateUnit(
                SimTestData.InfantryState(cellX: 2, cellY: 2));
            EntityId target = world.CreateUnit(
                SimTestData.WorkerState(ownerPlayer: 1, cellX: 8, cellY: 2));
            world.GetUnitRef(attacker).Order = new UnitOrder(
                UnitOrderType.Attack,
                8,
                2,
                default,
                target);

            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog);

            for (int i = 0; i < 20; i++)
            {
                system.Tick(world);
            }

            UnitState unit = world.GetUnitRef(attacker);
            Assert.AreEqual(UnitActivity.MovingToAttack, unit.Activity);
            Assert.Greater(unit.CellX, 2);
        }

        [Test]
        public void Attack_MainBaseDestroyed_EndsMatch()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var unitCatalog = SimTestData.CombatCatalog();
            var buildingCatalog = SimTestData.BuildingCatalog();
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId baseId = buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                1,
                3,
                2,
                isConstructed: true);
            EntityId attacker = world.CreateUnit(
                SimTestData.InfantryState(cellX: 2, cellY: 2));
            world.GetUnitRef(attacker).Order = new UnitOrder(
                UnitOrderType.Attack,
                3,
                2,
                default,
                baseId);

            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                unitCatalog);

            for (int i = 0; i < 2300; i++)
            {
                system.Tick(world);
            }

            Assert.IsFalse(world.IsAlive(baseId));
            Assert.IsTrue(world.IsMatchOver);
            Assert.AreEqual(0, world.WinnerPlayer);

            bool matchEnded = false;
            while (world.Events.TryDequeue(out SimEvent simEvent))
            {
                if (simEvent.Type == SimEventType.MatchEnded)
                {
                    matchEnded = true;
                }
            }

            Assert.IsTrue(matchEnded);
        }

        [Test]
        public void IdleInfantry_AutoAttacksAdjacentEnemy()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var catalog = SimTestData.CombatCatalog();
            EntityId attacker = world.CreateUnit(
                SimTestData.InfantryState(cellX: 2, cellY: 2));
            EntityId target = world.CreateUnit(
                SimTestData.WorkerState(ownerPlayer: 1, cellX: 3, cellY: 2));

            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog);

            for (int i = 0; i < 150; i++)
            {
                system.Tick(world);
            }

            Assert.IsFalse(world.IsAlive(target));
            Assert.IsTrue(world.IsAlive(attacker));
        }
        [Test]
        public void IdleInfantry_AutoChasesEnemyWithinSight()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var catalog = SimTestData.CombatCatalog();
            EntityId attacker = world.CreateUnit(
                SimTestData.InfantryState(cellX: 2, cellY: 2));
            EntityId target = world.CreateUnit(
                SimTestData.WorkerState(ownerPlayer: 1, cellX: 5, cellY: 2));
            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog);

            for (int i = 0; i < 400; i++)
            {
                system.Tick(world);
            }

            Assert.IsFalse(world.IsAlive(target));
            Assert.IsTrue(world.IsAlive(attacker));
            Assert.Greater(world.GetUnitRef(attacker).CellX, 2);
        }

        [Test]
        public void IdleInfantry_DoesNotChaseEnemyOutsideSight()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var catalog = SimTestData.CombatCatalog();
            EntityId attacker = world.CreateUnit(
                SimTestData.InfantryState(cellX: 2, cellY: 2));
            EntityId target = world.CreateUnit(
                SimTestData.WorkerState(ownerPlayer: 1, cellX: 12, cellY: 2));
            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog);

            for (int i = 0; i < 40; i++)
            {
                system.Tick(world);
            }

            Assert.IsTrue(world.IsAlive(target));
            Assert.AreEqual(2, world.GetUnitRef(attacker).CellX);
            Assert.AreEqual(2, world.GetUnitRef(attacker).CellY);
            Assert.IsFalse(world.GetUnitRef(attacker).Order.HasOrder);
        }

        [Test]
        public void Attack_DamageModifier_AppliesToDamage()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var catalog = SimTestData.CombatCatalog();
            EntityId attacker = world.CreateUnit(
                SimTestData.InfantryState(cellX: 2, cellY: 2));
            EntityId target = world.CreateUnit(
                SimTestData.WorkerState(ownerPlayer: 1, cellX: 3, cellY: 2));
            world.Modifiers.Apply(
                0,
                PvpRts.Core.Tech.TechEffectType.AttackDamageBonus,
                82f);
            world.GetUnitRef(attacker).Order = new UnitOrder(
                UnitOrderType.Attack,
                3,
                2,
                default,
                target);
            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog);

            system.Tick(world);

            Assert.IsFalse(world.IsAlive(target));
        }

        [Test]
        public void Attack_RangeModifier_AttacksFromTwoCells()
        {
            var grid = new TerrainGrid(16, 16, 4f, 8);
            var world = new World(16, 16);
            var catalog = SimTestData.CombatCatalog();
            EntityId attacker = world.CreateUnit(
                SimTestData.InfantryState(cellX: 2, cellY: 2));
            EntityId target = world.CreateUnit(
                SimTestData.WorkerState(ownerPlayer: 1, cellX: 4, cellY: 2));
            world.Modifiers.Apply(
                0,
                PvpRts.Core.Tech.TechEffectType.AttackRangeBonus,
                1f);
            world.GetUnitRef(attacker).Order = new UnitOrder(
                UnitOrderType.Attack,
                4,
                2,
                default,
                target);
            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog);

            system.Tick(world);

            Assert.AreEqual(82f, world.GetUnitRef(target).Health);
            Assert.AreEqual(2, world.GetUnitRef(attacker).CellX);
        }
    }
}

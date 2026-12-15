using System;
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
        public void Attack_SteamWalker_StopsAtRangeAndShootsWithoutClosingIn()
        {
            var grid = new TerrainGrid(20, 20, 4f, 8);
            var world = new World(20, 20);
            var catalog = new UnitDefinitionCatalog(new[]
            {
                SimTestData.WorkerDefinition(),
                SimTestData.SteamWalkerDefinition()
            });
            EntityId walker = world.CreateUnit(
                SimTestData.SteamWalkerState(cellX: 2, cellY: 2));
            EntityId target = world.CreateUnit(
                SimTestData.WorkerState(ownerPlayer: 1, cellX: 10, cellY: 2));
            world.GetUnitRef(walker).Order = new UnitOrder(
                UnitOrderType.Attack,
                10,
                2,
                default,
                target);
            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog);

            int ticksUntilAttack = 0;
            while (ticksUntilAttack < 200
                && world.GetUnitRef(walker).Activity != UnitActivity.Attacking)
            {
                system.Tick(world);
                ticksUntilAttack++;
            }

            UnitState attacking = world.GetUnitRef(walker);
            Assert.AreEqual(UnitActivity.Attacking, attacking.Activity);
            Assert.AreEqual(
                4,
                TerrainHex.Distance(attacking.CellX, attacking.CellY, 10, 2));
            Assert.AreEqual(6, attacking.CellX);
            Assert.AreEqual(2, attacking.CellY);

            int holdX = attacking.CellX;
            int holdY = attacking.CellY;
            int minDistance = int.MaxValue;
            for (int i = 0; i < 150; i++)
            {
                system.Tick(world);
                UnitState current = world.GetUnitRef(walker);
                if (world.IsAlive(target))
                {
                    minDistance = Math.Min(
                        minDistance,
                        TerrainHex.Distance(
                            current.CellX,
                            current.CellY,
                            10,
                            2));
                }
                else
                {
                    Assert.AreEqual(holdX, current.CellX);
                    Assert.AreEqual(holdY, current.CellY);
                }
            }

            Assert.GreaterOrEqual(minDistance, 4);
            Assert.IsFalse(world.IsAlive(target));
        }

        [Test]
        public void Attack_SteamWalker_MultiCellBase_StopsAtFootprintRange()
        {
            var grid = new TerrainGrid(20, 20, 4f, 8);
            var world = new World(20, 20);
            var catalog = new UnitDefinitionCatalog(new[]
            {
                SimTestData.WorkerDefinition(),
                SimTestData.SteamWalkerDefinition()
            });
            var baseDefinition = new BuildingDefinition(
                SimTestData.MainBaseId,
                BuildingType.MainBase,
                maxHealth: 2000f,
                footprintDirections: new[] { 0, 1, 2, 3, 4, 5 });
            var buildingCatalog = new BuildingDefinitionCatalog(
                new[] { baseDefinition });
            var buildingFactory = new BuildingFactory(buildingCatalog);
            EntityId walker = world.CreateUnit(
                SimTestData.SteamWalkerState(cellX: 2, cellY: 2));
            EntityId baseId = buildingFactory.CreateBuilding(
                world,
                SimTestData.MainBaseId,
                1,
                10,
                2,
                isConstructed: true);
            world.GetUnitRef(walker).Order = new UnitOrder(
                UnitOrderType.Attack,
                10,
                2,
                default,
                baseId);
            var system = new CombatSystem(
                grid,
                new TerrainPathfinder(grid),
                catalog,
                buildings: buildingCatalog);

            int ticks = 0;
            while (ticks < 200
                && world.GetUnitRef(walker).Activity != UnitActivity.Attacking)
            {
                system.Tick(world);
                ticks++;
            }

            UnitState attacking = world.GetUnitRef(walker);
            Assert.AreEqual(UnitActivity.Attacking, attacking.Activity);
            Assert.AreEqual(
                4,
                BuildingFootprint.GetDistance(
                    baseDefinition,
                    10,
                    2,
                    attacking.CellX,
                    attacking.CellY));

            int minFootprintDistance = int.MaxValue;
            for (int i = 0; i < 120; i++)
            {
                system.Tick(world);
                UnitState current = world.GetUnitRef(walker);
                minFootprintDistance = Math.Min(
                    minFootprintDistance,
                    BuildingFootprint.GetDistance(
                        baseDefinition,
                        10,
                        2,
                        current.CellX,
                        current.CellY));
            }

            Assert.GreaterOrEqual(minFootprintDistance, 4);
            Assert.IsTrue(world.TryGetBuilding(baseId, out BuildingState baseState));
            Assert.Less(baseState.Health, baseDefinition.MaxHealth);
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

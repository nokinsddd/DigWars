using System;
using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class UnitDefinitionTests
    {
        [Test]
        public void Constructor_StoresAllValues()
        {
            var definition = new UnitDefinition(
                "unit.test_worker",
                UnitType.Worker,
                maxHealth: 100f,
                moveSpeedCellsPerSecond: 2.5f,
                radiusCells: 0.4f,
                cargoCapacity: 30,
                digSeconds: 1.2f);

            Assert.AreEqual("unit.test_worker", definition.Id);
            Assert.AreEqual(UnitType.Worker, definition.Type);
            Assert.AreEqual(100f, definition.MaxHealth);
            Assert.AreEqual(2.5f, definition.MoveSpeedCellsPerSecond);
            Assert.AreEqual(0.4f, definition.RadiusCells);
            Assert.AreEqual(30, definition.CargoCapacity);
            Assert.AreEqual(1.2f, definition.DigSeconds);
        }

        [Test]
        public void Constructor_EmptyId_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new UnitDefinition(" ", UnitType.Worker, 100f, 2f, 0.5f));
        }

        [Test]
        public void Constructor_NoneType_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new UnitDefinition("unit.test", UnitType.None, 100f, 2f, 0.5f));
        }

        [Test]
        public void Constructor_NonPositiveStats_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new UnitDefinition("unit.test", UnitType.Worker, 0f, 2f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new UnitDefinition("unit.test", UnitType.Worker, 100f, 0f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new UnitDefinition("unit.test", UnitType.Worker, 100f, 2f, 0f));
        }

        [Test]
        public void Constructor_AttackWithoutRangeOrCooldown_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new UnitDefinition(
                    "unit.test.infantry",
                    UnitType.Infantry,
                    100f,
                    2f,
                    0.5f,
                    attackDamage: 10));
            Assert.Throws<ArgumentException>(
                () => new UnitDefinition(
                    "unit.test.infantry",
                    UnitType.Infantry,
                    100f,
                    2f,
                    0.5f,
                    attackDamage: 10,
                    attackRangeCells: 1));
        }

        [Test]
        public void Constructor_NegativeCargoCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new UnitDefinition("unit.test", UnitType.Worker, 100f, 2f, 0.5f, -1));
        }

        [Test]
        public void Constructor_NegativeDigSeconds_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new UnitDefinition("unit.test", UnitType.Worker, 100f, 2f, 0.5f, 0, -0.1f));
        }
    }
}

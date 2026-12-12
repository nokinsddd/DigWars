using System;
using System.Collections.Generic;
using NUnit.Framework;
using PvpRts.Core.Sim;

namespace PvpRts.Tests.EditMode.Sim
{
    [TestFixture]
    public sealed class UnitDefinitionCatalogTests
    {
        [Test]
        public void Get_ByIdAndIndex_ReturnsDefinition()
        {
            var catalog = SimTestData.WorkerCatalog();

            Assert.AreEqual(1, catalog.Count);
            Assert.AreEqual(SimTestData.WorkerId, catalog.Get(0).Id);
            Assert.AreEqual(SimTestData.WorkerId, catalog.Get(SimTestData.WorkerId).Id);
            Assert.AreEqual(0, catalog.IndexOf(SimTestData.WorkerId));
        }

        [Test]
        public void Get_UnknownId_Throws()
        {
            var catalog = SimTestData.WorkerCatalog();

            Assert.Throws<KeyNotFoundException>(() => catalog.Get("unit.missing"));
        }

        [Test]
        public void IndexOf_UnknownOrEmpty_ReturnsMinusOne()
        {
            var catalog = SimTestData.WorkerCatalog();

            Assert.AreEqual(-1, catalog.IndexOf("unit.missing"));
            Assert.AreEqual(-1, catalog.IndexOf(string.Empty));
        }

        [Test]
        public void TryGet_Unknown_ReturnsFalse()
        {
            var catalog = SimTestData.WorkerCatalog();

            Assert.IsFalse(catalog.TryGet("unit.missing", out UnitDefinition definition));
            Assert.IsNull(definition);
        }

        [Test]
        public void Constructor_DuplicateId_Throws()
        {
            var definitions = new[]
            {
                SimTestData.WorkerDefinition(),
                SimTestData.WorkerDefinition()
            };

            Assert.Throws<ArgumentException>(() => new UnitDefinitionCatalog(definitions));
        }

        [Test]
        public void Constructor_NullDefinition_Throws()
        {
            var definitions = new UnitDefinition[] { null };

            Assert.Throws<ArgumentException>(() => new UnitDefinitionCatalog(definitions));
        }

        [Test]
        public void Constructor_NullCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new UnitDefinitionCatalog(null));
        }

        [Test]
        public void Constructor_EmptyCollection_IsAllowed()
        {
            var catalog = new UnitDefinitionCatalog(new UnitDefinition[0]);

            Assert.AreEqual(0, catalog.Count);
            Assert.IsFalse(catalog.TryGet(SimTestData.WorkerId, out _));
        }
    }
}

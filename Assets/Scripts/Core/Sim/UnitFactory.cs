using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Фабрика юнитов: строит UnitState из определения и добавляет его в World.
    /// Числовые статы берутся только из UnitDefinition.
    /// </summary>
    public sealed class UnitFactory
    {
        private readonly UnitDefinitionCatalog _catalog;

        public UnitDefinitionCatalog Catalog
        {
            get { return _catalog; }
        }

        public UnitFactory(UnitDefinitionCatalog catalog)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public EntityId CreateUnit(
            World world,
            string definitionId,
            int ownerPlayer,
            int cellX,
            int cellY)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (ownerPlayer < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ownerPlayer));
            }

            int definitionIndex = _catalog.IndexOf(definitionId);
            if (definitionIndex < 0)
            {
                throw new ArgumentException(
                    $"Unit definition '{definitionId}' was not found.",
                    nameof(definitionId));
            }

            UnitDefinition definition = _catalog.Get(definitionIndex);
            var state = new UnitState
            {
                OwnerPlayer = ownerPlayer,
                Type = definition.Type,
                DefinitionIndex = definitionIndex,
                Health = definition.MaxHealth,
                MaxHealth = definition.MaxHealth,
                CellX = cellX,
                CellY = cellY
            };

            return world.CreateUnit(state);
        }
    }
}

using System;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Фабрика зданий: строит BuildingState из определения и добавляет его в World.
    /// </summary>
    public sealed class BuildingFactory
    {
        private readonly BuildingDefinitionCatalog _catalog;

        public BuildingDefinitionCatalog Catalog
        {
            get { return _catalog; }
        }

        public BuildingFactory(BuildingDefinitionCatalog catalog)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public EntityId CreateBuilding(
            World world,
            string definitionId,
            int ownerPlayer,
            int cellX,
            int cellY,
            bool isConstructed = true)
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
                    $"Building definition '{definitionId}' was not found.",
                    nameof(definitionId));
            }

            BuildingDefinition definition = _catalog.Get(definitionIndex);
            var state = new BuildingState
            {
                OwnerPlayer = ownerPlayer,
                Type = definition.Type,
                DefinitionIndex = definitionIndex,
                Health = definition.MaxHealth,
                MaxHealth = definition.MaxHealth,
                CellX = cellX,
                CellY = cellY,
                IsConstructed = isConstructed || definition.BuildSeconds <= 0f,
                IsPowered = true,
                ProductionUnitDefinitionIndex = -1
            };

            return world.CreateBuilding(state);
        }
    }
}

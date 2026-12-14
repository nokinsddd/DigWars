using System;

namespace PvpRts.Core.Sim
{
    /// Энергобаланс игрока: генераторы производят, потребители требуют.
    /// При дефиците все здания-потребители останавливаются до восстановления баланса.
    public sealed class EnergySystem : ISimSystem
    {
        private const int MaxPlayers = 4;

        private readonly BuildingDefinitionCatalog _catalog;
        private readonly int[] _production = new int[MaxPlayers];
        private readonly int[] _consumption = new int[MaxPlayers];

        public EnergySystem(BuildingDefinitionCatalog catalog)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public int GetProduction(int player)
        {
            ValidatePlayer(player);
            return _production[player];
        }

        public int GetConsumption(int player)
        {
            ValidatePlayer(player);
            return _consumption[player];
        }

        public bool IsPowered(int player)
        {
            ValidatePlayer(player);
            return _production[player] >= _consumption[player];
        }

        public void Tick(World world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            for (int i = 0; i < MaxPlayers; i++)
            {
                _production[i] = 0;
                _consumption[i] = 0;
            }

            ReadOnlySpan<BuildingState> buildings = world.Buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState building = buildings[i];
                if (!building.IsAlive || !building.IsConstructed)
                {
                    continue;
                }

                BuildingDefinition definition = _catalog.Get(building.DefinitionIndex);
                _production[building.OwnerPlayer] += definition.EnergyProduction;
                _consumption[building.OwnerPlayer] += definition.EnergyConsumption;
            }

            for (int i = 0; i < MaxPlayers; i++)
            {
                _production[i] = (int)Math.Round(
                    _production[i]
                        * world.Modifiers.GetEnergyProductionMultiplier(i));
            }

            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState snapshot = buildings[i];
                if (!snapshot.IsAlive)
                {
                    continue;
                }

                ref BuildingState building = ref world.GetBuildingRef(snapshot.Id);
                if (!building.IsConstructed)
                {
                    building.IsPowered = true;
                    continue;
                }

                BuildingDefinition definition = _catalog.Get(building.DefinitionIndex);
                building.IsPowered = definition.EnergyConsumption <= 0
                    || _production[building.OwnerPlayer]
                        >= _consumption[building.OwnerPlayer];
            }
        }

        private static void ValidatePlayer(int player)
        {
            if (player < 0 || player >= MaxPlayers)
            {
                throw new ArgumentOutOfRangeException(nameof(player));
            }
        }
    }
}

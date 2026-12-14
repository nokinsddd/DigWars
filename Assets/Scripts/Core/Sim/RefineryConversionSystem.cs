using System;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Постепенно перерабатывает буферы зданий в баланс игрока.
    public sealed class RefineryConversionSystem : ISimSystem
    {
        private readonly BuildingDefinitionCatalog _catalog;

        public RefineryConversionSystem(BuildingDefinitionCatalog catalog)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public void Tick(World world)
        {
            ReadOnlySpan<BuildingState> buildings = world.Buildings;

            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState snapshot = buildings[i];
                if (!snapshot.IsAlive
                    || !snapshot.IsConstructed
                    || !snapshot.IsPowered)
                {
                    continue;
                }

                BuildingDefinition definition = _catalog.Get(snapshot.DefinitionIndex);
                if (definition.ConversionPerSecond <= 0f)
                {
                    continue;
                }

                if (definition.Type != BuildingType.SupplyDepot
                    && world.Pipes != null
                    && !world.Pipes.IsConnected(
                        snapshot.OwnerPlayer,
                        snapshot.CellX,
                        snapshot.CellY))
                {
                    continue;
                }

                ref BuildingState building = ref world.GetBuildingRef(snapshot.Id);
                float pumpBonus = GetPumpStationBonus(world, snapshot);
                float conversionPerSecond = definition.ConversionPerSecond
                    * world.Modifiers.GetRefinerySpeedMultiplier(
                        building.OwnerPlayer)
                    * (1f + pumpBonus);
                Convert(
                    ref building.BufferGold,
                    ref building.GoldConversionAccumulator,
                    world,
                    building.OwnerPlayer,
                    ResourceType.Gold,
                    conversionPerSecond);
                Convert(
                    ref building.BufferMetal,
                    ref building.MetalConversionAccumulator,
                    world,
                    building.OwnerPlayer,
                    ResourceType.Metal,
                    conversionPerSecond);
            }
        }

        private float GetPumpStationBonus(World world, BuildingState target)
        {
            float bonus = 0f;
            ReadOnlySpan<BuildingState> buildings = world.Buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState candidate = buildings[i];
                if (!candidate.IsAlive
                    || !candidate.IsConstructed
                    || !candidate.IsPowered
                    || candidate.OwnerPlayer != target.OwnerPlayer)
                {
                    continue;
                }

                BuildingDefinition definition = _catalog.Get(candidate.DefinitionIndex);
                if (definition.Type != BuildingType.PumpStation
                    || definition.AuraRadiusCells <= 0f
                    || definition.AuraRefinerySpeedBonus <= 0f)
                {
                    continue;
                }

                if (TerrainHex.Distance(
                        candidate.CellX,
                        candidate.CellY,
                        target.CellX,
                        target.CellY) <= definition.AuraRadiusCells)
                {
                    bonus += definition.AuraRefinerySpeedBonus;
                }
            }

            return bonus;
        }

        private static void Convert(
            ref int buffer,
            ref float accumulator,
            World world,
            int ownerPlayer,
            ResourceType resourceType,
            float conversionPerSecond)
        {
            if (buffer <= 0)
            {
                accumulator = 0f;
                return;
            }

            accumulator += conversionPerSecond * SimulationTime.TickSeconds;
            int whole = (int)accumulator;
            if (whole <= 0)
            {
                return;
            }

            int converted = Math.Min(whole, buffer);
            buffer -= converted;
            world.AddResource(ownerPlayer, resourceType, converted);
            accumulator -= converted;
        }
    }
}

using System;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Боевые инженеры: свободные рабочие без груза ремонтируют соседние
    /// повреждённые здания и технику, если технология даёт скорость ремонта.
    public sealed class WorkerRepairSystem : ISimSystem
    {
        private readonly UnitDefinitionCatalog _units;

        public WorkerRepairSystem(UnitDefinitionCatalog units)
        {
            _units = units ?? throw new ArgumentNullException(nameof(units));
        }

        public void Tick(World world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState worker = units[i];
                if (!worker.IsAlive
                    || worker.Order.HasOrder
                    || worker.CargoAmount > 0
                    || worker.Activity != UnitActivity.Idle
                    || worker.BehaviorMode == WorkerBehaviorMode.Manual)
                {
                    continue;
                }

                UnitDefinition definition = _units.Get(worker.DefinitionIndex);
                if (definition.Type != UnitType.Worker)
                {
                    continue;
                }

                float rate = world.Modifiers.GetWorkerRepairRate(worker.OwnerPlayer);
                if (rate <= 0f)
                {
                    continue;
                }

                float heal = rate * SimulationTime.TickSeconds;
                if (TryRepairBuilding(world, worker, heal))
                {
                    continue;
                }

                TryRepairVehicle(world, worker, heal);
            }
        }

        private static bool TryRepairBuilding(
            World world,
            UnitState worker,
            float heal)
        {
            ReadOnlySpan<BuildingState> buildings = world.Buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState building = buildings[i];
                if (!building.IsAlive
                    || !building.IsConstructed
                    || building.OwnerPlayer != worker.OwnerPlayer
                    || building.Health >= building.MaxHealth
                    || TerrainHex.Distance(
                        worker.CellX,
                        worker.CellY,
                        building.CellX,
                        building.CellY) > 1)
                {
                    continue;
                }

                ref BuildingState buildingRef = ref world.GetBuildingRef(building.Id);
                buildingRef.Health = Math.Min(buildingRef.MaxHealth, buildingRef.Health + heal);
                return true;
            }

            return false;
        }

        private bool TryRepairVehicle(World world, UnitState worker, float heal)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState candidate = units[i];
                if (!candidate.IsAlive
                    || candidate.Id == worker.Id
                    || candidate.OwnerPlayer != worker.OwnerPlayer
                    || candidate.Health >= candidate.MaxHealth
                    || TerrainHex.Distance(
                        worker.CellX,
                        worker.CellY,
                        candidate.CellX,
                        candidate.CellY) > 1)
                {
                    continue;
                }

                UnitDefinition definition = _units.Get(candidate.DefinitionIndex);
                if (!IsVehicle(definition.Type))
                {
                    continue;
                }

                ref UnitState unitRef = ref world.GetUnitRef(candidate.Id);
                unitRef.Health = Math.Min(unitRef.MaxHealth, unitRef.Health + heal);
                return true;
            }

            return false;
        }

        private static bool IsVehicle(UnitType type)
        {
            return type == UnitType.DrillingMachine
                || type == UnitType.SteamWalker
                || type == UnitType.SteamTank
                || type == UnitType.SteamBorer;
        }
    }
}

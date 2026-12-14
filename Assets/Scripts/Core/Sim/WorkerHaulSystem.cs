using System;
using System.Collections.Generic;
using PvpRts.Core.Economy;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Доставка груза рабочего на ближайшую станцию переработки.
    /// Рабочий с грузом без текущего приказа сам идёт к станции и разгружается.
    public sealed class WorkerHaulSystem : ISimSystem
    {
        private readonly TerrainGrid _grid;
        private readonly TerrainPathfinder _pathfinder;
        private readonly BuildingDefinitionCatalog _catalog;
        private readonly UnitDefinitionCatalog _units;
        private readonly DigDesignationSystem _designations;
        private readonly List<TerrainPathStep> _pathBuffer = new List<TerrainPathStep>(64);

        public WorkerHaulSystem(
            TerrainGrid grid,
            TerrainPathfinder pathfinder,
            BuildingDefinitionCatalog catalog,
            UnitDefinitionCatalog units,
            DigDesignationSystem designations = null)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _designations = designations;
        }

        public void Tick(World world)
        {
            ReadOnlySpan<UnitState> units = world.Units;

            for (int i = 0; i < units.Length; i++)
            {
                UnitState snapshot = units[i];
                if (!snapshot.IsAlive || snapshot.CargoAmount <= 0)
                {
                    continue;
                }

                if (snapshot.IsHauling)
                {
                    if (snapshot.Order.Type == UnitOrderType.Move)
                    {
                        continue;
                    }

                    if (snapshot.Order.HasOrder)
                    {
                        ref UnitState cancelled = ref world.GetUnitRef(snapshot.Id);
                        cancelled.IsHauling = false;
                        continue;
                    }

                    if (!TryDeposit(world, snapshot))
                    {
                        ref UnitState idle = ref world.GetUnitRef(snapshot.Id);
                        idle.IsHauling = false;
                    }

                    continue;
                }

                if (snapshot.Order.HasOrder)
                {
                    continue;
                }

                if (_designations != null
                    && _designations.HasCompatibleDesignation(world, snapshot))
                {
                    continue;
                }

                TryStartHaul(world, snapshot);
            }
        }

        private bool TryStartHaul(World world, UnitState unit)
        {
            UnitDefinition unitDefinition = _units.Get(unit.DefinitionIndex);
            bool[] blocked = world.Occupancy != null
                ? world.Occupancy.GetBlockedMask(unitDefinition.Size)
                : null;
            int bestDistance = int.MaxValue;
            int standX = -1;
            int standY = -1;

            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                BuildingDefinition definition = _catalog.Get(building.DefinitionIndex);
                if (!definition.IsResourceDropOff
                    || building.OwnerPlayer != unit.OwnerPlayer
                    || !building.IsAlive
                    || building.BufferGold + building.BufferMetal >= definition.BufferCapacity)
                {
                    continue;
                }

                if (definition.Type != BuildingType.SupplyDepot
                    && world.Pipes != null
                    && !world.Pipes.IsConnected(
                        unit.OwnerPlayer,
                        building.CellX,
                        building.CellY))
                {
                    continue;
                }

                for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
                {
                    _grid.GetNeighbor(
                        building.CellX,
                        building.CellY,
                        direction,
                        out int candidateX,
                        out int candidateY);
                    if (!_grid.IsWalkable(candidateX, candidateY))
                    {
                        continue;
                    }

                    if (!_pathfinder.FindPath(
                            unit.CellX,
                            unit.CellY,
                            candidateX,
                            candidateY,
                            _pathBuffer,
                            blocked))
                    {
                        continue;
                    }

                    if (_pathBuffer.Count >= bestDistance)
                    {
                        continue;
                    }

                    bestDistance = _pathBuffer.Count;
                    standX = candidateX;
                    standY = candidateY;
                }
            }

            if (standX < 0)
            {
                return false;
            }

            ref UnitState unitRef = ref world.GetUnitRef(unit.Id);
            unitRef.Order = new UnitOrder(UnitOrderType.Move, standX, standY);
            unitRef.PreviousOrder = UnitOrder.None;
            unitRef.IsHauling = true;
            return true;
        }

        private bool TryDeposit(World world, UnitState unit)
        {
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                BuildingDefinition definition = _catalog.Get(building.DefinitionIndex);
                if (!definition.IsResourceDropOff
                    || building.OwnerPlayer != unit.OwnerPlayer
                    || TerrainHex.Distance(
                        unit.CellX,
                        unit.CellY,
                        building.CellX,
                        building.CellY) > 1)
                {
                    continue;
                }

                if (definition.Type != BuildingType.SupplyDepot
                    && world.Pipes != null
                    && !world.Pipes.IsConnected(
                        unit.OwnerPlayer,
                        building.CellX,
                        building.CellY))
                {
                    continue;
                }

                int free = definition.BufferCapacity - building.BufferGold - building.BufferMetal;
                if (free <= 0)
                {
                    continue;
                }

                int amount = Math.Min(free, unit.CargoAmount);
                ref BuildingState buildingRef = ref world.GetBuildingRef(building.Id);
                if (unit.CargoType == ResourceType.Gold)
                {
                    buildingRef.BufferGold += amount;
                }
                else if (unit.CargoType == ResourceType.Metal)
                {
                    buildingRef.BufferMetal += amount;
                }
                else
                {
                    return false;
                }

                ref UnitState unitRef = ref world.GetUnitRef(unit.Id);
                unitRef.CargoAmount -= amount;
                if (unitRef.CargoAmount <= 0)
                {
                    unitRef.CargoAmount = 0;
                    unitRef.CargoType = ResourceType.None;
                }

                unitRef.IsHauling = false;
                if (unitRef.CargoAmount <= 0)
                {
                    unitRef.Order = UnitOrder.None;
                    unitRef.PreviousOrder = UnitOrder.None;
                    unitRef.Activity = UnitActivity.Idle;
                    unitRef.TargetCellX = 0;
                    unitRef.TargetCellY = 0;
                    unitRef.PathIndex = 0;
                    unitRef.MoveProgress = 0f;
                    unitRef.IsTunneling = false;
                    unitRef.DigCellX = -1;
                    unitRef.DigCellY = -1;
                    if (_designations != null)
                    {
                        WorkerBehaviorMode mode = unitRef.BehaviorMode;
                        bool resumed = false;
                        UnitOrder assigned = unitRef.AssignedDigOrder;
                        if (assigned.Type == UnitOrderType.Dig)
                        {
                            resumed = _designations.TryAssignUnit(
                                world,
                                unit.Id,
                                assigned.CellX,
                                assigned.CellY);
                        }

                        if (!resumed)
                        {
                            world.GetUnitRef(unit.Id).AssignedDigOrder =
                                UnitOrder.None;
                            if (mode == WorkerBehaviorMode.Autonomous)
                            {
                                _designations.TryAssignNearestTask(
                                    world,
                                    unit.Id);
                            }
                        }
                    }
                }

                return true;
            }

            return false;
        }
    }
}

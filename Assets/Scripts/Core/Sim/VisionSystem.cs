using System;
using System.Collections.Generic;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;

namespace PvpRts.Core.Sim
{
    /// Пересчитывает видимость каждого игрока по живым юнитам и зданиям.
    /// Радиус обзора берётся из определений; линия видимости в MVP не учитывается,
    /// поэтому туман — круг по гексам вокруг источника света.
    public sealed class VisionSystem : ISimSystem
    {
        private readonly TerrainGrid _grid;
        private readonly FogOfWar _fog;
        private readonly UnitDefinitionCatalog _units;
        private readonly BuildingDefinitionCatalog _buildings;
        private readonly bool[] _visibleMask;
        private readonly List<int> _markedCells = new List<int>(256);
        private const int MaxFlares = 16;
        private struct ActiveFlare
        {
            public int Player;
            public int CellX;
            public int CellY;
            public float RadiusCells;
            public float RemainingSeconds;
        }

        private readonly ActiveFlare[] _flares = new ActiveFlare[MaxFlares];
        private readonly float[] _flareCooldown = new float[FogOfWar.PlayerCapacity];
        private int _flareCount;

        public FogOfWar Fog
        {
            get { return _fog; }
        }

        public VisionSystem(
            TerrainGrid grid,
            FogOfWar fog,
            UnitDefinitionCatalog units,
            BuildingDefinitionCatalog buildings)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            _visibleMask = new bool[grid.CellCount];
        }

        public int ActiveFlareCount
        {
            get { return _flareCount; }
        }

        public float GetFlareCooldownRemaining(int player)
        {
            if (player < 0 || player >= _fog.PlayerCount)
            {
                return 0f;
            }

            return _flareCooldown[player];
        }

        public bool TryLaunchFlare(
            World world,
            int player,
            int cellX,
            int cellY,
            float radiusCells,
            float durationSeconds,
            float cooldownSeconds)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (player < 0
                || player >= _fog.PlayerCount
                || !_grid.InBounds(cellX, cellY)
                || radiusCells <= 0f
                || durationSeconds <= 0f
                || cooldownSeconds < 0f
                || _flareCooldown[player] > 0f
                || _flareCount >= MaxFlares
                || !HasSupportNear(world, player, cellX, cellY, 12))
            {
                return false;
            }

            _flares[_flareCount] = new ActiveFlare
            {
                Player = player,
                CellX = cellX,
                CellY = cellY,
                RadiusCells = radiusCells,
                RemainingSeconds = durationSeconds
            };
            _flareCount++;
            _flareCooldown[player] = cooldownSeconds;
            return true;
        }

        public void Tick(World world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            for (int player = 0; player < _fog.PlayerCount; player++)
            {
                if (_flareCooldown[player] > 0f)
                {
                    _flareCooldown[player] = Math.Max(
                        0f,
                        _flareCooldown[player] - SimulationTime.TickSeconds);
                }

                MarkUnits(world, player);
                MarkBuildings(world, player);
                MarkFlares(player);
                _fog.ApplyVisibility(player, _visibleMask, _markedCells);
            }
        }

        private void MarkUnits(World world, int player)
        {
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitState unit = world.GetUnitAt(i);
                if (!unit.IsAlive || unit.OwnerPlayer != player)
                {
                    continue;
                }

                if ((uint)unit.DefinitionIndex >= (uint)_units.Count)
                {
                    continue;
                }

                UnitDefinition definition = _units.Get(unit.DefinitionIndex);
                MarkCircle(
                    unit.CellX,
                    unit.CellY,
                    definition.SightRadiusCells
                        + world.Modifiers.GetSightRadiusBonus(player));
            }
        }

        private void MarkBuildings(World world, int player)
        {
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                if (!building.IsAlive || building.OwnerPlayer != player)
                {
                    continue;
                }

                if ((uint)building.DefinitionIndex >= (uint)_buildings.Count)
                {
                    continue;
                }

                BuildingDefinition definition = _buildings.Get(building.DefinitionIndex);
                MarkCircle(
                    building.CellX,
                    building.CellY,
                    definition.SightRadiusCells
                        + world.Modifiers.GetSightRadiusBonus(player));
            }
        }

        private void MarkFlares(int player)
        {
            for (int i = _flareCount - 1; i >= 0; i--)
            {
                ActiveFlare flare = _flares[i];
                if (flare.Player != player)
                {
                    continue;
                }

                MarkCircle(flare.CellX, flare.CellY, flare.RadiusCells);
                flare.RemainingSeconds -= SimulationTime.TickSeconds;
                if (flare.RemainingSeconds <= 0f)
                {
                    _flareCount--;
                    _flares[i] = _flares[_flareCount];
                }
                else
                {
                    _flares[i] = flare;
                }
            }
        }

        private static bool HasSupportNear(
            World world,
            int player,
            int cellX,
            int cellY,
            int maxDistance)
        {
            ReadOnlySpan<UnitState> units = world.Units;
            for (int i = 0; i < units.Length; i++)
            {
                UnitState unit = units[i];
                if (unit.IsAlive
                    && unit.OwnerPlayer == player
                    && TerrainHex.Distance(unit.CellX, unit.CellY, cellX, cellY)
                        <= maxDistance)
                {
                    return true;
                }
            }

            ReadOnlySpan<BuildingState> buildings = world.Buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BuildingState building = buildings[i];
                if (building.IsAlive
                    && building.OwnerPlayer == player
                    && TerrainHex.Distance(
                        building.CellX,
                        building.CellY,
                        cellX,
                        cellY) <= maxDistance)
                {
                    return true;
                }
            }

            return false;
        }

        private void MarkCircle(int centerX, int centerY, float radiusCells)
        {
            if (radiusCells <= 0f || float.IsNaN(radiusCells))
            {
                return;
            }

            int radius = (int)Math.Ceiling(radiusCells);
            int minY = Math.Max(0, centerY - radius);
            int maxY = Math.Min(_grid.Height - 1, centerY + radius);
            int minX = Math.Max(0, centerX - radius);
            int maxX = Math.Min(_grid.Width - 1, centerX + radius);

            for (int y = minY; y <= maxY; y++)
            {
                int rowOffset = y * _grid.Width;
                for (int x = minX; x <= maxX; x++)
                {
                    if (TerrainHex.Distance(centerX, centerY, x, y) > radiusCells)
                    {
                        continue;
                    }

                    int cell = rowOffset + x;
                    if (_visibleMask[cell])
                    {
                        continue;
                    }

                    _visibleMask[cell] = true;
                    _markedCells.Add(cell);
                }
            }
        }
    }
}

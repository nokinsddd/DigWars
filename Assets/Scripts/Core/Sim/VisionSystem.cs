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

        public void Tick(World world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            for (int player = 0; player < _fog.PlayerCount; player++)
            {
                MarkUnits(world, player);
                MarkBuildings(world, player);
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

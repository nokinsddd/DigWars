using System;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Пересчитывает занятость клеток перед движением и назначением работ.
    public sealed class OccupancySystem : ISimSystem
    {
        private readonly TerrainGrid _grid;
        private readonly UnitDefinitionCatalog _units;
        private readonly BuildingDefinitionCatalog _buildings;

        public OccupancySystem(
            TerrainGrid grid,
            UnitDefinitionCatalog units,
            BuildingDefinitionCatalog buildings = null)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _buildings = buildings;
        }

        public void Tick(World world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (world.Occupancy == null)
            {
                world.InitializeOccupancy(_grid);
            }

            world.Occupancy.Rebuild(world, _units, _buildings);
        }
    }
}

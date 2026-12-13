using System;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// <summary>
    /// Пересчитывает занятость клеток перед движением и назначением работ.
    /// </summary>
    public sealed class OccupancySystem : ISimSystem
    {
        private readonly TerrainGrid _grid;
        private readonly UnitDefinitionCatalog _units;

        public OccupancySystem(TerrainGrid grid, UnitDefinitionCatalog units)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _units = units ?? throw new ArgumentNullException(nameof(units));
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

            world.Occupancy.Rebuild(world, _units);
        }
    }
}

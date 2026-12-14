using System;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Sim
{
    /// Пересчитывает связность трубной сети перед экономикой и доставкой.
    public sealed class PipeSystem : ISimSystem
    {
        private readonly TerrainGrid _grid;
        private readonly BuildingDefinitionCatalog _buildings;

        public PipeSystem(
            TerrainGrid grid,
            BuildingDefinitionCatalog buildings = null)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _buildings = buildings;
        }

        public void Tick(World world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (world.Pipes == null)
            {
                world.InitializePipes(_grid);
            }

            world.Pipes.Rebuild(world, _buildings);
        }
    }
}

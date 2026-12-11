using System;
using System.Collections.Generic;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Результат генерации: сетка, стартовые точки и сид.
    /// </summary>
    public sealed class TerrainMap
    {
        public TerrainGrid Grid { get; }
        public IReadOnlyList<TerrainSpawn> Spawns { get; }
        public int Seed { get; }

        public TerrainMap(TerrainGrid grid, IReadOnlyList<TerrainSpawn> spawns, int seed)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            Spawns = spawns ?? throw new ArgumentNullException(nameof(spawns));
            Seed = seed;
        }
    }
}

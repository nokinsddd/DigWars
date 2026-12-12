using System;
using System.Collections.Generic;
using PvpRts.Core.Sim;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Пути юнитов по индексу сущности. Списки переиспользуются между приказами,
    /// поэтому маршрут не аллоцируется заново на каждый тик.
    /// </summary>
    public sealed class UnitPathStore
    {
        private List<TerrainPathStep>[] _paths;

        public UnitPathStore(int capacity = 256)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _paths = new List<TerrainPathStep>[capacity];
        }

        public List<TerrainPathStep> GetPath(EntityId id)
        {
            if (id.Index < 0)
            {
                throw new ArgumentException("Entity id is invalid.", nameof(id));
            }

            EnsureCapacity(id.Index + 1);
            List<TerrainPathStep> path = _paths[id.Index];
            if (path == null)
            {
                path = new List<TerrainPathStep>(64);
                _paths[id.Index] = path;
            }

            return path;
        }

        public IReadOnlyList<TerrainPathStep> ReadOnlyPath(EntityId id)
        {
            if (id.Index < 0 || id.Index >= _paths.Length)
            {
                return Array.Empty<TerrainPathStep>();
            }

            return _paths[id.Index] ?? (IReadOnlyList<TerrainPathStep>)Array.Empty<TerrainPathStep>();
        }

        public void Clear(EntityId id)
        {
            if (id.Index >= 0 && id.Index < _paths.Length && _paths[id.Index] != null)
            {
                _paths[id.Index].Clear();
            }
        }

        private void EnsureCapacity(int required)
        {
            if (required <= _paths.Length)
            {
                return;
            }

            int capacity = _paths.Length;
            while (capacity < required)
            {
                capacity *= 2;
            }

            Array.Resize(ref _paths, capacity);
        }
    }
}

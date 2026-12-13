using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;
using UnityEngine;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Чанковый рендер террейна. Перестраивает только те чанки, у которых изменилась
    /// версия террейна или тумана войны. Меши содержат MeshCollider — по ним работают
    /// клики в песочнице.
    /// </summary>
    public sealed class TerrainChunkRenderer
    {
        private sealed class ChunkView
        {
            public GameObject GameObject;
            public MeshFilter Filter;
            public MeshCollider Collider;
            public Mesh Mesh;
            public int Version = -1;
            public int FogVersion = -1;
            public int ChunkX;
            public int ChunkY;
        }

        private TerrainGrid _grid;
        private FogOfWar _fog;
        private ChunkView[] _chunks;
        private int _player = -1;
        private int _refreshCursor;
        private bool _suppressRebuildLog;

        public void Initialize(
            TerrainGrid grid,
            Material material,
            Transform parent,
            FogOfWar fog)
        {
            _grid = grid;
            _fog = fog;

            var root = new GameObject("Terrain Chunks");
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            SandboxDebug.Log(
                $"Chunks: {grid.ChunkCountX}x{grid.ChunkCountY}, size {grid.ChunkSize} cells");
            _suppressRebuildLog = true;

            int chunkCount = grid.ChunkCountX * grid.ChunkCountY;
            _chunks = new ChunkView[chunkCount];
            int index = 0;

            for (int y = 0; y < grid.ChunkCountY; y++)
            {
                for (int x = 0; x < grid.ChunkCountX; x++)
                {
                    var chunkObject = new GameObject($"Chunk {x}_{y}");
                    chunkObject.transform.SetParent(root.transform, false);

                    var filter = chunkObject.AddComponent<MeshFilter>();
                    var renderer = chunkObject.AddComponent<MeshRenderer>();
                    var collider = chunkObject.AddComponent<MeshCollider>();

                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;

                    _chunks[index++] = new ChunkView
                    {
                        GameObject = chunkObject,
                        Filter = filter,
                        Collider = collider,
                        ChunkX = x,
                        ChunkY = y
                    };
                }
            }

            RefreshDirtyChunks(int.MaxValue, 0);
            _suppressRebuildLog = false;
            SandboxDebug.Log("Terrain chunks ready");
        }

        public void RefreshDirtyChunks(int maxPerFrame, int player)
        {
            if (_grid == null || _chunks == null || maxPerFrame <= 0)
            {
                return;
            }

            if (player != _player)
            {
                _player = player;
                for (int i = 0; i < _chunks.Length; i++)
                {
                    _chunks[i].Version = -1;
                    _chunks[i].FogVersion = -1;
                }
            }

            int rebuilt = 0;
            int start = _refreshCursor;
            for (int step = 0; step < _chunks.Length; step++)
            {
                int index = (start + step) % _chunks.Length;
                ChunkView chunk = _chunks[index];
                int version = _grid.GetChunkVersion(chunk.ChunkX, chunk.ChunkY);
                int fogVersion = _fog != null
                    ? _fog.GetChunkVersion(player, chunk.ChunkX, chunk.ChunkY)
                    : 0;
                if (chunk.Version == version && chunk.FogVersion == fogVersion)
                {
                    continue;
                }

                RebuildChunk(chunk);
                chunk.Version = version;
                chunk.FogVersion = fogVersion;
                rebuilt++;

                if (!_suppressRebuildLog)
                {
                    SandboxDebug.Log(
                        $"Chunk {chunk.ChunkX}_{chunk.ChunkY} rebuilt (v{version}, verts {chunk.Mesh.vertexCount})");
                }

                if (rebuilt >= maxPerFrame)
                {
                    _refreshCursor = (index + 1) % _chunks.Length;
                    break;
                }
            }

            if (rebuilt < maxPerFrame)
            {
                _refreshCursor = 0;
            }
        }

        public void Dispose()
        {
            if (_chunks == null)
            {
                return;
            }

            for (int i = 0; i < _chunks.Length; i++)
            {
                ChunkView chunk = _chunks[i];
                if (chunk.Mesh != null)
                {
                    DestroyObject(chunk.Mesh);
                }

                if (chunk.GameObject != null)
                {
                    DestroyObject(chunk.GameObject);
                }
            }

            _chunks = null;
            _grid = null;
            _fog = null;
        }

        private void RebuildChunk(ChunkView chunk)
        {
            Mesh mesh = TerrainMeshBuilder.BuildChunk(
                _grid,
                chunk.ChunkX,
                chunk.ChunkY,
                _fog,
                _player);
            mesh.hideFlags = HideFlags.DontSave;

            chunk.Filter.sharedMesh = null;
            chunk.Collider.sharedMesh = null;

            if (chunk.Mesh != null)
            {
                DestroyObject(chunk.Mesh);
            }

            chunk.Mesh = mesh;
            chunk.Filter.sharedMesh = mesh;
            chunk.Collider.sharedMesh = mesh;
        }

        private static void DestroyObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}

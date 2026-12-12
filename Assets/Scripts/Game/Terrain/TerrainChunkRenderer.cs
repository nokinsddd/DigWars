using PvpRts.Core.Terrain;
using UnityEngine;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Чанковый рендер террейна. Перестраивает только те чанки, у которых изменилась версия.
    /// Меши содержат MeshCollider — по ним работают клики в песочнице.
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
            public int ChunkX;
            public int ChunkY;
        }

        private TerrainGrid _grid;
        private ChunkView[] _chunks;
        private bool _suppressRebuildLog;

        public void Initialize(TerrainGrid grid, Material material, Transform parent)
        {
            _grid = grid;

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

            RefreshDirtyChunks(int.MaxValue);
            _suppressRebuildLog = false;
            SandboxDebug.Log("Terrain chunks ready");
        }

        public void RefreshDirtyChunks(int maxPerFrame)
        {
            if (_grid == null || _chunks == null || maxPerFrame <= 0)
            {
                return;
            }

            int rebuilt = 0;
            for (int i = 0; i < _chunks.Length; i++)
            {
                ChunkView chunk = _chunks[i];
                int version = _grid.GetChunkVersion(chunk.ChunkX, chunk.ChunkY);
                if (chunk.Version == version)
                {
                    continue;
                }

                RebuildChunk(chunk);
                chunk.Version = version;
                rebuilt++;

                if (!_suppressRebuildLog)
                {
                    SandboxDebug.Log(
                        $"Chunk {chunk.ChunkX}_{chunk.ChunkY} rebuilt (v{version}, verts {chunk.Mesh.vertexCount})");
                }

                if (rebuilt >= maxPerFrame)
                {
                    break;
                }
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
        }

        private void RebuildChunk(ChunkView chunk)
        {
            Mesh mesh = TerrainMeshBuilder.BuildChunk(_grid, chunk.ChunkX, chunk.ChunkY);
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

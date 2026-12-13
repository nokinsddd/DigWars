using System;
using System.Collections.Generic;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;
using UnityEngine;
using UnityEngine.Rendering;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Полупрозрачный слой тумана над неисследованными клетками. Плоские
    /// гексы скрывают рельеф, но пропускают силуэты юнитов; ZTest Always
    /// рисует слой поверх террейна и юнитов, не ломаясь о depth buffer.
    /// </summary>
    public sealed class TerrainFogOverlay
    {
        private const float TopOffset = 0.1f;
        private static readonly Color32 FogColor = new Color32(28, 32, 40, 185);

        private sealed class ChunkView
        {
            public GameObject GameObject;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public Mesh Mesh;
            public int FogVersion = -1;
            public int TerrainVersion = -1;
            public int ChunkX;
            public int ChunkY;
        }

        private TerrainGrid _grid;
        private FogOfWar _fog;
        private ChunkView[] _chunks;
        private Material _material;
        private int _player = -1;

        public void Initialize(TerrainGrid grid, FogOfWar fog, Transform parent)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));

            var root = new GameObject("Fog Overlay");
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            Shader shader = Shader.Find("PvpRts/FogOverlay");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            _material = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };

            int chunkCount = grid.ChunkCountX * grid.ChunkCountY;
            _chunks = new ChunkView[chunkCount];
            int index = 0;
            for (int y = 0; y < grid.ChunkCountY; y++)
            {
                for (int x = 0; x < grid.ChunkCountX; x++)
                {
                    var chunkObject = new GameObject($"Fog Chunk {x}_{y}");
                    chunkObject.transform.SetParent(root.transform, false);

                    var filter = chunkObject.AddComponent<MeshFilter>();
                    var renderer = chunkObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = _material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.enabled = false;

                    _chunks[index++] = new ChunkView
                    {
                        GameObject = chunkObject,
                        Filter = filter,
                        Renderer = renderer,
                        ChunkX = x,
                        ChunkY = y
                    };
                }
            }
        }

        public void RefreshDirtyChunks(int player, int maxPerFrame)
        {
            if (_grid == null || _fog == null || _chunks == null || maxPerFrame <= 0)
            {
                return;
            }

            if (player < 0 || player >= _fog.PlayerCount)
            {
                return;
            }

            if (player != _player)
            {
                _player = player;
                for (int i = 0; i < _chunks.Length; i++)
                {
                    _chunks[i].FogVersion = -1;
                    _chunks[i].TerrainVersion = -1;
                }
            }

            int rebuilt = 0;
            for (int i = 0; i < _chunks.Length; i++)
            {
                ChunkView chunk = _chunks[i];
                int fogVersion = _fog.GetChunkVersion(
                    player,
                    chunk.ChunkX,
                    chunk.ChunkY);
                int terrainVersion = _grid.GetChunkVersion(
                    chunk.ChunkX,
                    chunk.ChunkY);
                if (chunk.FogVersion == fogVersion
                    && chunk.TerrainVersion == terrainVersion)
                {
                    continue;
                }

                RebuildChunk(chunk, player);
                chunk.FogVersion = fogVersion;
                chunk.TerrainVersion = terrainVersion;

                rebuilt++;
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

            DestroyObject(_material);
            _chunks = null;
            _grid = null;
            _fog = null;
        }

        private void RebuildChunk(ChunkView chunk, int player)
        {
            _grid.GetChunkBounds(
                chunk.ChunkX,
                chunk.ChunkY,
                out int minX,
                out int minY,
                out int maxX,
                out int maxY);

            var vertices = new List<Vector3>(1024 * 6);
            var triangles = new List<int>(1024 * 24);
            var colors = new List<Color32>(1024 * 6);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (_fog.GetState(player, x, y) != FogState.Unexplored)
                    {
                        continue;
                    }

                    TerrainCellType type = _grid.GetCell(x, y);
                    float height = TerrainPreviewHeights.GetTopHeight(type);
                    AddHexTop(vertices, triangles, colors, x, y, height);

                    if (type != TerrainCellType.Empty)
                    {
                        AddHexSides(vertices, triangles, colors, x, y, height);
                    }
                }
            }

            if (chunk.Mesh != null)
            {
                DestroyObject(chunk.Mesh);
                chunk.Mesh = null;
                chunk.Filter.sharedMesh = null;
            }

            if (vertices.Count == 0)
            {
                chunk.Renderer.enabled = false;
                return;
            }

            var mesh = new Mesh
            {
                name = $"Fog Chunk {chunk.ChunkX}_{chunk.ChunkY}",
                indexFormat = IndexFormat.UInt32,
                hideFlags = HideFlags.DontSave
            };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            chunk.Mesh = mesh;
            chunk.Filter.sharedMesh = mesh;
            chunk.Renderer.enabled = true;
        }

        private void AddHexTop(
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            int cellX,
            int cellY,
            float height)
        {
            float centerX = _grid.CellToWorldX(cellX, cellY);
            float centerZ = _grid.CellToWorldZ(cellX, cellY);
            float top = height + TopOffset;
            int start = vertices.Count;

            for (int corner = 0; corner < 6; corner++)
            {
                TerrainHex.GetCornerOffset(corner, out float dx, out float dz);
                vertices.Add(new Vector3(
                    centerX + dx * _grid.CellSize,
                    top,
                    centerZ + dz * _grid.CellSize));
                colors.Add(FogColor);
            }

            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 1);
            triangles.Add(start);
            triangles.Add(start + 3);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 4);
            triangles.Add(start + 3);
            triangles.Add(start);
            triangles.Add(start + 5);
            triangles.Add(start + 4);
        }

        private void AddHexSides(
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            int cellX,
            int cellY,
            float height)
        {
            float centerX = _grid.CellToWorldX(cellX, cellY);
            float centerZ = _grid.CellToWorldZ(cellX, cellY);
            float top = height + TopOffset;

            for (int side = 0; side < 6; side++)
            {
                _grid.GetNeighborForSide(
                    cellX,
                    cellY,
                    side,
                    out int neighborX,
                    out int neighborY);

                if (!TryGetSideBottom(
                        neighborX,
                        neighborY,
                        height,
                        out float bottom))
                {
                    continue;
                }

                TerrainHex.GetCornerOffset(side, out float ax, out float az);
                TerrainHex.GetCornerOffset((side + 1) % 6, out float bx, out float bz);

                AddQuad(
                    vertices,
                    triangles,
                    colors,
                    new Vector3(
                        centerX + bx * _grid.CellSize,
                        bottom,
                        centerZ + bz * _grid.CellSize),
                    new Vector3(
                        centerX + ax * _grid.CellSize,
                        bottom,
                        centerZ + az * _grid.CellSize),
                    new Vector3(
                        centerX + ax * _grid.CellSize,
                        top,
                        centerZ + az * _grid.CellSize),
                    new Vector3(
                        centerX + bx * _grid.CellSize,
                        top,
                        centerZ + bz * _grid.CellSize));
            }
        }

        private bool TryGetSideBottom(
            int neighborX,
            int neighborY,
            float height,
            out float bottom)
        {
            bottom = 0f;
            if (!_grid.InBounds(neighborX, neighborY))
            {
                return true;
            }

            TerrainCellType neighbor = _grid.GetCell(neighborX, neighborY);
            if (neighbor == TerrainCellType.Empty)
            {
                return true;
            }

            float neighborHeight = TerrainPreviewHeights.GetTopHeight(neighbor);
            if (neighborHeight >= height)
            {
                return false;
            }

            bottom = neighborHeight;
            return true;
        }

        private static void AddQuad(
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            colors.Add(FogColor);
            colors.Add(FogColor);
            colors.Add(FogColor);
            colors.Add(FogColor);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(target);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}

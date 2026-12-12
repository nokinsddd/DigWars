using System.Collections.Generic;
using PvpRts.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Подсветка клеток, назначенных на раскопку.
    /// </summary>
    public sealed class TerrainDigOverlay
    {
        private GameObject _root;
        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Material _material;
        private Color32 _color;
        private float _heightOffset;

        public void Initialize(Transform parent, Color32 color, float heightOffset = 0.08f)
        {
            _color = color;
            _heightOffset = heightOffset;
            _root = new GameObject("Dig Designations");
            _root.transform.SetParent(parent, false);

            _filter = _root.AddComponent<MeshFilter>();
            _renderer = _root.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;

            Shader shader = Shader.Find("PvpRts/TerrainVertexColor");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            _material = new Material(shader)
            {
                hideFlags = HideFlags.DontSave
            };
            _renderer.sharedMaterial = _material;
        }

        public void Refresh(TerrainGrid grid, IReadOnlyList<int> cells)
        {
            if (cells == null || cells.Count == 0)
            {
                Clear();
                return;
            }

            var vertices = new List<Vector3>(cells.Count * 6);
            var triangles = new List<int>(cells.Count * 24);
            var colors = new List<Color32>(cells.Count * 6);
            // Небольшой зазор, чтобы соседние подсвеченные гексы не сливались в пятно.
            float radius = grid.CellSize * 0.9f;

            for (int i = 0; i < cells.Count; i++)
            {
                int cell = cells[i];
                int x = cell % grid.Width;
                int y = cell / grid.Width;
                TerrainCellType type = grid.GetCell(x, y);
                if (type == TerrainCellType.Empty)
                {
                    continue;
                }

                float height = TerrainPreviewHeights.GetTopHeight(type) + _heightOffset;
                float centerX = grid.CellToWorldX(x, y);
                float centerZ = grid.CellToWorldZ(x, y);

                int start = vertices.Count;
                for (int corner = 0; corner < 6; corner++)
                {
                    TerrainHex.GetCornerOffset(corner, out float dx, out float dz);
                    vertices.Add(new Vector3(
                        centerX + dx * radius,
                        height,
                        centerZ + dz * radius));
                    colors.Add(_color);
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

            if (vertices.Count == 0)
            {
                Clear();
                return;
            }

            var mesh = new Mesh
            {
                name = "Dig Designations",
                indexFormat = IndexFormat.UInt32
            };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.hideFlags = HideFlags.DontSave;

            if (_mesh != null)
            {
                DestroyObject(_mesh);
            }

            _mesh = mesh;
            _filter.sharedMesh = mesh;
            _renderer.enabled = true;
        }

        public void Clear()
        {
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }

        public void Dispose()
        {
            if (_mesh != null)
            {
                DestroyObject(_mesh);
                _mesh = null;
            }

            DestroyObject(_material);
            DestroyObject(_root);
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

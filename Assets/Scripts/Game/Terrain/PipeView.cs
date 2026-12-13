using System.Collections.Generic;
using PvpRts.Core.Sim;
using PvpRts.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace PvpRts.Game.Terrain
{
    /// Визуализация трубной сети: стальные отрезки и латунные стыки.
    public sealed class PipeView
    {
        private static readonly Color32 Steel = new Color32(74, 90, 96, 255);
        private static readonly Color32 Brass = new Color32(190, 130, 45, 255);
        private static readonly Color32 Disconnected = new Color32(135, 55, 45, 255);

        private GameObject _root;
        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Material _material;
        private int _version = -1;
        private int _owner = -1;
        private int _buildingSignature = -1;

        public void Initialize(Transform parent)
        {
            _root = new GameObject("Pipes");
            if (parent != null)
            {
                _root.transform.SetParent(parent, false);
            }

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

        public void Refresh(TerrainGrid grid, World world, int owner)
        {
            if (grid == null || world == null || world.Pipes == null)
            {
                Clear();
                return;
            }

            int signature = 17;
            for (int i = 0; i < world.BuildingCount; i++)
            {
                BuildingState building = world.GetBuildingAt(i);
                if (!building.IsAlive
                    || (building.Type != BuildingType.MainBase
                        && building.Type != BuildingType.Refinery))
                {
                    continue;
                }

                signature = signature * 31 + building.Id.Index * 7
                    + (building.IsConstructed ? 1 : 0)
                    + building.OwnerPlayer * 13;
            }

            if (world.Pipes.Version == _version
                && owner == _owner
                && signature == _buildingSignature)
            {
                return;
            }

            _version = world.Pipes.Version;
            _owner = owner;
            _buildingSignature = signature;
            Rebuild(grid, world.Pipes, owner);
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
            }

            if (_root != null)
            {
                DestroyObject(_root);
            }

            DestroyObject(_material);
            _mesh = null;
            _filter = null;
            _renderer = null;
            _root = null;
        }

        private void Rebuild(TerrainGrid grid, PipeNetwork pipes, int owner)
        {
            var vertices = new List<Vector3>(512);
            var triangles = new List<int>(2048);
            var colors = new List<Color32>(512);

            float beamWidth = grid.CellSize * 0.1f;
            float beamHeight = grid.CellSize * 0.06f;
            float beamY = grid.CellSize * 0.03f;
            float jointRadius = grid.CellSize * 0.15f;
            float jointY = grid.CellSize * 0.08f;

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (!pipes.HasPipe(owner, x, y))
                    {
                        continue;
                    }

                    int cell = grid.IndexOf(x, y);
                    float centerX = grid.CellToWorldX(x, y);
                    float centerZ = grid.CellToWorldZ(x, y);
                    bool connected = pipes.IsConnected(owner, x, y);
                    Color32 jointColor = connected ? Brass : Disconnected;

                    AddJoint(
                        grid,
                        vertices,
                        triangles,
                        colors,
                        centerX,
                        centerZ,
                        jointY,
                        jointRadius,
                        jointColor);

                    for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
                    {
                        grid.GetNeighbor(x, y, direction, out int nx, out int ny);
                        if (!grid.InBounds(nx, ny))
                        {
                            continue;
                        }

                        bool pipeNeighbor = pipes.HasPipe(owner, nx, ny);
                        bool buildingNeighbor = pipes.HasNetworkBuilding(owner, nx, ny);
                        if (!pipeNeighbor && !buildingNeighbor)
                        {
                            continue;
                        }

                        if (pipeNeighbor && grid.IndexOf(nx, ny) < cell)
                        {
                            continue;
                        }

                        AddBeam(
                            vertices,
                            triangles,
                            colors,
                            centerX,
                            centerZ,
                            grid.CellToWorldX(nx, ny),
                            grid.CellToWorldZ(nx, ny),
                            beamY,
                            beamWidth,
                            beamHeight,
                            connected ? Steel : Disconnected);
                    }
                }
            }

            if (vertices.Count == 0)
            {
                Clear();
                return;
            }

            var mesh = new Mesh
            {
                name = "Pipe Network",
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

        private static void AddJoint(
            TerrainGrid grid,
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            float centerX,
            float centerZ,
            float height,
            float radius,
            Color32 color)
        {
            int start = vertices.Count;
            for (int corner = 0; corner < 6; corner++)
            {
                TerrainHex.GetCornerOffset(corner, out float dx, out float dz);
                vertices.Add(new Vector3(
                    centerX + dx * radius,
                    height,
                    centerZ + dz * radius));
                colors.Add(color);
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

        private static void AddBeam(
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            float x1,
            float z1,
            float x2,
            float z2,
            float y,
            float halfWidth,
            float height,
            Color32 color)
        {
            float dx = x2 - x1;
            float dz = z2 - z1;
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            if (length < 0.0001f)
            {
                return;
            }

            float nx = -dz / length * halfWidth;
            float nz = dx / length * halfWidth;
            float top = y + height;

            Vector3 a0 = new Vector3(x1 + nx, y, z1 + nz);
            Vector3 a1 = new Vector3(x1 - nx, y, z1 - nz);
            Vector3 b0 = new Vector3(x2 + nx, y, z2 + nz);
            Vector3 b1 = new Vector3(x2 - nx, y, z2 - nz);

            AddQuad(
                vertices,
                triangles,
                colors,
                a0,
                b0,
                b1,
                a1,
                color);

            AddQuad(
                vertices,
                triangles,
                colors,
                new Vector3(a0.x, top, a0.z),
                new Vector3(b0.x, top, b0.z),
                new Vector3(b1.x, top, b1.z),
                new Vector3(a1.x, top, a1.z),
                color);

            AddQuad(
                vertices,
                triangles,
                colors,
                a0,
                new Vector3(a0.x, top, a0.z),
                new Vector3(b0.x, top, b0.z),
                b0,
                color);

            AddQuad(
                vertices,
                triangles,
                colors,
                a1,
                new Vector3(a1.x, top, a1.z),
                new Vector3(b1.x, top, b1.z),
                b1,
                color);
        }

        private static void AddQuad(
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d,
            Color32 color)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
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

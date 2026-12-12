using System.Collections.Generic;
using PvpRts.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Строит меш по клеткам: пол для пустых, блоки для грунта/жил, рамка из bedrock.
    /// Умеет собирать как всю карту, так и отдельный чанк.
    /// </summary>
    internal static class TerrainMeshBuilder
    {
        private const float EarthHeight = 6f;
        private const float VeinHeight = 6.6f;
        private const float BedrockHeight = 7.6f;
        private const float SpawnPadHeight = 0.04f;
        private const float SpawnBeaconHeight = 9f;
        private const float SpawnBeaconHalfWidth = 0.8f;

        public static Mesh Build(TerrainMap map)
        {
            TerrainGrid grid = map.Grid;
            var vertices = new List<Vector3>(grid.CellCount * 4);
            var triangles = new List<int>(grid.CellCount * 6);
            var colors = new List<Color32>(grid.CellCount * 4);

            AddRegion(grid, vertices, triangles, colors, 0, 0, grid.Width - 1, grid.Height - 1);

            for (int i = 0; i < map.Spawns.Count; i++)
            {
                AddSpawnPad(grid, vertices, triangles, colors, map.Spawns[i]);
                AddSpawnBeacon(grid, vertices, triangles, colors, map.Spawns[i]);
            }

            return CreateMesh(vertices, triangles, colors, "Terrain Preview");
        }

        public static Mesh BuildChunk(TerrainGrid grid, int chunkX, int chunkY)
        {
            grid.GetChunkBounds(chunkX, chunkY, out int minX, out int minY, out int maxX, out int maxY);
            var vertices = new List<Vector3>((maxX - minX + 1) * (maxY - minY + 1) * 4);
            var triangles = new List<int>((maxX - minX + 1) * (maxY - minY + 1) * 6);
            var colors = new List<Color32>((maxX - minX + 1) * (maxY - minY + 1) * 4);

            AddRegion(grid, vertices, triangles, colors, minX, minY, maxX, maxY);
            return CreateMesh(vertices, triangles, colors, $"Terrain Chunk {chunkX}_{chunkY}");
        }

        private static void AddRegion(
            TerrainGrid grid,
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            int minX,
            int minY,
            int maxX,
            int maxY)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    TerrainCellType cell = grid.GetCell(x, y);
                    if (cell == TerrainCellType.Empty)
                    {
                        AddTopQuad(
                            grid,
                            vertices,
                            triangles,
                            colors,
                            x,
                            y,
                            0f,
                            Shade(TerrainPreviewPalette.Empty, x, y));
                        continue;
                    }

                    float height = GetHeight(cell);
                    AddTopQuad(
                        grid,
                        vertices,
                        triangles,
                        colors,
                        x,
                        y,
                        height,
                        Shade(TerrainPreviewPalette.GetTopColor(cell), x, y));
                    AddSideFaces(
                        grid,
                        vertices,
                        triangles,
                        colors,
                        x,
                        y,
                        height,
                        TerrainPreviewPalette.GetSideColor(cell));
                }
            }
        }

        private static Mesh CreateMesh(
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            string name)
        {
            var mesh = new Mesh
            {
                name = name,
                indexFormat = IndexFormat.UInt32
            };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddTopQuad(
            TerrainGrid grid,
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            int cellX,
            int cellY,
            float height,
            Color32 color)
        {
            float size = grid.CellSize;
            float x0 = grid.OriginX + cellX * size;
            float x1 = x0 + size;
            float z0 = grid.OriginY + cellY * size;
            float z1 = z0 + size;

            AddQuad(
                vertices,
                triangles,
                colors,
                new Vector3(x0, height, z0),
                new Vector3(x0, height, z1),
                new Vector3(x1, height, z1),
                new Vector3(x1, height, z0),
                color);
        }

        private static void AddSideFaces(
            TerrainGrid grid,
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            int cellX,
            int cellY,
            float height,
            Color32 color)
        {
            float size = grid.CellSize;
            float x0 = grid.OriginX + cellX * size;
            float x1 = x0 + size;
            float z0 = grid.OriginY + cellY * size;
            float z1 = z0 + size;

            if (TryGetSideBottom(grid, cellX, cellY + 1, height, out float bottom))
            {
                AddQuad(
                    vertices,
                    triangles,
                    colors,
                    new Vector3(x0, bottom, z1),
                    new Vector3(x1, bottom, z1),
                    new Vector3(x1, height, z1),
                    new Vector3(x0, height, z1),
                    color);
            }

            if (TryGetSideBottom(grid, cellX, cellY - 1, height, out bottom))
            {
                AddQuad(
                    vertices,
                    triangles,
                    colors,
                    new Vector3(x0, bottom, z0),
                    new Vector3(x1, bottom, z0),
                    new Vector3(x1, height, z0),
                    new Vector3(x0, height, z0),
                    color);
            }

            if (TryGetSideBottom(grid, cellX + 1, cellY, height, out bottom))
            {
                AddQuad(
                    vertices,
                    triangles,
                    colors,
                    new Vector3(x1, bottom, z0),
                    new Vector3(x1, bottom, z1),
                    new Vector3(x1, height, z1),
                    new Vector3(x1, height, z0),
                    color);
            }

            if (TryGetSideBottom(grid, cellX - 1, cellY, height, out bottom))
            {
                AddQuad(
                    vertices,
                    triangles,
                    colors,
                    new Vector3(x0, bottom, z0),
                    new Vector3(x0, bottom, z1),
                    new Vector3(x0, height, z1),
                    new Vector3(x0, height, z0),
                    color);
            }
        }

        private static bool TryGetSideBottom(
            TerrainGrid grid,
            int neighborX,
            int neighborY,
            float height,
            out float bottom)
        {
            bottom = 0f;
            if (!grid.InBounds(neighborX, neighborY))
            {
                return true;
            }

            TerrainCellType neighbor = grid.GetCell(neighborX, neighborY);
            if (neighbor == TerrainCellType.Empty)
            {
                return true;
            }

            float neighborHeight = GetHeight(neighbor);
            if (neighborHeight >= height)
            {
                return false;
            }

            bottom = neighborHeight;
            return true;
        }

        private static void AddSpawnPad(
            TerrainGrid grid,
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            TerrainSpawn spawn)
        {
            Color32 color = TerrainPreviewPalette.GetSpawnColor(spawn.PlayerIndex);
            const int radius = 2;

            for (int y = spawn.CellY - radius; y <= spawn.CellY + radius; y++)
            {
                for (int x = spawn.CellX - radius; x <= spawn.CellX + radius; x++)
                {
                    if (grid.InBounds(x, y) && grid.GetCell(x, y) == TerrainCellType.Empty)
                    {
                        AddTopQuad(grid, vertices, triangles, colors, x, y, SpawnPadHeight, color);
                    }
                }
            }
        }

        private static void AddSpawnBeacon(
            TerrainGrid grid,
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            TerrainSpawn spawn)
        {
            float x = grid.CellToWorldX(spawn.CellX);
            float z = grid.CellToWorldY(spawn.CellY);
            Color32 color = TerrainPreviewPalette.GetSpawnColor(spawn.PlayerIndex);

            AddQuad(
                vertices,
                triangles,
                colors,
                new Vector3(x - SpawnBeaconHalfWidth, 0f, z),
                new Vector3(x + SpawnBeaconHalfWidth, 0f, z),
                new Vector3(x + SpawnBeaconHalfWidth, SpawnBeaconHeight, z),
                new Vector3(x - SpawnBeaconHalfWidth, SpawnBeaconHeight, z),
                color);

            AddQuad(
                vertices,
                triangles,
                colors,
                new Vector3(x, 0f, z - SpawnBeaconHalfWidth),
                new Vector3(x, 0f, z + SpawnBeaconHalfWidth),
                new Vector3(x, SpawnBeaconHeight, z + SpawnBeaconHalfWidth),
                new Vector3(x, SpawnBeaconHeight, z - SpawnBeaconHalfWidth),
                color);
        }

        private static Color32 Shade(Color32 color, int x, int y)
        {
            if (((x + y) & 1) == 0)
            {
                return color;
            }

            return new Color32(
                (byte)(color.r * 92 / 100),
                (byte)(color.g * 92 / 100),
                (byte)(color.b * 92 / 100),
                color.a);
        }

        private static float GetHeight(TerrainCellType type)
        {
            switch (type)
            {
                case TerrainCellType.Bedrock:
                    return BedrockHeight;
                case TerrainCellType.GoldVein:
                case TerrainCellType.MetalVein:
                    return VeinHeight;
                case TerrainCellType.Earth:
                    return EarthHeight;
                default:
                    return 0f;
            }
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
    }
}

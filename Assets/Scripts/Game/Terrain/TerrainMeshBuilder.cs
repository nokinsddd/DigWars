using System.Collections.Generic;
using PvpRts.Core.Terrain;
using PvpRts.Core.Visibility;
using UnityEngine;
using UnityEngine.Rendering;

namespace PvpRts.Game.Terrain
{
    /// <summary>
    /// Строит гексагональный меш: крышка и стенки гекса, чанками.
    /// </summary>
    internal static class TerrainMeshBuilder
    {
        private const float SpawnPadHeight = 0.04f;
        private const float SpawnBeaconHeight = 9f;
        private const float SpawnBeaconHalfWidth = 0.8f;

        public static Mesh Build(TerrainMap map)
        {
            TerrainGrid grid = map.Grid;
            var vertices = new List<Vector3>(grid.CellCount * 6);
            var triangles = new List<int>(grid.CellCount * 18);
            var colors = new List<Color32>(grid.CellCount * 6);

            AddRegion(
                grid,
                vertices,
                triangles,
                colors,
                0,
                0,
                grid.Width - 1,
                grid.Height - 1,
                null,
                0);

            for (int i = 0; i < map.Spawns.Count; i++)
            {
                AddSpawnPad(grid, vertices, triangles, colors, map.Spawns[i]);
                AddSpawnBeacon(grid, vertices, triangles, colors, map.Spawns[i]);
            }

            return CreateMesh(vertices, triangles, colors, "Terrain Preview");
        }

        public static Mesh BuildChunk(
            TerrainGrid grid,
            int chunkX,
            int chunkY,
            FogOfWar fog = null,
            int player = 0)
        {
            grid.GetChunkBounds(chunkX, chunkY, out int minX, out int minY, out int maxX, out int maxY);
            var vertices = new List<Vector3>((maxX - minX + 1) * (maxY - minY + 1) * 6);
            var triangles = new List<int>((maxX - minX + 1) * (maxY - minY + 1) * 18);
            var colors = new List<Color32>((maxX - minX + 1) * (maxY - minY + 1) * 6);

            AddRegion(grid, vertices, triangles, colors, minX, minY, maxX, maxY, fog, player);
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
            int maxY,
            FogOfWar fog,
            int player)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    FogState fogState = fog != null
                        ? fog.GetState(player, x, y)
                        : FogState.Visible;
                    if (fogState == FogState.Unexplored)
                    {
                        AddHexTop(
                            grid,
                            vertices,
                            triangles,
                            colors,
                            x,
                            y,
                            TerrainPreviewHeights.FogFloor,
                            TerrainPreviewPalette.FogCloth);
                        continue;
                    }

                    TerrainCellType cell = grid.GetCell(x, y);
                    if (cell == TerrainCellType.Empty)
                    {
                        AddHexTop(
                            grid,
                            vertices,
                            triangles,
                            colors,
                            x,
                            y,
                            0f,
                            ApplyFog(
                                Shade(TerrainPreviewPalette.Empty, x, y),
                                fogState));
                        continue;
                    }

                    float height = TerrainPreviewHeights.GetTopHeight(cell);
                    AddHexTop(
                        grid,
                        vertices,
                        triangles,
                        colors,
                        x,
                        y,
                        height,
                        ApplyFog(
                            Shade(TerrainPreviewPalette.GetTopColor(cell), x, y),
                            fogState));
                    AddHexSides(
                        grid,
                        vertices,
                        triangles,
                        colors,
                        x,
                        y,
                        height,
                        ApplyFog(
                            TerrainPreviewPalette.GetSideColor(cell),
                            fogState),
                        fog,
                        player);
                }
            }
        }

        private static Color32 ApplyFog(Color32 color, FogState state)
        {
            switch (state)
            {
                case FogState.Explored:
                    return Dim(color, 0.42f, 2f, 4f);
                case FogState.Unexplored:
                    return TerrainPreviewPalette.FogCloth;
                default:
                    return color;
            }
        }

        private static Color32 Dim(
            Color32 color,
            float factor,
            float addR,
            float addB)
        {
            return new Color32(
                (byte)(color.r * factor + addR),
                (byte)(color.g * factor + addR),
                (byte)(color.b * factor + addB),
                255);
        }

        private static void AddHexTop(
            TerrainGrid grid,
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            int cellX,
            int cellY,
            float height,
            Color32 color)
        {
            float centerX = grid.CellToWorldX(cellX, cellY);
            float centerZ = grid.CellToWorldZ(cellX, cellY);
            int start = vertices.Count;

            for (int corner = 0; corner < 6; corner++)
            {
                TerrainHex.GetCornerOffset(corner, out float dx, out float dz);
                vertices.Add(new Vector3(
                    centerX + dx * grid.CellSize,
                    height,
                    centerZ + dz * grid.CellSize));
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

        private static void AddHexSides(
            TerrainGrid grid,
            List<Vector3> vertices,
            List<int> triangles,
            List<Color32> colors,
            int cellX,
            int cellY,
            float height,
            Color32 color,
            FogOfWar fog,
            int player)
        {
            float centerX = grid.CellToWorldX(cellX, cellY);
            float centerZ = grid.CellToWorldZ(cellX, cellY);

            for (int side = 0; side < 6; side++)
            {
                grid.GetNeighborForSide(cellX, cellY, side, out int neighborX, out int neighborY);
                if (!TryGetSideBottom(
                        grid,
                        fog,
                        player,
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
                    new Vector3(centerX + bx * grid.CellSize, bottom, centerZ + bz * grid.CellSize),
                    new Vector3(centerX + ax * grid.CellSize, bottom, centerZ + az * grid.CellSize),
                    new Vector3(centerX + ax * grid.CellSize, height, centerZ + az * grid.CellSize),
                    new Vector3(centerX + bx * grid.CellSize, height, centerZ + bz * grid.CellSize),
                    color);
            }
        }

        private static bool TryGetSideBottom(
            TerrainGrid grid,
            FogOfWar fog,
            int player,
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

            if (fog != null
                && fog.GetState(player, neighborX, neighborY) == FogState.Unexplored)
            {
                if (height <= TerrainPreviewHeights.FogFloor)
                {
                    return false;
                }

                bottom = TerrainPreviewHeights.FogFloor;
                return true;
            }

            TerrainCellType neighbor = grid.GetCell(neighborX, neighborY);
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
                    if (!grid.InBounds(x, y)
                        || grid.GetCell(x, y) != TerrainCellType.Empty
                        || TerrainHex.Distance(spawn.CellX, spawn.CellY, x, y) > radius)
                    {
                        continue;
                    }

                    AddHexTop(grid, vertices, triangles, colors, x, y, SpawnPadHeight, color);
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
            float x = grid.CellToWorldX(spawn.CellX, spawn.CellY);
            float z = grid.CellToWorldZ(spawn.CellX, spawn.CellY);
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

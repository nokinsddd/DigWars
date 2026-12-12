using System;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Геометрия pointy-top гексагональной сетки в odd-r offset-координатах.
    /// CellSize — радиус описанной окружности гекса.
    /// </summary>
    public static class TerrainHex
    {
        public const int NeighborCount = 6;
        public const float Sqrt3 = 1.7320508f;

        private static readonly int[] AxialQ = { 1, 0, -1, -1, 0, 1 };
        private static readonly int[] AxialR = { 0, 1, 1, 0, -1, -1 };

        // Сторона между углами i и i+1 смотрит в направление из этого массива.
        private static readonly int[] SideDirection = { 1, 2, 3, 4, 5, 0 };

        public static void OffsetToAxial(int col, int row, out int q, out int r)
        {
            r = row;
            q = col - (row - (row & 1)) / 2;
        }

        public static void AxialToOffset(int q, int r, out int col, out int row)
        {
            row = r;
            col = q + (r - (r & 1)) / 2;
        }

        public static void OffsetToWorld(
            int col,
            int row,
            float size,
            float originX,
            float originZ,
            out float x,
            out float z)
        {
            x = originX + Sqrt3 * size * (col + 0.5f * (row & 1));
            z = originZ + 1.5f * size * row;
        }

        public static void WorldToOffset(
            float worldX,
            float worldZ,
            float size,
            float originX,
            float originZ,
            out int col,
            out int row)
        {
            float px = (worldX - originX) / size;
            float pz = (worldZ - originZ) / size;
            float q = Sqrt3 / 3f * px - pz / 3f;
            float r = 2f / 3f * pz;

            CubeRound(q, r, out int roundedQ, out int roundedR);
            AxialToOffset(roundedQ, roundedR, out col, out row);
        }

        public static void GetNeighbor(int col, int row, int direction, out int neighborCol, out int neighborRow)
        {
            direction = ((direction % NeighborCount) + NeighborCount) % NeighborCount;
            OffsetToAxial(col, row, out int q, out int r);
            int targetQ = q + AxialQ[direction];
            int targetR = r + AxialR[direction];
            AxialToOffset(targetQ, targetR, out neighborCol, out neighborRow);
        }

        public static void GetNeighborForSide(int col, int row, int side, out int neighborCol, out int neighborRow)
        {
            GetNeighbor(col, row, SideDirection[side % NeighborCount], out neighborCol, out neighborRow);
        }

        public static int Distance(int colA, int rowA, int colB, int rowB)
        {
            OffsetToAxial(colA, rowA, out int qa, out int ra);
            OffsetToAxial(colB, rowB, out int qb, out int rb);
            int dq = qa - qb;
            int dr = ra - rb;
            return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(dq + dr)) / 2;
        }

        public static void GetCornerOffset(int corner, out float x, out float z)
        {
            double angle = Math.PI / 180.0 * (60 * corner + 30);
            x = (float)Math.Cos(angle);
            z = (float)Math.Sin(angle);
        }

        private static void CubeRound(float q, float r, out int roundedQ, out int roundedR)
        {
            float s = -q - r;
            float rq = (float)Math.Round(q);
            float rr = (float)Math.Round(r);
            float rs = (float)Math.Round(s);

            float dq = Math.Abs(rq - q);
            float dr = Math.Abs(rr - r);
            float ds = Math.Abs(rs - s);

            if (dq > dr && dq > ds)
            {
                rq = -rr - rs;
            }
            else if (dr > ds)
            {
                rr = -rq - rs;
            }

            roundedQ = (int)rq;
            roundedR = (int)rr;
        }
    }
}

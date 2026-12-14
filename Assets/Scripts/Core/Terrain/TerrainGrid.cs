using System;

namespace PvpRts.Core.Terrain
{
    /// Плоская сетка террейна. Симуляция живёт в 2D; 3D — только представление.
    /// Тип ячейки хранится байтом, прочность — отдельным массивом; чанки отслеживают версии для рендера и сети.
    public sealed class TerrainGrid
    {
        private readonly byte[] _cells;
        private readonly int[] _cellHealth;
        private readonly int[] _chunkVersions;

        public int Width { get; }
        public int Height { get; }
        public float CellSize { get; }
        public float OriginX { get; }
        public float OriginY { get; }
        public int ChunkSize { get; }
        public int ChunkCountX { get; }
        public int ChunkCountY { get; }
        public float MapWidth
        {
            get { return TerrainHex.Sqrt3 * CellSize * (Width + 0.5f); }
        }

        public float MapHeight
        {
            get { return 1.5f * CellSize * (Height - 1) + 2f * CellSize; }
        }

        public int CellCount
        {
            get { return _cells.Length; }
        }

        public TerrainGrid(int width, int height, float cellSize = 4f, int chunkSize = 32)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            if (cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize));
            }

            if (chunkSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkSize));
            }

            Width = width;
            Height = height;
            CellSize = cellSize;
            ChunkSize = chunkSize;
            ChunkCountX = (width + chunkSize - 1) / chunkSize;
            ChunkCountY = (height + chunkSize - 1) / chunkSize;
            // Центр карты в (0, 0): origin задаётся по центрам крайних гексов.
            OriginX = -TerrainHex.Sqrt3 * CellSize * (width - 0.5f) * 0.5f;
            OriginY = -1.5f * CellSize * (height - 1) * 0.5f;

            _cells = new byte[width * height];
            _cellHealth = new int[_cells.Length];
            _chunkVersions = new int[ChunkCountX * ChunkCountY];
        }

        public bool InBounds(int cellX, int cellY)
        {
            return (uint)cellX < (uint)Width && (uint)cellY < (uint)Height;
        }

        public int IndexOf(int cellX, int cellY)
        {
            return cellY * Width + cellX;
        }

        public TerrainCellType GetCell(int cellX, int cellY)
        {
            EnsureInBounds(cellX, cellY);
            return (TerrainCellType)_cells[IndexOf(cellX, cellY)];
        }

        public int GetCellHealth(int cellX, int cellY)
        {
            EnsureInBounds(cellX, cellY);
            return _cellHealth[IndexOf(cellX, cellY)];
        }

        public int GetCellMaxHealth(int cellX, int cellY)
        {
            return TerrainCellHealth.GetMaxHealth(GetCell(cellX, cellY));
        }

        public void SetCellHealth(int cellX, int cellY, int health)
        {
            EnsureInBounds(cellX, cellY);
            int max = GetCellMaxHealth(cellX, cellY);
            if (health < 0)
            {
                health = 0;
            }
            else if (health > max)
            {
                health = max;
            }

            _cellHealth[IndexOf(cellX, cellY)] = health;
        }

        /// Меняет ячейку и увеличивает версию её чанка. Вызывается только симуляцией.
        public void SetCell(int cellX, int cellY, TerrainCellType type)
        {
            EnsureInBounds(cellX, cellY);

            int index = IndexOf(cellX, cellY);
            byte value = (byte)type;
            if (_cells[index] == value)
            {
                return;
            }

            _cells[index] = value;
            _cellHealth[index] = TerrainCellHealth.GetMaxHealth(type);
            int chunkX = cellX / ChunkSize;
            int chunkY = cellY / ChunkSize;
            _chunkVersions[chunkY * ChunkCountX + chunkX]++;
        }

        public void Fill(TerrainCellType type)
        {
            byte value = (byte)type;
            int health = TerrainCellHealth.GetMaxHealth(type);
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = value;
                _cellHealth[i] = health;
            }

            for (int i = 0; i < _chunkVersions.Length; i++)
            {
                _chunkVersions[i]++;
            }
        }

        public bool IsWalkable(int cellX, int cellY)
        {
            return InBounds(cellX, cellY) && GetCell(cellX, cellY) == TerrainCellType.Empty;
        }

        public bool IsDiggable(int cellX, int cellY)
        {
            return InBounds(cellX, cellY) && GetCell(cellX, cellY).IsDiggable();
        }

        /// Удаляет ячейку, если её можно копать. Ресурс из жилы возвращается вызывающему коду.
        public bool TryDig(int cellX, int cellY, out TerrainCellType dugCell)
        {
            dugCell = TerrainCellType.Empty;
            if (!IsDiggable(cellX, cellY))
            {
                return false;
            }

            dugCell = GetCell(cellX, cellY);
            SetCell(cellX, cellY, TerrainCellType.Empty);
            return true;
        }

        /// Обрушивает пустую клетку тоннеля обратно в грунт.
        public bool TryCollapseToEarth(int cellX, int cellY)
        {
            if (!InBounds(cellX, cellY)
                || GetCell(cellX, cellY) != TerrainCellType.Empty)
            {
                return false;
            }

            SetCell(cellX, cellY, TerrainCellType.Earth);
            return true;
        }

        public int GetChunkVersion(int chunkX, int chunkY)
        {
            if ((uint)chunkX >= (uint)ChunkCountX)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkX));
            }

            if ((uint)chunkY >= (uint)ChunkCountY)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkY));
            }

            return _chunkVersions[chunkY * ChunkCountX + chunkX];
        }

        public int GetChunkVersionAt(int cellX, int cellY)
        {
            EnsureInBounds(cellX, cellY);
            return GetChunkVersion(cellX / ChunkSize, cellY / ChunkSize);
        }

        public void GetChunkBounds(int chunkX, int chunkY, out int minX, out int minY, out int maxX, out int maxY)
        {
            if ((uint)chunkX >= (uint)ChunkCountX)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkX));
            }

            if ((uint)chunkY >= (uint)ChunkCountY)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkY));
            }

            minX = chunkX * ChunkSize;
            minY = chunkY * ChunkSize;
            maxX = Math.Min(minX + ChunkSize - 1, Width - 1);
            maxY = Math.Min(minY + ChunkSize - 1, Height - 1);
        }

        public float CellToWorldX(int cellX, int cellY)
        {
            TerrainHex.OffsetToWorld(cellX, cellY, CellSize, OriginX, OriginY, out float x, out _);
            return x;
        }

        public float CellToWorldZ(int cellX, int cellY)
        {
            TerrainHex.OffsetToWorld(cellX, cellY, CellSize, OriginX, OriginY, out _, out float z);
            return z;
        }

        public void WorldToCell(float worldX, float worldZ, out int cellX, out int cellY)
        {
            TerrainHex.WorldToOffset(worldX, worldZ, CellSize, OriginX, OriginY, out cellX, out cellY);
        }

        public void GetNeighbor(int cellX, int cellY, int direction, out int neighborX, out int neighborY)
        {
            TerrainHex.GetNeighbor(cellX, cellY, direction, out neighborX, out neighborY);
        }

        public void GetNeighborForSide(int cellX, int cellY, int side, out int neighborX, out int neighborY)
        {
            TerrainHex.GetNeighborForSide(cellX, cellY, side, out neighborX, out neighborY);
        }

        public bool AreNeighbors(int cellA, int cellB)
        {
            int ax = cellA % Width;
            int ay = cellA / Width;
            int bx = cellB % Width;
            int by = cellB / Width;

            for (int direction = 0; direction < TerrainHex.NeighborCount; direction++)
            {
                GetNeighbor(ax, ay, direction, out int nx, out int ny);
                if (nx == bx && ny == by)
                {
                    return true;
                }
            }

            return false;
        }

        public byte[] CopyCells()
        {
            return (byte[])_cells.Clone();
        }

        private void EnsureInBounds(int cellX, int cellY)
        {
            if (!InBounds(cellX, cellY))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cellX),
                    $"Cell ({cellX}, {cellY}) is outside {Width}x{Height}.");
            }
        }
    }
}

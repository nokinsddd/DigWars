using System;

namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Плоская сетка террейна. Симуляция живёт в 2D; 3D — только представление.
    /// Ячейки хранятся байтами в одном массиве, чанки отслеживают версии для рендера и сети.
    /// </summary>
    public sealed class TerrainGrid
    {
        private readonly byte[] _cells;
        private readonly int[] _chunkVersions;

        public int Width { get; }
        public int Height { get; }
        public float CellSize { get; }
        public float OriginX { get; }
        public float OriginY { get; }
        public int ChunkSize { get; }
        public int ChunkCountX { get; }
        public int ChunkCountY { get; }
        public int CellCount
        {
            get { return _cells.Length; }
        }

        public TerrainGrid(int width, int height, float cellSize = 2f, int chunkSize = 32)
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
            OriginX = -width * cellSize * 0.5f;
            OriginY = -height * cellSize * 0.5f;

            _cells = new byte[width * height];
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

        /// <summary>
        /// Меняет ячейку и увеличивает версию её чанка. Вызывается только симуляцией.
        /// </summary>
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
            int chunkX = cellX / ChunkSize;
            int chunkY = cellY / ChunkSize;
            _chunkVersions[chunkY * ChunkCountX + chunkX]++;
        }

        public void Fill(TerrainCellType type)
        {
            byte value = (byte)type;
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = value;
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

        /// <summary>
        /// Удаляет ячейку, если её можно копать. Ресурс из жилы возвращается вызывающему коду.
        /// </summary>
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

        public float CellToWorldX(int cellX)
        {
            return OriginX + (cellX + 0.5f) * CellSize;
        }

        public float CellToWorldY(int cellY)
        {
            return OriginY + (cellY + 0.5f) * CellSize;
        }

        public int WorldToCellX(float worldX)
        {
            return (int)Math.Floor((worldX - OriginX) / CellSize);
        }

        public int WorldToCellY(float worldY)
        {
            return (int)Math.Floor((worldY - OriginY) / CellSize);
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

using System;
using System.Collections.Generic;
using PvpRts.Core.Terrain;

namespace PvpRts.Core.Visibility
{
    /// Туман войны по игрокам. Клетка либо не исследована, либо разведана,
    /// либо видима прямо сейчас. Разведанные клетки остаются в памяти навсегда.
    /// Версии чанков позволяют представлению перестраивать только изменившиеся области.
    public sealed class FogOfWar
    {
        public const int PlayerCapacity = 4;

        private readonly int _cellCount;
        private readonly int _chunkCountX;
        private readonly int _chunkSize;
        private readonly byte[] _states;
        private readonly int[] _chunkVersions;
        private readonly List<int>[] _visibleCells;
        private readonly bool[] _visionDisabled;

        public int Width { get; }
        public int Height { get; }
        public int ChunkCountY { get; }
        public int PlayerCount { get; }

        public int ChunkCountX
        {
            get { return _chunkCountX; }
        }

        public int ChunkSize
        {
            get { return _chunkSize; }
        }

        public FogOfWar(TerrainGrid grid, int playerCount = PlayerCapacity)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (playerCount <= 0 || playerCount > PlayerCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(playerCount));
            }

            Width = grid.Width;
            Height = grid.Height;
            _chunkCountX = grid.ChunkCountX;
            ChunkCountY = grid.ChunkCountY;
            _chunkSize = grid.ChunkSize;
            _cellCount = Width * Height;
            PlayerCount = playerCount;

            _states = new byte[playerCount * _cellCount];
            _chunkVersions = new int[playerCount * _chunkCountX * ChunkCountY];
            _visionDisabled = new bool[playerCount];
            _visibleCells = new List<int>[playerCount];
            for (int i = 0; i < _visibleCells.Length; i++)
            {
                _visibleCells[i] = new List<int>(256);
            }
        }

        public FogState GetState(int player, int cellX, int cellY)
        {
            if (!InBounds(cellX, cellY))
            {
                return FogState.Unexplored;
            }

            return GetStateAt(player, cellY * Width + cellX);
        }

        public FogState GetStateAt(int player, int cellIndex)
        {
            ValidatePlayer(player);

            if ((uint)cellIndex >= (uint)_cellCount)
            {
                throw new ArgumentOutOfRangeException(nameof(cellIndex));
            }

            if (_visionDisabled[player])
            {
                return FogState.Visible;
            }

            return (FogState)_states[player * _cellCount + cellIndex];
        }

        /// Отключает туман войны для игрока: все клетки читаются как видимые,
        /// а внутреннее состояние продолжает обновляться системой видимости.
        public bool IsVisionDisabled(int player)
        {
            ValidatePlayer(player);
            return _visionDisabled[player];
        }

        /// Переключает режим all-vision. Возвращает true, если состояние изменилось.
        public bool SetVisionDisabled(int player, bool disabled)
        {
            ValidatePlayer(player);
            if (_visionDisabled[player] == disabled)
            {
                return false;
            }

            _visionDisabled[player] = disabled;
            int chunkCount = _chunkCountX * ChunkCountY;
            int offset = player * chunkCount;
            for (int i = 0; i < chunkCount; i++)
            {
                _chunkVersions[offset + i]++;
            }

            return true;
        }

        public bool IsVisible(int player, int cellX, int cellY)
        {
            return GetState(player, cellX, cellY) == FogState.Visible;
        }

        public bool IsExplored(int player, int cellX, int cellY)
        {
            return GetState(player, cellX, cellY) != FogState.Unexplored;
        }

        /// Открывает клетку как разведанную (не видимую), сохраняя версию чанка.
        public bool MarkExplored(int player, int cellX, int cellY)
        {
            ValidatePlayer(player);
            if (!InBounds(cellX, cellY))
            {
                return false;
            }

            int cell = cellY * Width + cellX;
            int offset = player * _cellCount;
            if (_states[offset + cell] != (byte)FogState.Unexplored)
            {
                return false;
            }

            _states[offset + cell] = (byte)FogState.Explored;
            InvalidateChunk(player, cell);
            return true;
        }

        /// Открывает всю карту игроку как разведанную (dev-инструмент).
        /// Возвращает число клеток, сменивших состояние.
        public int RevealAll(int player)
        {
            ValidatePlayer(player);
            int offset = player * _cellCount;
            int changed = 0;
            for (int cell = 0; cell < _cellCount; cell++)
            {
                if (_states[offset + cell] != (byte)FogState.Unexplored)
                {
                    continue;
                }

                _states[offset + cell] = (byte)FogState.Explored;
                InvalidateChunk(player, cell);
                changed++;
            }

            return changed;
        }

        public int GetChunkVersion(int player, int chunkX, int chunkY)
        {
            ValidatePlayer(player);

            if ((uint)chunkX >= (uint)_chunkCountX
                || (uint)chunkY >= (uint)ChunkCountY)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkX));
            }

            return _chunkVersions[ChunkIndex(player, chunkX, chunkY)];
        }

        public int GetChunkVersionAt(int player, int cellX, int cellY)
        {
            if (!InBounds(cellX, cellY))
            {
                throw new ArgumentOutOfRangeException(nameof(cellX));
            }

            return GetChunkVersion(player, cellX / _chunkSize, cellY / _chunkSize);
        }

        /// Применяет результат прохода видимости: клетки вне маски становятся
        /// разведанными, клетки в маске — видимыми. Маска и список очищаются,
        /// чтобы вызывающий код мог переиспользовать их для следующего игрока.
        public void ApplyVisibility(
            int player,
            bool[] visibleMask,
            List<int> markedCells)
        {
            ValidatePlayer(player);

            if (visibleMask == null)
            {
                throw new ArgumentNullException(nameof(visibleMask));
            }

            if (visibleMask.Length < _cellCount)
            {
                throw new ArgumentException(
                    "Visibility mask must cover the whole grid.",
                    nameof(visibleMask));
            }

            if (markedCells == null)
            {
                throw new ArgumentNullException(nameof(markedCells));
            }

            int offset = player * _cellCount;
            List<int> visibleCells = _visibleCells[player];

            for (int i = 0; i < visibleCells.Count; i++)
            {
                int cell = visibleCells[i];
                if (visibleMask[cell])
                {
                    continue;
                }

                if (_states[offset + cell] != (byte)FogState.Explored)
                {
                    _states[offset + cell] = (byte)FogState.Explored;
                    InvalidateChunk(player, cell);
                }
            }

            visibleCells.Clear();

            for (int i = 0; i < markedCells.Count; i++)
            {
                int cell = markedCells[i];
                if (_states[offset + cell] != (byte)FogState.Visible)
                {
                    _states[offset + cell] = (byte)FogState.Visible;
                    InvalidateChunk(player, cell);
                }

                visibleCells.Add(cell);
            }

            for (int i = 0; i < markedCells.Count; i++)
            {
                visibleMask[markedCells[i]] = false;
            }

            markedCells.Clear();
        }

        public bool InBounds(int cellX, int cellY)
        {
            return (uint)cellX < (uint)Width && (uint)cellY < (uint)Height;
        }

        private int ChunkIndex(int player, int chunkX, int chunkY)
        {
            return (player * ChunkCountY + chunkY) * _chunkCountX + chunkX;
        }

        private void InvalidateChunk(int player, int cell)
        {
            int cellX = cell % Width;
            int cellY = cell / Width;
            int chunkIndex = ChunkIndex(player, cellX / _chunkSize, cellY / _chunkSize);
            _chunkVersions[chunkIndex]++;
        }

        private void ValidatePlayer(int player)
        {
            if (player < 0 || player >= PlayerCount)
            {
                throw new ArgumentOutOfRangeException(nameof(player));
            }
        }
    }
}

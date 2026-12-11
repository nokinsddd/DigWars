namespace PvpRts.Core.Terrain
{
    /// <summary>
    /// Детерминированный xorshift128. Одинаковый сид даёт одинаковую последовательность
    /// на сервере и клиенте, независимо от платформы.
    /// </summary>
    public sealed class DeterministicRandom
    {
        private uint _x;
        private uint _y;
        private uint _z;
        private uint _w;

        public DeterministicRandom(int seed)
        {
            uint state = (uint)seed;
            _x = SplitMix32(ref state);
            _y = SplitMix32(ref state);
            _z = SplitMix32(ref state);
            _w = SplitMix32(ref state);

            if ((_x | _y | _z | _w) == 0u)
            {
                _x = 0x9E3779B9u;
            }
        }

        public uint NextUInt()
        {
            uint t = _x ^ (_x << 11);
            _x = _y;
            _y = _z;
            _z = _w;
            _w = _w ^ (_w >> 19) ^ t ^ (t >> 8);
            return _w;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }

            uint range = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt() % range);
        }

        public float NextFloat()
        {
            return (NextUInt() >> 8) * (1f / 16777216f);
        }

        public bool NextBool()
        {
            return (NextUInt() & 1u) != 0u;
        }

        private static uint SplitMix32(ref uint state)
        {
            state += 0x9E3779B9u;
            uint z = state;
            z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
            z = (z ^ (z >> 13)) * 0xC2B2AE35u;
            return z ^ (z >> 16);
        }
    }
}

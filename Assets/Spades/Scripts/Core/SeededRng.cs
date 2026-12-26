namespace Spades.Core
{
    /// <summary>
    /// Deterministic xorshift32 PRNG for replayable shuffles across platforms and .NET versions.
    /// </summary>
    public sealed class SeededRng
    {
        private uint _state;

        public uint InitialSeed { get; }

        public SeededRng(int seed)
        {
            uint s = unchecked((uint)seed);
            InitialSeed = s;
            _state = s == 0u ? 0x6D2B79F5u : s;
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>
        /// Returns an integer in [0, maxExclusive).
        /// </summary>
        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Must be positive.");

            return (int)(NextUInt() % (uint)maxExclusive);
        }

        /// <summary>
        /// Returns an integer in [minInclusive, maxExclusive).
        /// </summary>
        public int NextRange(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                throw new System.ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must exceed minInclusive.");

            return minInclusive + NextInt(maxExclusive - minInclusive);
        }
    }
}

using System;

namespace LastStand.Core.Random
{
    /// <summary>
    /// Small deterministic PRNG (xoshiro128**), seeded through SplitMix64 (ADR-08).
    /// Same seed gives the same sequence on every platform, unlike System.Random.
    /// </summary>
    public sealed class Rng
    {
        private uint _s0, _s1, _s2, _s3;

        public Rng(ulong seed)
        {
            ulong x = seed;
            ulong a = SplitMix64(ref x);
            ulong b = SplitMix64(ref x);
            _s0 = (uint)a;
            _s1 = (uint)(a >> 32);
            _s2 = (uint)b;
            _s3 = (uint)(b >> 32);
            if ((_s0 | _s1 | _s2 | _s3) == 0) _s0 = 1;
        }

        private static ulong SplitMix64(ref ulong x)
        {
            ulong z = x += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        private static uint Rotl(uint x, int k) => (x << k) | (x >> (32 - k));

        public uint NextUInt()
        {
            uint result = Rotl(_s1 * 5, 7) * 9;
            uint t = _s1 << 9;
            _s2 ^= _s0;
            _s3 ^= _s1;
            _s1 ^= _s2;
            _s0 ^= _s3;
            _s2 ^= t;
            _s3 = Rotl(_s3, 11);
            return result;
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

        /// <summary>Uniform float in [min, max).</summary>
        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>Uniform int in [min, maxExclusive).</summary>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            uint span = (uint)(maxExclusive - min);
            return min + (int)(((ulong)NextUInt() * span) >> 32);
        }

        public bool Chance(float probability) => NextFloat() < probability;
    }

    /// <summary>Named streams so one system's draws never shift another's (ARCHITECTURE P4).</summary>
    public enum RngStream
    {
        Spawns = 1,
        Weapons = 2,
        Loot = 3,
        Offers = 4,
        Director = 5,
    }

    public sealed class RngStreams
    {
        public ulong Seed { get; }
        private readonly Rng[] _streams = new Rng[6];

        public RngStreams(ulong seed)
        {
            Seed = seed;
        }

        public Rng Get(RngStream stream)
        {
            int i = (int)stream;
            return _streams[i] ?? (_streams[i] = new Rng(Seed * 0x9E3779B97F4A7C15UL + (ulong)i * 0xD1B54A32D192ED03UL));
        }
    }
}

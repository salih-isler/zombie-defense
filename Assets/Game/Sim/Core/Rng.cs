namespace ZombieDefense.Sim
{
    /// <summary>xorshift64*: her platformda aynı tohumla aynı diziyi verir. Durumu kaydedilebilir.</summary>
    public sealed class Rng
    {
        public ulong State;

        public Rng(ulong seed)
        {
            // splitmix64: 0 dahil her tohum geçerli ve dağınık bir başlangıç durumu verir.
            ulong z = seed + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            State = z ^ (z >> 31);
            if (State == 0) State = 1;
        }

        public uint NextUInt()
        {
            ulong x = State;
            x ^= x >> 12; x ^= x << 25; x ^= x >> 27;
            State = x;
            return (uint)((x * 0x2545F4914F6CDD1DUL) >> 32);
        }

        /// <summary>[0, 1)</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);
        public float Range(float min, float max) => min + (max - min) * NextFloat();
        /// <summary>[min, max)</summary>
        public int Range(int min, int max) => max <= min ? min : min + (int)(NextUInt() % (uint)(max - min));
    }
}

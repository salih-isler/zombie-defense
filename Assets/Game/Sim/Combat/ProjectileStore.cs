namespace ZombieDefense.Sim
{
    /// <summary>Kavisli atışlar (sapan, taş, ok). Yükseklik yalnız görüntü içindir.</summary>
    public sealed class ProjectileStore
    {
        public const int Capacity = 256;
        public int Count;
        public readonly Vec2[] From = new Vec2[Capacity], To = new Vec2[Capacity];
        public readonly float[] Age = new float[Capacity], Life = new float[Capacity], Damage = new float[Capacity], Stun = new float[Capacity], Splash = new float[Capacity];
        public readonly HeroKind[] Kind = new HeroKind[Capacity]; public readonly ItemKind[] Item = new ItemKind[Capacity];

        public void Add(HeroKind kind, ItemKind item, Vec2 from, Vec2 to, float speed, float damage, float stun, float splash)
        {
            if (Count >= Capacity) return;
            int i = Count++;
            Kind[i] = kind; Item[i] = item; From[i] = from; To[i] = to; Age[i] = 0; Damage[i] = damage; Stun[i] = stun; Splash[i] = splash;
            Life[i] = System.Math.Max(0.05f, Vec2.Distance(from, to) / speed);
        }

        public void RemoveAt(int i)
        {
            int l = --Count; if (i == l) return;
            Kind[i] = Kind[l]; Item[i] = Item[l]; From[i] = From[l]; To[i] = To[l]; Age[i] = Age[l]; Life[i] = Life[l]; Damage[i] = Damage[l]; Stun[i] = Stun[l]; Splash[i] = Splash[l];
        }
        public Vec2 Pos(int i) => From[i] + (To[i] - From[i]) * System.Math.Min(1f, Age[i] / Life[i]);
        /// <summary>0..1..0 kavis yüksekliği.</summary>
        public float Arc(int i) { float t = System.Math.Min(1f, Age[i] / Life[i]); return 4f * t * (1f - t); }
    }

    public static class Damage
    {
        /// <summary>
        /// Zırh, bir atışın aynı hedefe toplam hasarından bir kez düşer (D3); böylece saçmalı silah sıfırlanmaz.
        /// </summary>
        public static float AfterArmor(float total, float armor, float minFactor, bool ignoreArmor)
            => ignoreArmor || armor <= 0 ? total : System.Math.Max(total - armor, total * minFactor);
    }
}

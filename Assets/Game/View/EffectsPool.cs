using UnityEngine;

namespace ZombieDefense.View
{
    /// <summary>Kıvılcım, yonga, kovan, mermi izi ve paralar: hepsi dizi satırı, toplu çizilir.</summary>
    public sealed class EffectsPool
    {
        private const int Max = 512, MaxCoins = 200;
        private struct Bit { public Vector3 Pos, Vel; public float Age, Life, Size, Gravity, Stretch; public Vector4 Color; }
        private struct Coin { public Vector3 Pos, Vel; public float Age, Size; }
        private readonly Bit[] _bits = new Bit[Max]; private readonly Coin[] _coins = new Coin[MaxCoins]; private int _n, _c;
        private readonly InstancedBatch _cubes, _gold; public float Amount = 1f;
        /// <summary>Uçan para sayaca ulaştığında.</summary>
        public System.Action CoinArrived;

        public EffectsPool(Material m) { _cubes = new InstancedBatch(MeshFactory.Cube(), m); _gold = new InstancedBatch(MeshFactory.Coin(), m); }

        private void Add(in Bit b) { if (_n < Max) _bits[_n++] = b; }

        public void Burst(Vector3 at, Vector3 dir, int count, Color color, float speed, float size)
        {
            count = Mathf.Max(1, Mathf.RoundToInt(count * Amount));
            for (int i = 0; i < count; i++) Add(new Bit { Pos = at, Vel = (dir + Random.insideUnitSphere * 0.8f + Vector3.up * 0.5f) * speed * Random.Range(0.5f, 1f), Life = Random.Range(0.25f, 0.55f), Size = size * Random.Range(0.6f, 1.2f), Gravity = 12, Color = color });
        }

        public void Shot(Vector3 from, Vector3 to)
        {
            var d = (to - from).normalized; Trace(from, to);
            Add(new Bit { Pos = from, Life = 0.05f, Size = 0.3f, Color = new Vector4(4f, 3f, 1.2f, 1) });                                                   // namlu alevi
            Add(new Bit { Pos = from, Vel = Quaternion.Euler(0, 90, 0) * d * 2f + Vector3.up * 2.5f, Life = 0.6f, Size = 0.06f, Gravity = 12, Color = new Vector4(0.9f, 0.7f, 0.25f, 1) }); // kovan
        }

        /// <summary>Yalnız mermi izi; pompalının her saçması için.</summary>
        public void Trace(Vector3 from, Vector3 to) => Add(new Bit { Pos = from, Vel = (to - from) / 0.05f, Life = 0.05f, Size = 0.05f, Stretch = 1.6f, Color = new Vector4(4f, 3.4f, 2f, 1) });

        /// <summary>Alev topu, sıçrayan köz ve yükselen duman.</summary>
        public void Explosion(Vector3 at, float radius)
        {
            for (int i = 0; i < 5; i++) Add(new Bit { Pos = at + Random.insideUnitSphere * radius * 0.3f, Vel = Vector3.up * 2f, Life = Random.Range(0.12f, 0.22f), Size = radius * Random.Range(0.3f, 0.5f), Color = new Vector4(3f, 1.5f, 0.35f, 1) });
            Burst(at, Vector3.up * 0.4f, 16, new Color(1f, 0.5f, 0.12f), radius * 3f, 0.2f); Burst(at, Vector3.up * 0.4f, 8, new Color(0.3f, 0.24f, 0.18f), radius * 2.4f, 0.28f);
            int smoke = Mathf.Max(2, Mathf.RoundToInt(12 * Amount)); for (int i = 0; i < smoke; i++) Add(new Bit { Pos = at + Random.insideUnitSphere * radius * 0.4f, Vel = Vector3.up * Random.Range(1f, 2.4f) + Random.insideUnitSphere * 0.7f, Life = Random.Range(0.6f, 1.1f), Size = radius * Random.Range(0.08f, 0.16f), Color = new Vector4(0.24f, 0.23f, 0.22f, 1) });
        }

        public void DropCoin(Vector3 at, int amount)
        {
            if (_c >= MaxCoins) { _coins[_c - 1].Size = Mathf.Min(2.5f, _coins[_c - 1].Size + 0.15f); return; } // sınırda yakındaki para büyür
            _coins[_c++] = new Coin { Pos = at + Vector3.up * 0.8f, Vel = new Vector3(Random.Range(-1f, 1f), 4f, Random.Range(-1f, 1f)), Size = 1f + Mathf.Log(Mathf.Max(1, amount), 2) * 0.25f };
        }

        public void Draw(float dt, Vector3 purse, Camera cam)
        {
            for (int i = _n - 1; i >= 0; i--)
            {
                ref var b = ref _bits[i]; b.Age += dt; if (b.Age >= b.Life) { _bits[i] = _bits[--_n]; continue; }
                b.Vel.y -= b.Gravity * dt; b.Pos += b.Vel * dt; if (b.Pos.y < 0.03f && b.Gravity > 0) { b.Pos.y = 0.03f; b.Vel *= 0.4f; b.Vel.y = Mathf.Abs(b.Vel.y); }
                float s = b.Size * (1f - b.Age / b.Life * 0.6f); var rot = b.Vel.sqrMagnitude > 0.01f ? Quaternion.LookRotation(b.Vel) : Quaternion.identity;
                _cubes.Add(Matrix4x4.TRS(b.Pos, rot, new Vector3(s, s, Mathf.Max(s, b.Stretch))), b.Color, Vector4.zero);
            }
            _cubes.Flush();
            for (int i = _c - 1; i >= 0; i--)
            {
                ref var c = ref _coins[i]; c.Age += dt;
                if (c.Age < 0.5f) { c.Vel.y -= 16f * dt; c.Pos += c.Vel * dt; if (c.Pos.y < 0.2f) { c.Pos.y = 0.2f; c.Vel.y = Mathf.Abs(c.Vel.y) * 0.45f; } } // yerde bir kez seker
                else
                {
                    float t = Mathf.Clamp01((c.Age - 0.5f) / 0.45f); c.Pos = Vector3.Lerp(c.Pos, purse, t * t);
                    if (t >= 1f) { _coins[i] = _coins[--_c]; CoinArrived?.Invoke(); continue; }
                }
                _gold.Add(Matrix4x4.TRS(c.Pos, Quaternion.Euler(0, c.Age * 540f, 0), Vector3.one * c.Size), new Vector4(1.6f, 1.15f, 0.25f, 1), Vector4.zero);
            }
            _gold.Flush();
        }
    }
}

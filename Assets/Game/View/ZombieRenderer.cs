using UnityEngine;
using ZombieDefense.Sim;

namespace ZombieDefense.View
{
    /// <summary>Bütün sürüyü ve cesetleri birkaç çağrıda çizer. Zombi başına GameObject yoktur.</summary>
    public sealed class ZombieRenderer
    {
        private const int MaxCorpses = 150;
        private static readonly Vector4[] Tints = { new Vector4(0.45f, 0.62f, 0.38f), new Vector4(0.80f, 0.42f, 0.28f), new Vector4(0.35f, 0.55f, 0.80f), new Vector4(0.62f, 0.80f, 0.20f), new Vector4(0.45f, 0.47f, 0.52f) };
        private static readonly float[] Sizes = { 1f, 0.9f, 0.85f, 1.05f, 1.2f };
        private struct Corpse { public Vector3 Pos; public Quaternion Rot, Fall; public float Age, Size; public Vector4 Tint; }
        private readonly Corpse[] _corpses = new Corpse[MaxCorpses]; private int _nextCorpse, _corpseCount;
        private readonly InstancedBatch _batch;

        public ZombieRenderer(Material material) { _batch = new InstancedBatch(MeshFactory.Zombie(), material); }
        public void Clear() { _nextCorpse = _corpseCount = 0; }

        public bool FlashEnabled = true;
        public void OnDeath(in GameEvent e)
        {
            float r = Mathf.Repeat(e.A * 0.618f, 1f);
            var rot = Quaternion.LookRotation(e.To.LengthSq > 0.01f ? new Vector3(e.To.X, 0, e.To.Y) : Vector3.forward);
            _corpses[_nextCorpse] = new Corpse { Pos = new Vector3(e.From.X, 0, e.From.Y), Rot = rot, Fall = Quaternion.Euler(-88f, 0, (r - 0.5f) * 40f), Size = Sizes[e.B] * (0.92f + r * 0.16f), Tint = Tints[e.B] * 0.6f };
            _nextCorpse = (_nextCorpse + 1) % MaxCorpses; if (_corpseCount < MaxCorpses) _corpseCount++;
        }

        public void Draw(ZombieStore z, float alpha, float dt)
        {
            for (int i = 0; i < z.Count; i++)
            {
                int kind = z.Kind[i]; float r = Mathf.Repeat(z.Id[i] * 0.618f, 1f); // her zombinin kalıcı farkı
                var pos = new Vector3(Mathf.Lerp(z.PrevX[i], z.X[i], alpha), 0, Mathf.Lerp(z.PrevY[i], z.Y[i], alpha));
                float yaw = Mathf.Atan2(z.FacingX[i], z.FacingY[i]) * Mathf.Rad2Deg, size = Sizes[kind] * (0.92f + r * 0.16f) * (z.Mult[i] > 1 ? 1.15f : 1f);
                bool stunned = z.Stun[i] > 0; float moving = z.Attacking[i] || stunned ? 0.15f : 1f;
                float hit = z.Attacking[i] ? Mathf.Clamp01(1f - z.AttackTimer[i] * 1.5f) + 0.2f : 0f;
                var m = Matrix4x4.TRS(pos, Quaternion.Euler(stunned ? -12f : 6f, yaw, 0), new Vector3(size, size, size));
                _batch.Add(m, Tints[kind] * (0.85f + r * 0.3f), new Vector4(z.Anim[i] * 4f, moving, hit, FlashEnabled && z.Flash[i] > 0 ? 0.7f : 0f));
            }
            for (int i = 0; i < _corpseCount; i++)
            {
                ref var c = ref _corpses[i]; c.Age += dt; float t = Mathf.Clamp01(c.Age / 0.45f); t *= t; // hızlanarak devrilir
                float sink = Mathf.Max(0, c.Age - 12f) * 0.08f; if (sink > 0.6f) continue;
                _batch.Add(Matrix4x4.TRS(c.Pos + Vector3.up * (0.12f * t - sink), c.Rot * Quaternion.Slerp(Quaternion.identity, c.Fall, t), Vector3.one * c.Size), c.Tint, Vector4.zero);
            }
            _batch.Flush();
        }
    }
}

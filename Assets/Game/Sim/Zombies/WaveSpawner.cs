using System;
using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    public struct SpawnEntry { public float Time; public ZombieKind Kind; public Direction Dir; public int Mult; }

    /// <summary>Gecenin planını baştan çıkarır, sırası gelen zombiyi sahneye sokar.</summary>
    public sealed class WaveSpawner
    {
        private readonly GameConfig _c; private readonly Rng _rng;
        private readonly List<SpawnEntry> _plan = new List<SpawnEntry>(4096);
        private int _next; private float _time; private float _hpFactor = 1;
        /// <summary>Sahnede aynı anda en çok kaç zombi (telefon seviyesine göre).</summary>
        public int AliveCap = 500;
        /// <summary>Zorluk çarpanı.</summary>
        public float HpScale = 1f;

        public WaveSpawner(GameConfig c, Rng rng) { _c = c; _rng = rng; }
        public IReadOnlyList<SpawnEntry> Plan => _plan;
        public bool Done => _next >= _plan.Count;
        public int Remaining { get { int n = 0; for (int i = _next; i < _plan.Count; i++) n += _plan[i].Mult; return n; } }

        public bool IsBloodMoon(int night) => Array.IndexOf(_c.Wave.BloodMoonNights, night) >= 0;

        public int CountFor(int night)
        {
            double n = _c.Wave.BaseCount * Math.Pow(_c.Wave.Growth, night - 1);
            if (IsBloodMoon(night)) n *= _c.Wave.BloodMoonCount;
            return (int)Math.Round(n);
        }

        public DirectionShare SharesFor(int night)
        {
            var r = _c.Wave.Directions[0];
            foreach (var d in _c.Wave.Directions) if (night >= d.FromNight) r = d;
            return r;
        }

        /// <summary>Sınırın 3 katını aşan geceler birleşir; toplam can, altın ve XP değişmez (D2).</summary>
        public int MergeFor(int night) => Math.Max(1, (int)Math.Ceiling(CountFor(night) / (3.0 * AliveCap)));

        /// <summary>O gecenin zombi canı çarpanı.</summary>
        public float HpFactor(int night) => (IsBloodMoon(night) ? _c.Wave.BloodMoonHp : 1f) * (1f + _c.Wave.ToughPerNight * Math.Max(0, night - _c.Wave.ToughAfterNight));

        public void Begin(int night)
        {
            _plan.Clear(); _next = 0; _time = 0;
            _hpFactor = HpFactor(night) * HpScale;
            int total = CountFor(night), merge = MergeFor(night), left = total;
            float window = Math.Min(_c.Day.SpawnMaxSeconds, _c.Day.SpawnBaseSeconds + _c.Day.SpawnPerNightSeconds * (night - 1));
            // Türler kesin sayıyla ayrılır; pay yuvarlaması yürüyene kalır.
            foreach (var z in _c.Zombies)
            {
                if (z.Kind == ZombieKind.Walker || !z.Enabled || night < z.FirstNight) continue;
                int n = Math.Min(left, (int)Math.Round(total * z.Share)); left -= n; AddKind(z.Kind, n, merge);
            }
            AddKind(ZombieKind.Walker, left, merge);
            // Sıra karıştırılır, yön ve zaman verilir.
            for (int i = _plan.Count - 1; i > 0; i--) { int j = _rng.Range(0, i + 1); (_plan[i], _plan[j]) = (_plan[j], _plan[i]); }
            // Saldırılar gecenin içine yayılır; her birinin sıklığı aynıdır.
            var share = SharesFor(night); int wave = 0, first = 0; float sum = _c.Wave.Assaults[0].Share; int end = EndOf(sum);
            for (int i = 0; i < _plan.Count; i++)
            {
                var e = _plan[i]; float r = _rng.NextFloat();
                e.Dir = r < share.East ? Direction.East : r < share.East + share.North ? Direction.North : r < share.East + share.North + share.South ? Direction.South : (share.West > 0 ? Direction.West : Direction.East);
                while (i >= end && wave < _c.Wave.Assaults.Count - 1) { first = end; sum += _c.Wave.Assaults[++wave].Share; end = EndOf(sum); }
                e.Time = _c.Wave.Assaults[wave].At * _c.Day.NightSeconds + window * (i - first) / _plan.Count;
                _plan[i] = e;
            }
            _night = night;
        }
        private int _night;
        private int EndOf(float share) => (int)Math.Round(_plan.Count * Math.Min(1f, share));

        private void AddKind(ZombieKind kind, int count, int merge)
        {
            while (count > 0) { int m = Math.Min(merge, count); count -= m; _plan.Add(new SpawnEntry { Kind = kind, Mult = m }); }
        }

        public void Step(float dt, ZombieStore z)
        {
            _time += dt;
            while (_next < _plan.Count && _plan[_next].Time <= _time && z.Count < AliveCap && !z.Full)
            {
                var e = _plan[_next++];
                z.Add(e.Kind, SpawnPoint(e.Dir), _c.Zombie(e.Kind).Hp * _hpFactor, e.Mult, _rng.NextFloat() * 10f);
            }
        }

        public void Stop() { _plan.Clear(); _next = 0; }

        private Vec2 SpawnPoint(Direction dir)
        {
            float angle = dir == Direction.East ? 0f : dir == Direction.North ? 90f : dir == Direction.West ? 180f : 270f;
            angle = (angle + _rng.Range(-35f, 35f)) * (float)Math.PI / 180f;
            float d = _night <= _c.Wave.EarlySpawnNights ? _c.Wave.EarlySpawnDistance + _rng.Range(0f, 3f) : _rng.Range(_c.Wave.SpawnMin, _c.Wave.SpawnMax);
            float x = _c.Map.HouseX + d * (float)Math.Cos(angle), y = _c.Map.HouseY + d * (float)Math.Sin(angle);
            return new Vec2(Math.Max(1f, Math.Min(_c.Map.Width - 1f, x)), Math.Max(1f, Math.Min(_c.Map.Height - 1f, y)));
        }

        /// <summary>Yarın yeni bir yön açılıyorsa onu verir.</summary>
        public Direction? NewDirectionTomorrow(int night)
        {
            DirectionShare a = SharesFor(night), b = SharesFor(night + 1);
            if (a.North == 0 && b.North > 0) return Direction.North;
            if (a.South == 0 && b.South > 0) return Direction.South;
            if (a.West == 0 && b.West > 0) return Direction.West;
            return null;
        }
    }
}

using System;
using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    public sealed class ResourceNode
    {
        public int Id; public NodeKind Kind; public Vec2 Pos;
        /// <summary>Kalan miktar. Sınırsız madenlerde kullanılmaz.</summary>
        public int Amount; public bool Infinite; public int EmptySinceDay;
        public bool Empty => !Infinite && Amount <= 0;
    }

    public sealed class ResourceMap
    {
        public readonly List<ResourceNode> Nodes = new List<ResourceNode>();
        private readonly GameConfig _c;
        /// <summary>Kahramanın durduğu yerin ev kenarına ve kaynağa uzaklığı.</summary>
        public const float HomeReach = 0.8f, NodeReach = 1.2f;

        public ResourceMap(GameConfig c, Rng rng)
        {
            _c = c;
            Ring(NodeKind.Gold, 0f, 0);
            Ring(NodeKind.Rock, 14f, 0); Ring(NodeKind.Rock, -16f, 1); Ring(NodeKind.Rock, 50f, 2);
            Ring(NodeKind.Iron, 32f, 0); Ring(NodeKind.Iron, -36f, 1);
            Ring(NodeKind.Bush, 25f, 0); Ring(NodeKind.Bush, 105f, 0); Ring(NodeKind.Bush, 205f, 0); Ring(NodeKind.Bush, 300f, 0);
            Ring(NodeKind.FruitTree, 150f, 0); Ring(NodeKind.FruitTree, 235f, 0); Ring(NodeKind.FruitTree, 325f, 0);
            for (int i = 0; i < c.Map.TreeCount; i++)
            {
                // İlk altısı tam plandaki uzaklıkta, gerisi arkalarında ormana dağılır.
                float angle = 72f + i * (360f / c.Map.TreeCount) + rng.Range(-4f, 4f);
                Ring(NodeKind.Tree, angle, i % 4 == 0 ? 0f : rng.Range(1f, 14f));
            }
        }

        private void Ring(NodeKind kind, float degrees, float extra)
        {
            double a = degrees * Math.PI / 180; float cx = (float)Math.Cos(a), cy = (float)Math.Sin(a);
            var cfg = _c.Node(kind);
            float edge = _c.Map.HouseHalf / Math.Max(Math.Abs(cx), Math.Abs(cy));
            float d = edge + HomeReach + cfg.Distance + NodeReach + extra;
            var p = new Vec2(_c.Map.HouseX + cx * d, _c.Map.HouseY + cy * d);
            p.X = Math.Max(2, Math.Min(_c.Map.Width - 2, p.X)); p.Y = Math.Max(2, Math.Min(_c.Map.Height - 2, p.Y));
            foreach (var n in Nodes) if (Vec2.Distance(n.Pos, p) < 2.5f) return; // üst üste binmesin
            Nodes.Add(new ResourceNode { Id = Nodes.Count, Kind = kind, Pos = p, Amount = cfg.Amount, Infinite = cfg.Amount == 0 });
        }

        public ResourceNode? NearestAvailable(NodeKind kind, Vec2 from)
        {
            ResourceNode? best = null; float bd = float.MaxValue;
            foreach (var n in Nodes)
            {
                if (n.Kind != kind || n.Empty) continue;
                float d = Vec2.DistanceSq(n.Pos, from); if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        public void NewDay(int day)
        {
            foreach (var n in Nodes)
            {
                var c = _c.Node(n.Kind);
                if (n.Infinite || n.Amount >= c.Amount) continue;
                if (n.EmptySinceDay == 0) n.EmptySinceDay = day; // ilk eksildiği günün sabahı
                if (day - n.EmptySinceDay >= c.RegrowDays - 1) { n.Amount = c.Amount; n.EmptySinceDay = 0; }
            }
        }

        public static ResourceKind? ToResource(NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Tree: return ResourceKind.Wood;
                case NodeKind.Rock: return ResourceKind.Stone;
                case NodeKind.Iron: return ResourceKind.Iron;
                case NodeKind.Bush: case NodeKind.FruitTree: return ResourceKind.Food;
                default: return null; // altın cüzdana gider
            }
        }
    }

    /// <summary>2 metrelik karelerde kalıcı açılan sis.</summary>
    public sealed class FogOfWar
    {
        public const int Cell = 2;
        public readonly int Cols, Rows; public readonly bool[] Seen;
        public int Version { get; private set; }

        public FogOfWar(MapConfig m)
        {
            Cols = (int)(m.Width / Cell); Rows = (int)(m.Height / Cell); Seen = new bool[Cols * Rows];
            Reveal(new Vec2(m.HouseX, m.HouseY), m.StartVisionRadius);
        }

        public bool IsSeen(Vec2 p) { int c = (int)(p.X / Cell), r = (int)(p.Y / Cell); return c >= 0 && r >= 0 && c < Cols && r < Rows && Seen[r * Cols + c]; }

        public void Reveal(Vec2 p, float radius)
        {
            int c0 = Math.Max(0, (int)((p.X - radius) / Cell)), c1 = Math.Min(Cols - 1, (int)((p.X + radius) / Cell));
            int r0 = Math.Max(0, (int)((p.Y - radius) / Cell)), r1 = Math.Min(Rows - 1, (int)((p.Y + radius) / Cell));
            bool changed = false;
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                {
                    int i = r * Cols + c; if (Seen[i]) continue;
                    if (Vec2.DistanceSq(new Vec2((c + 0.5f) * Cell, (r + 0.5f) * Cell), p) <= radius * radius) { Seen[i] = true; changed = true; }
                }
            if (changed) Version++;
        }
        internal void Touch() => Version++;
    }

    public sealed class Survivor { public HeroKind Hero; public Vec2 Pos; public int FromDay; public bool Found, Joined; }
}

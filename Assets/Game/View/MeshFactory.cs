using System.Collections.Generic;
using UnityEngine;

namespace ZombieDefense.View
{
    /// <summary>Hazır modeller gelene kadar kullanılan, kodla üretilen low-poly parçalar.</summary>
    public static class MeshFactory
    {
        private sealed class Builder
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<int> T = new List<int>();
            private static readonly Vector3[] Dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

            public void Box(Vector3 center, Vector3 size, Color c)
            {
                foreach (var n in Dirs)
                {
                    var u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up; var w = Vector3.Cross(n, u); int b = V.Count;
                    V.Add(center + Vector3.Scale(size * 0.5f, n - u - w)); V.Add(center + Vector3.Scale(size * 0.5f, n + u - w)); V.Add(center + Vector3.Scale(size * 0.5f, n + u + w)); V.Add(center + Vector3.Scale(size * 0.5f, n - u + w));
                    for (int i = 0; i < 4; i++) { N.Add(n); C.Add(c); }
                    T.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                }
            }
            /// <summary>İki yüzü de görünen üçgen; kumaş için.</summary>
            public void Sheet(Vector3 a, Vector3 b, Vector3 c)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                foreach (int s in new[] { 1, -1 }) { int k = V.Count; V.Add(a); V.Add(s > 0 ? b : c); V.Add(s > 0 ? c : b); for (int i = 0; i < 3; i++) { N.Add(n * s); C.Add(Color.white); } T.Add(k); T.Add(k + 1); T.Add(k + 2); }
            }
            public void Sheet(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Sheet(a, b, c); Sheet(a, c, d); }
            /// <summary>İki nokta arasında kare kesitli ince çubuk ya da tel.</summary>
            public void Rod(Vector3 a, Vector3 b, float thick)
            {
                var d = (b - a).normalized; var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var v = Vector3.Cross(d, u); float h = thick / 2;
                for (int i = 0; i < 4; i++)
                {
                    var n = i == 0 ? u : i == 1 ? v : i == 2 ? -u : -v; var w = Vector3.Cross(n, d); int k = V.Count; V.Add(a + (n + w) * h); V.Add(b + (n + w) * h); V.Add(b + (n - w) * h); V.Add(a + (n - w) * h);
                    for (int j = 0; j < 4; j++) { N.Add(n); C.Add(Color.white); } bool flip = Vector3.Dot(Vector3.Cross(V[k + 1] - V[k], V[k + 2] - V[k]), n) < 0; T.AddRange(flip ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                }
            }
            public Mesh Build(string name) { var m = new Mesh { name = name }; m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetTriangles(T, 0); m.RecalculateBounds(); return m; }
        }

        /// <summary>Gövde, baş, iki kol, iki bacak: 72 üçgen. +Z öne bakar.</summary>
        public static Mesh Zombie()
        {
            var b = new Builder(); Color body(float light) => new Color(0, 0.5f, light);
            b.Box(new Vector3(0, 1.05f, 0), new Vector3(0.5f, 0.6f, 0.3f), body(0.75f)); b.Box(new Vector3(0, 1.55f, 0.05f), new Vector3(0.32f, 0.32f, 0.32f), body(1f));
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(new Vector3(s * 0.33f, 1.15f, 0.22f), new Vector3(0.13f, 0.14f, 0.55f), new Color(1, s > 0 ? 1 : 0, 0.95f));
                b.Box(new Vector3(s * 0.14f, 0.38f, 0), new Vector3(0.18f, 0.76f, 0.2f), new Color(1, s > 0 ? 0 : 1, 0.55f));
            }
            return b.Build("Zombi");
        }
        /// <summary>Tel örgü: x boyunca uzanır, tabanı y = 0. İstenirse üstünde sarmal dikenli tel döner.</summary>
        public static Mesh Fence(float length, float height, bool coil)
        {
            const float mesh = 0.34f, wire = 0.026f; var b = new Builder();
            foreach (float y in new[] { 0.06f, height }) b.Rod(new Vector3(0, y, 0), new Vector3(length, y, 0), 0.05f);
            for (float c = -height; c < length; c += mesh)
            {
                float x0 = Mathf.Max(0, c), x1 = Mathf.Min(length, c + height); if (x1 - x0 < 0.02f) continue;
                b.Rod(new Vector3(x0, x0 - c, 0), new Vector3(x1, x1 - c, 0), wire); b.Rod(new Vector3(x0, height - (x0 - c), 0), new Vector3(x1, height - (x1 - c), 0), wire);
            }
            if (coil)
            {
                const float r = 0.2f, pitch = 0.36f; const int seg = 9; int n = Mathf.RoundToInt(length / pitch) * seg; Vector3 at(int i) { float a = i * Mathf.PI * 2 / seg; return new Vector3(length * i / n, height + r + 0.03f + Mathf.Sin(a) * r, Mathf.Cos(a) * r); }
                for (int i = 0; i < n; i++) { b.Rod(at(i), at(i + 1), 0.03f); if (i % 4 == 0) { var p = at(i); var o = (p - new Vector3(p.x, height + r + 0.03f, 0)).normalized; b.Rod(p - o * 0.03f, p + o * 0.08f, 0.024f); } }
            }
            return b.Build("Tel örgü");
        }
        /// <summary>Üçgen kesitli çadır bezi: sırtı z boyunca, ağzı -z yanında, etekleri iki yana açık.</summary>
        public static Mesh Tent(float w, float h, float d)
        {
            var b = new Builder(); float x = w / 2, z = d / 2, over = 0.16f; Vector3 top0 = new Vector3(0, h, -z - over), top1 = new Vector3(0, h, z), midL0 = new Vector3(-x * 0.62f, h * 0.45f, -z), midR0 = new Vector3(x * 0.62f, h * 0.45f, -z), midL1 = new Vector3(-x * 0.62f, h * 0.45f, z), midR1 = new Vector3(x * 0.62f, h * 0.45f, z);
            Vector3 l0 = new Vector3(-x, 0, -z), l1 = new Vector3(-x, 0, z), r0 = new Vector3(x, 0, -z), r1 = new Vector3(x, 0, z);
            b.Sheet(top0, top1, midL1, midL0); b.Sheet(midL0, midL1, l1, l0); b.Sheet(top0, midR0, midR1, top1); b.Sheet(midR0, r0, r1, midR1); // bez ortada biraz içe çöker
            b.Sheet(top1, midR1, midL1); b.Sheet(midL1, midR1, r1, l1);
            Vector3 f = new Vector3(0, h, -z); b.Sheet(f, midL0, l0); b.Sheet(f, l0, new Vector3(-x * 0.52f, 0, -z - 0.32f)); b.Sheet(f, r0, midR0); b.Sheet(f, new Vector3(x * 0.52f, 0, -z - 0.32f), r0); // toplanmış kapı bezleri
            return b.Build("Çadır");
        }
        /// <summary>Çadırın direkleri, gergi ipleri ve kazıkları.</summary>
        public static Mesh TentRig(float w, float h, float d)
        {
            var b = new Builder(); float x = w / 2, z = d / 2; b.Rod(new Vector3(0, h + 0.04f, -z - 0.26f), new Vector3(0, h + 0.04f, z + 0.1f), 0.06f); b.Rod(new Vector3(0, 0, -z - 0.12f), new Vector3(0, h + 0.16f, -z - 0.12f), 0.06f);
            foreach (int s in new[] { -1, 1 }) foreach (float at in new[] { -z * 0.7f, z * 0.6f }) { var peg = new Vector3(s * (x + 0.2f), 0, at); b.Rod(new Vector3(s * x * 0.62f, h * 0.45f, at), peg, 0.022f); b.Rod(peg, peg + new Vector3(s * 0.05f, 0.16f, 0), 0.05f); }
            return b.Build("Çadır ipleri");
        }
        /// <summary>1 metrelik kareler, dairenin içinde kalan kadarı.</summary>
        public static Mesh Grid(float radius)
        {
            var b = new Builder(); int n = Mathf.FloorToInt(radius); for (int i = -n; i <= n; i++) { float l = Mathf.Sqrt(radius * radius - i * i), t = 0.018f; b.Sheet(new Vector3(-l, 0, i - t), new Vector3(l, 0, i - t), new Vector3(l, 0, i + t), new Vector3(-l, 0, i + t)); b.Sheet(new Vector3(i - t, 0, -l), new Vector3(i - t, 0, l), new Vector3(i + t, 0, l), new Vector3(i + t, 0, -l)); }
            return b.Build("Kareler");
        }
        public static Mesh Cube() { var b = new Builder(); b.Box(Vector3.zero, Vector3.one, new Color(0, 0.5f, 1)); return b.Build("Küp"); }
        public static Mesh Coin() { var b = new Builder(); b.Box(Vector3.zero, new Vector3(0.34f, 0.34f, 0.08f), new Color(0, 0.5f, 1)); return b.Build("Para"); }

        /// <summary>İki üst üste koniden çam; tabanı orijinde.</summary>
        public static Mesh Cone(int sides, float radius, float height)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, c = (i + 1) * Mathf.PI * 2 / sides; var p = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius); var q = new Vector3(Mathf.Cos(c) * radius, 0, Mathf.Sin(c) * radius); var top = Vector3.up * height;
                int k = v.Count; v.Add(p); v.Add(top); v.Add(q); var nn = Vector3.Cross(top - p, q - p).normalized; n.Add(nn); n.Add(nn); n.Add(nn); t.Add(k); t.Add(k + 1); t.Add(k + 2);
            }
            var m = new Mesh { name = "Koni" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
    }
}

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

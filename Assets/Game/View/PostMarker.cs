using UnityEngine;
using ZombieDefense.Sim;

namespace ZombieDefense.View
{
    /// <summary>Seçili karakterin nöbet yeri: yere saplı bayrak ve silahın menzil halkası. Yer değişince seçim kalksa da kısa süre görünür.</summary>
    public sealed class PostMarker
    {
        private const int Sides = 72;
        private readonly GameObject _root; private readonly Transform _cloth, _ring; private readonly Material _light; private int _shown; private float _until, _drop;

        public PostMarker(GameAssets a, Transform parent)
        {
            _root = new GameObject("Nöbet yeri"); _root.transform.SetParent(parent, false); _light = new Material(a.Overlay); _light.SetColor("_BaseColor", new Color(1f, 0.84f, 0.32f, 0.55f));
            Transform box(Vector3 pos, Vector3 size, Color c) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(_root.transform, false); g.transform.localPosition = pos; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = HeroView.Tinted(a.Lit, c); return g.transform; }
            box(new Vector3(0.42f, 0.9f, 0.3f), new Vector3(0.06f, 1.8f, 0.06f), new Color(0.4f, 0.3f, 0.2f)); _cloth = box(new Vector3(0.78f, 1.56f, 0.3f), new Vector3(0.66f, 0.42f, 0.04f), new Color(0.88f, 0.62f, 0.18f));
            _ring = new GameObject("menzil", typeof(MeshFilter), typeof(MeshRenderer)).transform; _ring.SetParent(_root.transform, false); _ring.localPosition = Vector3.up * 0.09f; _ring.GetComponent<MeshFilter>().sharedMesh = Dashes(); _ring.GetComponent<MeshRenderer>().sharedMaterial = _light; _root.SetActive(false);
        }
        /// <summary>1 metre yarıçaplı kesik çizgili halka.</summary>
        private static Mesh Dashes()
        {
            var v = new Vector3[Sides * 4]; var t = new int[Sides * 6];
            for (int i = 0; i < Sides; i++) { float a = i * Mathf.PI * 2 / Sides, b = a + Mathf.PI * 1.15f / Sides; Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); v[i * 4] = p * 0.988f; v[i * 4 + 1] = p; v[i * 4 + 2] = q; v[i * 4 + 3] = q * 0.988f; int k = i * 6, n = i * 4; t[k] = n; t[k + 1] = n + 1; t[k + 2] = n + 2; t[k + 3] = n; t[k + 4] = n + 2; t[k + 5] = n + 3; }
            var m = new Mesh { name = "Halka", vertices = v, triangles = t }; m.RecalculateBounds(); return m;
        }

        /// <summary>Yeni seçilen yeri gösterir; bayrak yukarıdan düşüp saplanır.</summary>
        public void Point(int hero) { _shown = hero; _until = Time.unscaledTime + 2.5f; _drop = 1f; }
        public void Hide() { _shown = 0; _root.SetActive(false); }
        public bool Visible => _root.activeSelf;

        public void Tick(World w, int selected, bool allowed)
        {
            var h = allowed ? w.FindHero(selected != 0 ? selected : Time.unscaledTime < _until ? _shown : 0) : null; _root.SetActive(h != null); if (h == null) return;
            _drop = Mathf.MoveTowards(_drop, 0, Time.unscaledDeltaTime * 4f); _root.transform.position = WorldView.V(h.Post, _drop * _drop * 2.5f); float r = w.Weapon(h).Range; _ring.localScale = new Vector3(r, 1, r); _cloth.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.unscaledTime * 3f) * 14f, 0);
        }
    }
}

using UnityEngine;
using ZombieDefense.Sim;

namespace ZombieDefense.View
{
    /// <summary>Kamp: tel örgü, kendiliğinden açılan kapı ve çadırlar. İçinde başka bir şey yoktur.</summary>
    public sealed partial class WorldView
    {
        private const float FenceHeight = 1.7f;
        private static readonly Color WireColor = new Color(0.66f, 0.69f, 0.72f), PostColor = new Color(0.36f, 0.38f, 0.41f), Earth = new Color(0.49f, 0.43f, 0.3f), Rope = new Color(0.5f, 0.4f, 0.27f);
        private static readonly Color[] Canvas = { new Color(0.36f, 0.4f, 0.25f), new Color(0.7f, 0.6f, 0.41f), new Color(0.42f, 0.45f, 0.3f), new Color(0.6f, 0.36f, 0.22f) };
        private Transform _gate, _fenceRoot; private Material _wire; private float _gateOpen, _campFlash;

        private Transform Piece(Transform parent, Mesh mesh, Material m, Vector3 pos, Quaternion rot, string name)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot; g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g.transform;
        }

        private void BuildCamp(Vector3 c, MapConfig map)
        {
            float h = map.CampHalf; if (_wire == null) _wire = new Material(_a.Lit) { color = WireColor }; var steel = Mat(PostColor);
            // Çiğnenmiş toprak: kampın içi, kenarlardan taşan lekeler ve kapının önündeki patika.
            Box(_world, c + Vector3.up * 0.01f, new Vector3(h * 2, 0.03f, h * 2), Earth);
            foreach (var (x, z, r) in new[] { (-3.4f, -3.6f, 1.9f), (3.2f, -3.9f, 1.6f), (-3.9f, 2.6f, 1.5f), (3.6f, 3.7f, 1.8f), (0.4f, 4f, 1.4f), (4.6f, 0f, 1.7f), (6f, -0.5f, 1.5f), (7f, -2.6f, 2.7f) }) Box(_world, c + new Vector3(x, 0.005f, z), new Vector3(r * 2, 0.012f, r * 1.7f), Earth, PrimitiveType.Cylinder);

            _fenceRoot = new GameObject("Tel").transform; _fenceRoot.SetParent(_world, false); _fenceRoot.localPosition = c;
            void post(float x, float z, float height, float w) { Box(_fenceRoot, new Vector3(x, height / 2, z), new Vector3(w, height, w), PostColor); }
            void side(Vector3 from, float angle, float length)
            {
                var rot = Quaternion.Euler(0, angle, 0); Piece(_fenceRoot, Panel(length), _wire, from, rot, "tel"); int n = Mathf.RoundToInt(length / 2f); for (int i = 1; i < n; i++) { var p = from + rot * new Vector3(length * i / n, 0, 0); post(p.x, p.z, FenceHeight + 0.1f, 0.09f); }
            }
            side(new Vector3(-h, 0, -h), 0, h * 2); side(new Vector3(-h, 0, h), 0, h * 2); side(new Vector3(-h, 0, -h), -90, h * 2); side(new Vector3(h, 0, -h), -90, h - 1); side(new Vector3(h, 0, 1), -90, h - 1);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) post(x * h, z * h, FenceHeight + 0.45f, 0.14f);
            foreach (int k in new[] { -1, 1 }) post(h, k * 1f, FenceHeight + 0.35f, 0.16f);
            _gate = new GameObject("Kapı").transform; _gate.SetParent(_fenceRoot, false); _gate.localPosition = new Vector3(h, 0, -1f); Piece(_gate, _gateMesh ??= MeshFactory.Fence(1.9f, FenceHeight - 0.12f, false), _wire, new Vector3(0.05f, 0.05f, 0), Quaternion.identity, "kanat");
            foreach (float x in new[] { 0.06f, 1.92f }) Box(_gate, new Vector3(x, 0.82f, 0), new Vector3(0.07f, 1.6f, 0.07f), PostColor); _gateOpen = 0; _gate.localRotation = Quaternion.Euler(0, -90, 0);

            int color = 0; foreach (var t in map.Tents) PitchTent(c + new Vector3(t[0] + t[2] / 2f - h, 0.03f, t[1] + t[3] / 2f - h), t[2], t[3], Canvas[color++ % Canvas.Length]);
        }
        private readonly System.Collections.Generic.Dictionary<float, Mesh> _panels = new System.Collections.Generic.Dictionary<float, Mesh>();
        private readonly System.Collections.Generic.Dictionary<Vector2, (Mesh cloth, Mesh rig)> _tents = new System.Collections.Generic.Dictionary<Vector2, (Mesh, Mesh)>(); private Mesh _gateMesh;
        private Mesh Panel(float length) { if (!_panels.TryGetValue(length, out var m)) _panels[length] = m = MeshFactory.Fence(length, FenceHeight, true); return m; }

        /// <summary>Sırtı uzun kenar boyunca gider. Uzun kenarı kuzey-güneyse ağzı güneye (kameraya), değilse doğuya bakar.</summary>
        private void PitchTent(Vector3 at, float w, float d, Color cloth)
        {
            bool south = d > w; var root = new GameObject("Çadır").transform; root.SetParent(_world, false); root.localPosition = at; root.localRotation = Quaternion.Euler(0, south ? 0 : -90, 0);
            float width = Mathf.Min(w, d) - 0.16f, length = Mathf.Max(w, d) - 0.5f; const float height = 1.6f;
            if (!_tents.TryGetValue(new Vector2(width, length), out var m)) _tents[new Vector2(width, length)] = m = (MeshFactory.Tent(width, height, length), MeshFactory.TentRig(width, height, length));
            Piece(root, m.cloth, Mat(cloth), Vector3.zero, Quaternion.identity, "bez"); Piece(root, m.rig, Mat(Rope), Vector3.zero, Quaternion.identity, "ip");
            Box(root, new Vector3(0, 0.02f, 0), new Vector3(width - 0.1f, 0.03f, length - 0.05f), new Color(0.16f, 0.14f, 0.11f)); // içi karanlık
            Box(root, new Vector3(0, 0.09f, -length * 0.12f), new Vector3(0.62f, 0.12f, length * 0.66f), cloth * 0.62f); Box(root, new Vector3(0, 0.2f, -length / 2 + 0.42f), new Vector3(0.6f, 0.16f, 0.26f), new Color(0.78f, 0.74f, 0.64f)); // uyku tulumu ve yastık
        }

        private float _nextFlash; public bool FlashEnabled = true;
        /// <summary>Tel saniyede en çok 3 kez parlar; hızlı yanıp sönme rahatsız eder. Sarsılması kapatılmaz.</summary>
        public void OnCampHit() { _campShake = 1f; if (!FlashEnabled || Time.unscaledTime < _nextFlash) return; _nextFlash = Time.unscaledTime + 0.35f; _campFlash = 1f; }
        private float _campShake;

        private void TickCamp(float dt)
        {
            _campFlash = Mathf.MoveTowards(_campFlash, 0, dt * 5f); _wire.color = Color.Lerp(WireColor, new Color(1f, 0.32f, 0.24f), _campFlash);
            _campShake = Mathf.MoveTowards(_campShake, 0, dt * 4f); _fenceRoot.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 47f) * 0.35f * _campShake, 0, Mathf.Sin(Time.time * 53f) * 0.35f * _campShake);
            // Kapı yalnız biri geçerken açılır.
            bool pass = false; float edge = _w.CampCenter.X + _w.Config.Map.CampHalf; foreach (var h in _w.Heroes) pass |= h.State != HeroState.Down && Mathf.Abs(h.Pos.X - edge) < 1.8f && Mathf.Abs(h.Pos.Y - _w.CampCenter.Y) < 1.3f && (h.State == HeroState.Unloading || Vec2.DistanceSq(h.Pos, h.Prev) > 1e-6f);
            _gateOpen = Mathf.Lerp(_gateOpen, pass ? 1 : 0, 1f - Mathf.Exp(-7f * dt)); _gate.localRotation = Quaternion.Euler(0, -90 + _gateOpen * 98f, 0);
        }
    }
}

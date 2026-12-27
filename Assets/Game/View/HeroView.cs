using UnityEngine;
using ZombieDefense.Sim;

namespace ZombieDefense.View
{
    /// <summary>
    /// Kodla canlandırılan kahraman. Bütün pozlar yumuşak karışır; hazır insan modeli gelince yalnız bu sınıf değişir.
    /// </summary>
    public sealed class HeroView : MonoBehaviour
    {
        private static readonly Color[] Shirts = { new Color(0.20f, 0.42f, 0.78f), new Color(0.86f, 0.52f, 0.18f), new Color(0.25f, 0.6f, 0.3f), new Color(0.5f, 0.4f, 0.35f), new Color(0.9f, 0.85f, 0.4f), new Color(0.65f, 0.2f, 0.2f) };
        private Transform _root, _torso, _head, _armL, _armR, _legL, _legR, _tool, _gun, _rifle, _pack, _ring; private Renderer _toolHead;
        private float _stride, _speed, _recoil, _swing, _aim, _crouch, _lean, _sit, _down, _phase; private Quaternion _facing = Quaternion.identity; private Vector3 _last; private HeroState? _state; private readonly System.Collections.Generic.Queue<Vector3> _trail = new System.Collections.Generic.Queue<Vector3>();
        /// <summary>Bu karede alet kaynağa vurdu; efekt bununla eş zamanlı çıkar.</summary>
        public bool Struck { get; private set; }
        public bool Selected { set => _ring.gameObject.SetActive(value); }

        public static HeroView Create(Hero h, Material material, Transform parent)
        {
            var v = new GameObject("Kahraman " + h.Kind).AddComponent<HeroView>(); v.transform.SetParent(parent); v.Build(h, material); return v;
        }

        private Transform Part(string n, Transform parent, Vector3 pivot, Vector3 offset, Vector3 size, Color c, Material m, PrimitiveType type = PrimitiveType.Cube)
        {
            var p = new GameObject(n).transform; p.SetParent(parent, false); p.localPosition = pivot; var g = GameObject.CreatePrimitive(type); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(p, false); g.transform.localPosition = offset; g.transform.localScale = size; var r = g.GetComponent<Renderer>(); r.sharedMaterial = Tinted(m, c); return p;
        }
        public static Material Tinted(Material m, Color c) => new Material(m) { color = c };

        private void Build(Hero h, Material m)
        {
            var skin = new Color(0.92f, 0.74f, 0.6f); var pants = new Color(0.22f, 0.24f, 0.3f); var shirt = Shirts[(int)h.Kind]; _phase = h.Id * 1.7f; // herkesin ritmi biraz farklı
            _root = new GameObject("gövde").transform; _root.SetParent(transform, false);
            _legL = Part("bacakL", _root, new Vector3(-0.13f, 0.78f, 0), new Vector3(0, -0.38f, 0), new Vector3(0.19f, 0.78f, 0.22f), pants, m); _legR = Part("bacakR", _root, new Vector3(0.13f, 0.78f, 0), new Vector3(0, -0.38f, 0), new Vector3(0.19f, 0.78f, 0.22f), pants, m);
            _torso = Part("üst", _root, new Vector3(0, 0.78f, 0), new Vector3(0, 0.32f, 0), new Vector3(0.5f, 0.66f, 0.3f), shirt, m); _head = Part("baş", _torso, new Vector3(0, 0.7f, 0), new Vector3(0, 0.18f, 0), new Vector3(0.34f, 0.36f, 0.34f), skin, m);
            _armL = Part("kolL", _torso, new Vector3(-0.32f, 0.58f, 0), new Vector3(0, -0.28f, 0), new Vector3(0.14f, 0.6f, 0.16f), skin, m); _armR = Part("kolR", _torso, new Vector3(0.32f, 0.58f, 0), new Vector3(0, -0.28f, 0), new Vector3(0.14f, 0.6f, 0.16f), skin, m);
            _gun = Part("silah", _armR, new Vector3(0, -0.58f, 0), new Vector3(0, -0.12f, 0.05f), new Vector3(0.07f, 0.3f, 0.12f), new Color(0.15f, 0.15f, 0.17f), m);
            _rifle = Part("tüfek", _armR, new Vector3(0, -0.58f, 0), new Vector3(0, -0.28f, 0.05f), new Vector3(0.07f, 0.95f, 0.09f), new Color(0.2f, 0.2f, 0.22f), m); Part("dipçik", _rifle, new Vector3(0, 0.22f, 0.02f), Vector3.zero, new Vector3(0.08f, 0.3f, 0.15f), new Color(0.45f, 0.28f, 0.16f), m); Part("dürbün", _rifle, new Vector3(0, -0.08f, 0.13f), Vector3.zero, new Vector3(0.05f, 0.22f, 0.06f), new Color(0.1f, 0.1f, 0.12f), m);
            _tool = Part("alet", _armR, new Vector3(0, -0.56f, 0), new Vector3(0, 0, 0.35f), new Vector3(0.06f, 0.06f, 0.9f), new Color(0.5f, 0.34f, 0.2f), m); var head = Part("uç", _tool, new Vector3(0, 0, 0.78f), Vector3.zero, new Vector3(0.08f, 0.4f, 0.14f), Color.gray, m); _toolHead = head.GetComponentInChildren<Renderer>();
            _pack = Part("yük", _torso, new Vector3(0, 0.35f, -0.28f), Vector3.zero, new Vector3(0.46f, 0.46f, 0.3f), new Color(0.55f, 0.4f, 0.25f), m);
            _ring = Part("seçim", transform, new Vector3(0, 0.04f, 0), Vector3.zero, new Vector3(1.3f, 0.02f, 1.3f), new Color(1f, 0.85f, 0.2f), m, PrimitiveType.Cylinder); _ring.gameObject.SetActive(false);
            transform.position = _last = Place(h, 1);
        }

        private static Vector3 Place(Hero h, float alpha) => new Vector3(Mathf.Lerp(h.Prev.X, h.Pos.X, alpha), h.State == HeroState.OnRoof ? WorldView.RoofHeight : 0, Mathf.Lerp(h.Prev.Y, h.Pos.Y, alpha));
        private static bool Indoors(HeroState? s) => s == HeroState.Home || s == HeroState.Unloading;
        public Vector3 Muzzle => _gun.position + _torso.forward * (_rifle.gameObject.activeSelf ? 0.75f : 0.25f);
        /// <summary>Baş üstü barların yeri; oturunca iner.</summary>
        public Vector3 BarAnchor => transform.position + Vector3.up * (2.15f - 0.42f * _sit - 1.2f * _down);
        public static Color ToolColor(int tier) => tier == 0 ? new Color(0.4f, 0.36f, 0.33f) : tier == 1 ? new Color(0.6f, 0.6f, 0.58f) : tier == 2 ? new Color(0.5f, 0.55f, 0.65f) : new Color(0.85f, 0.93f, 1f);
        public void OnShot() => _recoil = 1f;
        public void OnStrike() => _swing = 0f;

        public void Tick(World w, Hero h, float alpha, float dt)
        {
            float k(float rate) => 1f - Mathf.Exp(-rate * dt); // kare hızından bağımsız yumuşatma
            var pos = Place(h, alpha); Vec2 seatLook = default;
            if (h.State == HeroState.Home) { pos = WorldView.HomeSpot(w, h.Id); seatLook = new Vec2(0, -1); }
            else if (h.State == HeroState.Unloading) { pos = WorldView.UnloadSpot(w); seatLook = new Vec2(0, 1); }
            if (h.State == HeroState.ByFire) { var seat = Quaternion.Euler(0, h.RoofSlot >= 0 ? h.RoofSlot * 60 : h.Id * 60, 0) * Vector3.forward * 1.6f; pos = WorldView.FirePosition(w) + seat; seatLook = new Vec2(-seat.x, -seat.z); }
            // Kurallarda kahraman kapının önünde durur; içeride yürümesi yalnız görüntüdür. Görüntü geride kalınca
            // aynı izden (kapıdan geçerek) yetişir, duvardan geçmez.
            if (_state != h.State)
            {
                bool wasIn = Indoors(_state), isIn = Indoors(h.State), snap = !_state.HasValue || _state == HeroState.OnRoof || h.State == HeroState.OnRoof || h.State == HeroState.Down || (isIn && !wasIn && _trail.Count == 0 && (_last - WorldView.V(w.Door)).sqrMagnitude > 25f && _state != HeroState.ByFire);
                if (snap) _trail.Clear();
                else if (wasIn != isIn) { Vector3 inside = WorldView.DoorInside(w), outside = WorldView.V(w.Door); _trail.Enqueue(wasIn ? inside : outside); _trail.Enqueue(wasIn ? outside : inside); _trail.Enqueue(pos); }
                else if (isIn || _trail.Count > 0 || h.State == HeroState.ByFire) _trail.Enqueue(pos);
                _state = h.State;
            }
            if (_trail.Count > 0)
            {
                if (h.Moving) _trail.Enqueue(pos);
                float step = 6.5f * dt; var at = _last;
                while (_trail.Count > 0 && step > 0) { var next = _trail.Peek(); float d = Vector3.Distance(at, next); if (d <= step) { at = next; step -= d; _trail.Dequeue(); } else { at = Vector3.MoveTowards(at, next, step); step = 0; } }
                pos = at; var moved = pos - _last; if (new Vector2(moved.x, moved.z).sqrMagnitude > 1e-6f) seatLook = new Vec2(moved.x, moved.z).Normalized;
            }
            var look = seatLook.LengthSq > 0 ? seatLook : h.Facing; // görüntü kural durumuna yazmaz
            bool jump = (pos - _last).sqrMagnitude > 9f; float speed = jump || dt <= 0 ? 0 : (pos - _last).magnitude / dt; _last = pos;
            transform.position = pos; _speed = Mathf.Lerp(_speed, Mathf.Min(speed, 5f), k(9)); _stride += _speed * dt * 2.4f;
            if (look.LengthSq > 0.001f) _facing = Quaternion.Slerp(_facing, Quaternion.LookRotation(new Vector3(look.X, 0, look.Y)), k(10)); _root.rotation = _facing;
            float run = Mathf.Clamp01(_speed / 4f), breathe = Mathf.Sin(Time.time * 1.8f + _phase); bool work = h.State == HeroState.Gathering, tooled = h.Tool != null && h.State != HeroState.OnRoof;
            _recoil = Mathf.MoveTowards(_recoil, 0, dt * 9f); _aim = Mathf.Lerp(_aim, h.State == HeroState.OnRoof || _recoil > 0 ? 1 : 0, k(12)); _crouch = Mathf.Lerp(_crouch, work && !tooled ? 1 : 0, k(7)); _sit = Mathf.Lerp(_sit, h.State == HeroState.ByFire && run < 0.1f ? 1 : 0, k(5)); _down = Mathf.Lerp(_down, h.State == HeroState.Down ? 1 : 0, k(6)); _lean = Mathf.Lerp(_lean, run * 9f + (h.Cargo > 0 ? 6f : 0), k(6));
            float strike = 0, before = Mathf.Repeat(_swing, 1f); Struck = false; if (work) { _swing += dt * (1.1f + 0.08f * Mathf.Sin(_phase)); float t = Mathf.Repeat(_swing, 1f); Struck = before < 0.72f && t >= 0.72f; strike = t < 0.62f ? Mathf.SmoothStep(0, -1, t / 0.62f) : t < 0.76f ? Mathf.Lerp(-1, 0.7f, (t - 0.62f) / 0.14f) : Mathf.SmoothStep(0.7f, 0, (t - 0.76f) / 0.24f); } // geri çek, vur, devam et
            float leg = Mathf.Sin(_stride) * 38f * run * (h.Cargo > 0 ? 0.75f : 1f), sitLeg = -80f * _sit, crouchLeg = -45f * _crouch;
            _legL.localRotation = Quaternion.Euler(leg + sitLeg + crouchLeg, 0, 0); _legR.localRotation = Quaternion.Euler(-leg + sitLeg + crouchLeg, 0, 0);
            _torso.localRotation = Quaternion.Euler(_lean + strike * 16f + _crouch * 40f + breathe * 1.2f - _recoil * 3f, Mathf.Sin(_stride) * 6f * run + strike * 12f, 0);
            float armSwing = -Mathf.Sin(_stride) * 30f * run; bool useTool = work && tooled;
            float right = useTool ? -80f + strike * 70f : Mathf.Lerp(armSwing, -90f - _recoil * 16f, _aim), left = useTool ? -70f + strike * 60f : Mathf.Lerp(-armSwing, -82f, _aim); if (_crouch > 0.01f) { float reach = Mathf.Sin(_swing * 6f) * 18f; right = Mathf.Lerp(right, -70 + reach, _crouch); left = Mathf.Lerp(left, -70 - reach, _crouch); }
            right = Mathf.Lerp(right, -55 + breathe * 5, _sit); left = Mathf.Lerp(left, -55 - breathe * 5, _sit);
            _armR.localRotation = Quaternion.Euler(right, 0, 0); _armL.localRotation = Quaternion.Euler(left, _aim * 22f, 0);
            _head.localRotation = Quaternion.Euler(-_lean * 0.6f, run < 0.1f && _aim < 0.1f ? Mathf.Sin(Time.time * 0.5f + _phase) * 22f : 0, 0);
            _root.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(_stride)) * 0.07f * run - 0.42f * _sit - 0.22f * _crouch + 0.15f * _down, 0); if (_down > 0.01f) _root.rotation = _facing * Quaternion.Euler(-86f * _down, 0, 0);
            bool armed = !tooled || _aim > 0.5f; _gun.gameObject.SetActive(armed && h.Item == ItemKind.None); _rifle.gameObject.SetActive(armed && h.Item == ItemKind.Rifle); _tool.gameObject.SetActive(tooled && _aim <= 0.5f); if (tooled) _toolHead.sharedMaterial.color = ToolColor(h.Tool.Tier);
            _pack.gameObject.SetActive(h.Cargo > 0); if (h.Cargo > 0) { _pack.localScale = Vector3.one * (0.5f + 0.5f * w.BagFill(h)); _pack.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_stride - 0.6f) * 7f * run); }
        }
        private void OnDestroy() { foreach (var r in GetComponentsInChildren<Renderer>(true)) Destroy(r.sharedMaterial); }
    }
}

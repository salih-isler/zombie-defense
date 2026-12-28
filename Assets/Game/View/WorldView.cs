using System.Collections.Generic;
using UnityEngine;
using ZombieDefense.Sim;

namespace ZombieDefense.View
{
    /// <summary>Zemin, kaynaklar, sis ve ışık. Kamp ve yapılar WorldView.Camp ve WorldView.Structures dosyalarındadır. Kuralları okur, değiştirmez.</summary>
    public sealed partial class WorldView : MonoBehaviour
    {
        /// <summary>Elde tutulan silahın yerden yüksekliği.</summary>
        public const float GunHeight = 1.3f;
        private sealed class NodeView { public Transform Root, Top; public float Shake, Fall, Size = 1f; }
        private readonly List<NodeView> _nodes = new List<NodeView>(); private readonly Dictionary<int, GameObject> _structures = new Dictionary<int, GameObject>(); private readonly Dictionary<Color, Material> _mats = new Dictionary<Color, Material>();
        private World _w; private GameAssets _a; private Transform _world, _survivors; private Texture2D _fog; private Color32[] _fogPixels; private int _fogVersion = -1; private Light _sun, _fireLight; private Transform _flame; private Mesh _cone;

        public static Vector3 FirePosition(World w) => V(w.FirePosition);
        public static Vector3 V(Vec2 p, float y = 0) => new Vector3(p.X, y, p.Y);

        private Material Mat(Color c) { if (!_mats.TryGetValue(c, out var m)) _mats[c] = m = HeroView.Tinted(_a.Lit, c); return m; }
        private Transform Box(Transform parent, Vector3 pos, Vector3 size, Color c, PrimitiveType t = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = Mat(c); return g.transform;
        }

        public void Build(World w, GameAssets assets)
        {
            _w = w; _a = assets; if (_world != null) Destroy(_world.gameObject); _nodes.Clear(); _structures.Clear(); _fogVersion = -1;
            _world = new GameObject("Dünya").transform; _world.SetParent(transform); _cone ??= MeshFactory.Cone(7, 1f, 1f); var map = w.Config.Map;
            Box(_world, new Vector3(map.Width / 2, -0.5f, map.Height / 2), new Vector3(map.Width + 80, 1, map.Height + 80), new Color(0.42f, 0.56f, 0.31f));
            var fire = FirePosition(w); for (int i = 0; i < 6; i++) Box(_world, fire + Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 0.6f + Vector3.up * 0.1f, new Vector3(0.3f, 0.25f, 0.3f), new Color(0.45f, 0.45f, 0.45f));
            _flame = Cone(_world, fire, new Vector3(0.35f, 0.9f, 0.35f), new Color(1f, 0.55f, 0.12f)); _fireLight = new GameObject("Ateş ışığı").AddComponent<Light>(); _fireLight.transform.SetParent(_world, false); _fireLight.transform.position = fire + Vector3.up * 1.6f; _fireLight.type = LightType.Point; _fireLight.range = 16; _fireLight.color = new Color(1f, 0.6f, 0.3f);
            BuildCamp(V(w.CampCenter), map);
            foreach (var n in w.Resources.Nodes) _nodes.Add(BuildNode(n));
            _survivors = new GameObject("Mahsurlar").transform; _survivors.SetParent(_world); foreach (var x in w.Survivors) { var p = V(x.Pos); var t = Box(_survivors, p + Vector3.up * 0.5f, new Vector3(0.5f, 1f, 0.5f), new Color(0.86f, 0.52f, 0.18f)); Box(t, new Vector3(0, 2.6f, 0), new Vector3(0.5f, 3f, 0.5f), new Color(0.85f, 0.85f, 0.85f)); }
            BuildFog(map); if (_sun == null) { _sun = new GameObject("Güneş").AddComponent<Light>(); _sun.transform.SetParent(transform); _sun.type = LightType.Directional; _sun.shadows = LightShadows.Hard; }
            RefreshStructures();
        }

        private Transform Cone(Transform parent, Vector3 pos, Vector3 scale, Color c) { var g = new GameObject("koni", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.GetComponent<MeshFilter>().sharedMesh = _cone; g.GetComponent<MeshRenderer>().sharedMaterial = Mat(c); return g.transform; }

        private NodeView BuildNode(ResourceNode n)
        {
            var root = new GameObject(n.Kind.ToString()).transform; root.SetParent(_world, false); root.position = V(n.Pos); root.rotation = Quaternion.Euler(0, n.Id * 47, 0); var top = new GameObject("üst").transform; top.SetParent(root, false);
            switch (n.Kind)
            {
                case NodeKind.Tree: Box(root, new Vector3(0, 0.2f, 0), new Vector3(0.45f, 0.4f, 0.45f), new Color(0.42f, 0.28f, 0.18f)); Box(top, new Vector3(0, 0.8f, 0), new Vector3(0.35f, 1.4f, 0.35f), new Color(0.42f, 0.28f, 0.18f)); Cone(top, new Vector3(0, 1.2f, 0), new Vector3(1.5f, 2.2f, 1.5f), new Color(0.2f, 0.42f, 0.24f)); Cone(top, new Vector3(0, 2.4f, 0), new Vector3(1.1f, 2f, 1.1f), new Color(0.24f, 0.48f, 0.27f)); break;
                case NodeKind.FruitTree: Box(top, new Vector3(0, 0.8f, 0), new Vector3(0.3f, 1.6f, 0.3f), new Color(0.45f, 0.32f, 0.2f)); Box(top, new Vector3(0, 2.2f, 0), new Vector3(2.2f, 1.6f, 2.2f), new Color(0.36f, 0.6f, 0.28f), PrimitiveType.Sphere); for (int i = 0; i < 6; i++) Box(top, new Vector3(0, 2f, 0) + Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 1f, Vector3.one * 0.25f, new Color(0.85f, 0.2f, 0.15f), PrimitiveType.Sphere); break;
                case NodeKind.Bush: Box(root, new Vector3(0, 0.35f, 0), new Vector3(1.4f, 0.9f, 1.3f), new Color(0.28f, 0.5f, 0.26f), PrimitiveType.Sphere); for (int i = 0; i < 7; i++) Box(top, new Vector3(0, 0.55f, 0) + Quaternion.Euler(0, i * 51, 0) * Vector3.forward * 0.55f, Vector3.one * 0.16f, new Color(0.6f, 0.15f, 0.45f), PrimitiveType.Sphere); break;
                default:
                    var vein = n.Kind == NodeKind.Gold ? new Color(1f, 0.8f, 0.2f) : n.Kind == NodeKind.Iron ? new Color(0.72f, 0.42f, 0.3f) : new Color(0.62f, 0.62f, 0.62f);
                    for (int i = 0; i < 4; i++) { var r = Box(root, Quaternion.Euler(0, i * 97, 0) * Vector3.forward * 0.6f + Vector3.up * 0.4f, new Vector3(1.1f, 1.1f, 1f) * (1f - i * 0.12f), new Color(0.5f, 0.5f, 0.52f)); r.localRotation = Quaternion.Euler(i * 31, i * 73, i * 17); Box(r, new Vector3(0.2f, 0.42f, -0.2f), Vector3.one * 0.4f, vein); } break;
            }
            return n.Empty ? new NodeView { Root = root, Top = top, Fall = FallEnd, Size = 0 } : new NodeView { Root = root, Top = top };
        }

        private void BuildFog(MapConfig map)
        {
            _fog = new Texture2D(_w.Fog.Cols, _w.Fog.Rows, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; _fogPixels = new Color32[_w.Fog.Cols * _w.Fog.Rows];
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = "Sis"; g.transform.SetParent(_world, false); g.transform.SetPositionAndRotation(new Vector3(map.Width / 2, 0.06f, map.Height / 2), Quaternion.Euler(90, 0, 0)); g.transform.localScale = new Vector3(map.Width, map.Height, 1);
            var m = new Material(_a.Overlay); m.SetTexture("_BaseMap", _fog); g.GetComponent<Renderer>().sharedMaterial = m;
        }

        private const float FallEnd = 1.4f;
        /// <summary>Kaynağın görünen boyu, 0-1.</summary>
        public float NodeSize(int node) => _nodes[node].Size;
        public void OnGather(int node) { if (node < _nodes.Count) _nodes[node].Shake = 1f; }

        public void Tick(float dt)
        {
            if (_fogVersion != _w.Fog.Version)
            {
                _fogVersion = _w.Fog.Version; for (int i = 0; i < _fogPixels.Length; i++) _fogPixels[i] = new Color32(40, 52, 58, (byte)(_w.Fog.Seen[i] ? 0 : 225)); _fog.SetPixels32(_fogPixels); _fog.Apply(false);
                for (int i = 0; i < _nodes.Count; i++) _nodes[i].Root.gameObject.SetActive(_w.Fog.IsSeen(_w.Resources.Nodes[i].Pos));
            }
            for (int i = 0; i < _nodes.Count; i++)
            {
                var v = _nodes[i]; var n = _w.Resources.Nodes[i]; if (!v.Root.gameObject.activeSelf) continue; v.Shake = Mathf.MoveTowards(v.Shake, 0, dt * 3f);
                float full = n.Infinite ? 1 : Mathf.Clamp01(n.Amount / Mathf.Max(1f, _w.Config.Node(n.Kind).Amount)), shake = Mathf.Sin(v.Shake * 25f) * v.Shake * 3f;
                float size = n.Empty ? 0f : 1f; bool tree = n.Kind == NodeKind.Tree;
                if (tree)
                {
                    // Kesilen ağaç devrilir, sekip durur, sonra kütüğüyle birlikte kaybolur. Yenisi yerden büyür.
                    if (!n.Empty) { v.Fall = 0; v.Top.localRotation = Quaternion.Euler(shake + Mathf.Sin(Time.time * 1.1f + i) * 0.8f, 0, Mathf.Sin(Time.time * 0.9f + i * 2) * 0.8f); }
                    else { v.Fall = Mathf.Min(FallEnd, v.Fall + dt * 0.9f); float t = Mathf.Clamp01(v.Fall), bounce = v.Fall > 1f ? Mathf.Sin((v.Fall - 1f) * Mathf.PI / 0.4f) * 5f : 0; v.Top.localRotation = Quaternion.Euler(86f * t * t * t - bounce, 0, 0); if (v.Fall < FallEnd) size = 1f; }
                }
                else
                {
                    if (!n.Empty) size = Mathf.Lerp(0.4f, 1f, full); // tüketildikçe küçülür
                    if (n.Kind == NodeKind.Bush || n.Kind == NodeKind.FruitTree) v.Root.localRotation = Quaternion.Euler(shake, n.Id * 47, shake); if (n.Kind == NodeKind.Bush) v.Top.localScale = Vector3.one * Mathf.Max(0.001f, full);
                }
                v.Size = Mathf.MoveTowards(v.Size, size, dt * 1.4f); v.Root.localScale = Vector3.one * (v.Size * (1f + v.Shake * 0.03f));
            }
            for (int i = 0; i < _survivors.childCount && i < _w.Survivors.Count; i++) { var s = _w.Survivors[i]; _survivors.GetChild(i).gameObject.SetActive(!s.Joined && (_w.Cycle.Day >= s.FromDay || _w.Fog.IsSeen(s.Pos))); }
            TickCamp(dt); TickStructures();
            Light(dt);
        }

        private void Light(float dt)
        {
            // Hedef renklere yumuşak geçiş: gündüz beyaz, alacakaranlık turuncu, gece mavi, Kan Ayı kızıl.
            Color sun, sky; float power, height; bool blood = _w.Waves.IsBloodMoon(_w.Cycle.Night);
            switch (_w.Cycle.Phase) { case Phase.Dusk: sun = new Color(1f, 0.6f, 0.32f); sky = new Color(0.5f, 0.38f, 0.4f); power = 1f; height = 18; break; case Phase.Night: sun = blood ? new Color(1f, 0.35f, 0.3f) : new Color(0.5f, 0.62f, 1f); sky = blood ? new Color(0.3f, 0.16f, 0.18f) : new Color(0.2f, 0.25f, 0.38f); power = 0.6f; height = 48; break; case Phase.Dawn: sun = new Color(1f, 0.8f, 0.6f); sky = new Color(0.55f, 0.5f, 0.52f); power = 1f; height = 25; break; default: sun = new Color(1f, 0.96f, 0.88f); sky = new Color(0.6f, 0.65f, 0.7f); power = 1.25f; height = 52; break; }
            float k = 1f - Mathf.Exp(-0.9f * dt); _sun.color = Color.Lerp(_sun.color, sun, k); _sun.intensity = Mathf.Lerp(_sun.intensity, power, k); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, sky, k); _sun.transform.rotation = Quaternion.Slerp(_sun.transform.rotation, Quaternion.Euler(height, -40, 0), k);
            bool burning = _w.FireBurning || (_w.Cycle.Phase == Phase.Dusk && _w.Storage[ResourceKind.Wood] >= _w.Config.HeroRules.FireWood); float flick = 1f + Mathf.PerlinNoise(Time.time * 6f, 0) * 0.4f; _flame.localScale = Vector3.Lerp(_flame.localScale, burning ? new Vector3(0.35f, 0.9f * flick, 0.35f) : Vector3.zero, 1f - Mathf.Exp(-8f * dt)); _fireLight.intensity = burning ? 6f * flick : 0;
        }
        private void OnDestroy() { foreach (var m in _mats.Values) Destroy(m); if (_wire != null) Destroy(_wire); }
    }
}

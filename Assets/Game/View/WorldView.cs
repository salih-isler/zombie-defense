using System.Collections.Generic;
using UnityEngine;
using ZombieDefense.Sim;

namespace ZombieDefense.View
{
    /// <summary>Zemin, ev, kaynaklar, yapılar, sis ve ışık. Kuralları okur, değiştirmez.</summary>
    public sealed class WorldView : MonoBehaviour
    {
        public const float RoofHeight = 2.2f, WallHeight = 2.1f, FloorHeight = 0.1f; // RoofHeight: nöbet platformlarının üstü
        private sealed class NodeView { public Transform Root, Top; public float Shake, Fall, Size = 1f; }
        private readonly List<NodeView> _nodes = new List<NodeView>(); private readonly Dictionary<int, GameObject> _structures = new Dictionary<int, GameObject>(); private readonly Dictionary<Color, Material> _mats = new Dictionary<Color, Material>();
        private World _w; private GameAssets _a; private Transform _world, _survivors; private Texture2D _fog; private Color32[] _fogPixels; private int _fogVersion = -1; private Light _sun, _fireLight; private Transform _flame; private Mesh _cone; private Material _houseWalls; private readonly List<GameObject[]> _piles = new List<GameObject[]>(); private readonly int[] _pileShown = new int[5]; private float _houseFlash;
        private sealed class ToolSlot { public GameObject Root; public Renderer Head; public int Tier = -1; }
        private const int RackSlots = 5; private readonly List<ToolSlot> _axes = new List<ToolSlot>(), _picks = new List<ToolSlot>(); private ToolSlot _benchAxe, _benchPick;

        public static Vector3 FirePosition(World w) => new Vector3(w.Config.Map.HouseX + w.Config.Map.HouseHalf + 3f, 0, w.Config.Map.HouseY - 3f);
        public static Vector3 HomeSpot(World w, int hero) { int i = (hero - 1) % 6; return V(w.HouseCenter, FloorHeight) + new Vector3((i % 3 - 1) * 1.6f, 0, i < 3 ? -0.9f : -2.3f); }
        public static Vector3 DoorInside(World w) => V(w.Door, FloorHeight) + Vector3.left * 2f;
        public static Vector3 UnloadSpot(World w) => V(w.HouseCenter, FloorHeight) + new Vector3(0, 0, 1.3f);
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
            BuildHouse(V(w.HouseCenter), map.HouseHalf);
            foreach (var n in w.Resources.Nodes) _nodes.Add(BuildNode(n));
            _survivors = new GameObject("Mahsurlar").transform; _survivors.SetParent(_world); foreach (var x in w.Survivors) { var p = V(x.Pos); var t = Box(_survivors, p + Vector3.up * 0.5f, new Vector3(0.5f, 1f, 0.5f), new Color(0.86f, 0.52f, 0.18f)); Box(t, new Vector3(0, 2.6f, 0), new Vector3(0.5f, 3f, 0.5f), new Color(0.85f, 0.85f, 0.85f)); }
            BuildFog(map); if (_sun == null) { _sun = new GameObject("Güneş").AddComponent<Light>(); _sun.transform.SetParent(transform); _sun.type = LightType.Directional; _sun.shadows = LightShadows.Hard; }
            RefreshStructures();
        }

        /// <summary>Üstü açık ev: içerideki depo ve adamlar hep görünür. Kameraya bakan güney duvarı alçaktır.</summary>
        private void BuildHouse(Vector3 c, float half)
        {
            var wall = new Color(0.72f, 0.55f, 0.38f); var trim = new Color(0.45f, 0.3f, 0.22f); _houseWalls = Mat(wall); float s = half * 2, in_ = half - 0.1f, h = WallHeight, side = half - 0.75f;
            Box(_world, c + Vector3.up * (FloorHeight / 2), new Vector3(s, FloorHeight, s), new Color(0.6f, 0.46f, 0.32f)); for (int i = 1; i < 8; i++) Box(_world, c + new Vector3(0, FloorHeight, -half + i), new Vector3(s, 0.01f, 0.05f), new Color(0.48f, 0.36f, 0.25f));
            void part(Vector3 at, float x, float height, float z) { Box(_world, c + at + Vector3.up * (height / 2), new Vector3(x, height, z), wall); Box(_world, c + at + Vector3.up * (height + 0.04f), new Vector3(x + 0.08f, 0.08f, z + 0.08f), trim); }
            part(new Vector3(0, 0, in_), s, h, 0.2f); part(new Vector3(0, 0, -in_), s, 0.8f, 0.2f); part(new Vector3(-in_, 0, 0), 0.2f, h, s - 0.4f);
            foreach (int k in new[] { -1, 1 }) part(new Vector3(in_, 0, k * (half + 0.75f - 0.2f) / 2), 0.2f, h, side - 0.2f); // doğuda 1,5 m kapı boşluğu
            // Kapı: açık kanat, eşik ve paspas
            var leaf = Box(_world, c + new Vector3(half + 0.62f, 0.95f, -0.85f), new Vector3(1.35f, 1.9f, 0.1f), new Color(0.35f, 0.22f, 0.15f)); leaf.localRotation = Quaternion.Euler(0, 12, 0);
            Box(_world, c + new Vector3(half + 0.75f, 0.03f, 0), new Vector3(1.3f, 0.06f, 1.3f), new Color(0.62f, 0.55f, 0.42f)); Box(_world, c + new Vector3(in_, FloorHeight + 0.02f, 0), new Vector3(0.24f, 0.04f, 1.5f), trim);
            for (int i = 0; i < World.RoofSlots; i++) Box(_world, V(_w.RoofPosition(i), RoofHeight - 0.06f), new Vector3(1.1f, 0.12f, 1.1f), new Color(0.52f, 0.37f, 0.25f)); // duvarın üstünde, içeriyi kapatmaz
            Box(_world, c + new Vector3(0, FloorHeight + 0.015f, -1.6f), new Vector3(3.9f, 0.02f, 2.6f), new Color(0.55f, 0.22f, 0.2f));
            Treasury(c); ToolStores(c);
            // Yığınlar: her 10 birim için bir parça, sırası: odun, taş, demir, yiyecek, altın. Demir ve altın hazine odasında.
            _piles.Clear(); var colors = new[] { new Color(0.62f, 0.42f, 0.25f), new Color(0.66f, 0.66f, 0.68f), new Color(0.5f, 0.62f, 0.78f), new Color(0.85f, 0.3f, 0.25f), new Color(1f, 0.8f, 0.2f) };
            for (int p = 0; p < 5; p++)
            {
                float x = PileX[p]; Box(_world, c + new Vector3(x, FloorHeight + 0.04f, 2.9f), new Vector3(0.94f, 0.08f, 1.3f), trim); var pile = new GameObject[15]; _pileShown[p] = 0;
                for (int i = 0; i < pile.Length; i++) { var size = p == 0 ? new Vector3(0.26f, 0.22f, 1.2f) : p == 4 ? new Vector3(0.24f, 0.16f, 0.5f) : new Vector3(0.26f, 0.22f, 0.8f); pile[i] = Box(_world, c + new Vector3(x + (i % 3 - 1) * 0.29f, FloorHeight + 0.08f + size.y / 2 + i / 3 * (size.y + 0.02f), 2.9f), size, i % 2 == 0 ? colors[p] : colors[p] * 0.88f).gameObject; pile[i].SetActive(false); }
                _piles.Add(pile);
            }
        }
        private static readonly float[] PileX = { 0.2f, 1.3f, -3.2f, 2.4f, -2.15f };

        /// <summary>Kuzeybatı köşede alçak taş duvarlı hazine odası: altın, demir ve sandık. Evdeki tek bölme budur.</summary>
        private void Treasury(Vector3 c)
        {
            var stone = new Color(0.47f, 0.48f, 0.53f); var gold = new Color(0.95f, 0.74f, 0.2f); const float h = 0.75f, left = -3.8f, right = -0.75f, front = 1.55f, back = 3.8f;
            void wall(float x0, float x1, float z0, float z1) { var at = c + new Vector3((x0 + x1) / 2, 0, (z0 + z1) / 2); Box(_world, at + Vector3.up * (h / 2), new Vector3(x1 - x0, h, z1 - z0), stone); Box(_world, at + Vector3.up * (h + 0.03f), new Vector3(x1 - x0 + 0.06f, 0.06f, z1 - z0 + 0.06f), new Color(0.34f, 0.35f, 0.4f)); }
            Box(_world, c + new Vector3((left + right) / 2, FloorHeight + 0.015f, (front + back) / 2), new Vector3(right - left, 0.03f, back - front), new Color(0.33f, 0.34f, 0.39f));
            wall(right - 0.2f, right, front, back); wall(left, -2.9f, front, front + 0.2f); wall(-1.6f, right - 0.2f, front, front + 0.2f);
            foreach (float x in new[] { -2.9f, -1.6f }) { Box(_world, c + new Vector3(x, 0.55f, front + 0.1f), new Vector3(0.26f, 1.1f, 0.26f), stone); Box(_world, c + new Vector3(x, 1.2f, front + 0.1f), Vector3.one * 0.24f, gold, PrimitiveType.Sphere); }
            var chest = new Color(0.42f, 0.24f, 0.13f); var at = c + new Vector3(-1.3f, FloorHeight, 2.95f);
            Box(_world, at + Vector3.up * 0.22f, new Vector3(0.6f, 0.44f, 0.85f), chest); Box(_world, at + Vector3.up * 0.5f, new Vector3(0.66f, 0.14f, 0.91f), new Color(0.52f, 0.31f, 0.17f));
            foreach (int k in new[] { -1, 1 }) Box(_world, at + new Vector3(0, 0.3f, k * 0.26f), new Vector3(0.7f, 0.58f, 0.09f), gold);
        }

        /// <summary>Üç alet deposu: balta rafı, kazma rafı ve üretim tezgâhı. Raflar gerçekten depoda olan aletleri gösterir.</summary>
        private void ToolStores(Vector3 c)
        {
            _axes.Clear(); _picks.Clear(); var wood = new Color(0.4f, 0.27f, 0.18f); var board = new Color(0.68f, 0.52f, 0.35f);
            Transform stand(float x, float z)
            {
                foreach (int k in new[] { -1, 1 }) Box(_world, c + new Vector3(x + k * 0.72f, 0.35f, z + 0.3f), new Vector3(0.1f, 0.6f, 0.1f), wood);
                var top = new GameObject("raf").transform; top.SetParent(_world, false); top.localPosition = c + new Vector3(x, 0.5f, z); top.localRotation = Quaternion.Euler(-28, 0, 0); // kameraya dönük eğik tahta
                Box(top, Vector3.zero, new Vector3(1.7f, 0.08f, 1.15f), board); Box(top, new Vector3(0, 0.05f, -0.56f), new Vector3(1.7f, 0.14f, 0.07f), wood); Box(top, new Vector3(0, 0.05f, 0.56f), new Vector3(1.7f, 0.14f, 0.07f), wood); return top;
            }
            var a = stand(-2.95f, -0.75f); var p = stand(-2.95f, -2.65f);
            for (int i = 0; i < RackSlots; i++) { float x = (i - 2) * 0.32f; _axes.Add(MakeTool(a, new Vector3(x, 0.09f, 0), false)); _picks.Add(MakeTool(p, new Vector3(x, 0.09f, 0), true)); }
            var bench = c + new Vector3(2.95f, 0, -2.6f); Box(_world, bench + Vector3.up * 0.72f, new Vector3(1.6f, 0.12f, 1f), board); foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Box(_world, bench + new Vector3(i * 0.68f, 0.38f, k * 0.38f), new Vector3(0.12f, 0.6f, 0.12f), wood);
            Box(_world, bench + new Vector3(0.5f, 0.88f, 0.2f), new Vector3(0.36f, 0.2f, 0.22f), new Color(0.3f, 0.32f, 0.36f)); // örs
            var on = new GameObject("tezgâh").transform; on.SetParent(_world, false); on.localPosition = bench + new Vector3(-0.3f, 0.82f, 0); _benchAxe = MakeTool(on, Vector3.zero, false); _benchPick = MakeTool(on, Vector3.zero, true);
        }

        private ToolSlot MakeTool(Transform parent, Vector3 at, bool pick)
        {
            var root = new GameObject(pick ? "kazma" : "balta").transform; root.SetParent(parent, false); root.localPosition = at; Box(root, Vector3.zero, new Vector3(0.06f, 0.06f, 0.9f), new Color(0.5f, 0.33f, 0.2f));
            var head = pick ? Box(root, new Vector3(0, 0.03f, 0.36f), new Vector3(0.3f, 0.09f, 0.09f), Color.gray) : Box(root, new Vector3(0.07f, 0.03f, 0.32f), new Vector3(0.18f, 0.08f, 0.26f), Color.gray);
            root.gameObject.SetActive(false); return new ToolSlot { Root = root.gameObject, Head = head.GetComponent<Renderer>() };
        }
        private void Show(ToolSlot s, int tier) { if (s.Tier == tier) return; s.Tier = tier; s.Root.SetActive(tier >= 0); if (tier >= 0) s.Head.sharedMaterial = Mat(HeroView.ToolColor(tier)); }
        private void ShowTools()
        {
            int a = 0, p = 0; foreach (var t in _w.Tools.Tools) { if (t.Holder != 0) continue; if (t.Kind == ToolKind.Axe) { if (a < RackSlots) Show(_axes[a++], t.Tier); } else if (p < RackSlots) Show(_picks[p++], t.Tier); }
            while (a < RackSlots) Show(_axes[a++], -1); while (p < RackSlots) Show(_picks[p++], -1);
            Show(_benchAxe, _w.Tools.Crafting == ToolKind.Axe ? _w.Tools.CraftTier : -1); Show(_benchPick, _w.Tools.Crafting == ToolKind.Pickaxe ? _w.Tools.CraftTier : -1);
        }

        private void Piles()
        {
            for (int p = 0; p < _piles.Count; p++)
            {
                int amount = p == 0 ? _w.Storage[ResourceKind.Wood] : p == 1 ? _w.Storage[ResourceKind.Stone] : p == 2 ? _w.Storage[ResourceKind.Iron] : p == 3 ? _w.Storage[ResourceKind.Food] : _w.Wallet.Gold, n = Mathf.Min(15, (amount + 9) / 10);
                if (n == _pileShown[p]) continue; _pileShown[p] = n; for (int i = 0; i < 15; i++) _piles[p][i].SetActive(i < n);
            }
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

        public void RefreshStructures()
        {
            foreach (var g in _structures.Values) Destroy(g); _structures.Clear();
            foreach (var s in _w.Grid.Structures)
            {
                var root = new GameObject(s.Kind + " " + s.Id).transform; root.SetParent(_world, false); root.position = V(s.Center); _structures[s.Id] = root.gameObject;
                if (s.Kind == StructureKind.Tower) { Box(root, new Vector3(0, 1.6f, 0), new Vector3(1.5f, 3.2f, 1.5f), new Color(0.5f, 0.38f, 0.28f)); Box(root, new Vector3(0, 3.35f, 0), new Vector3(2f, 0.3f, 2f), new Color(0.4f, 0.3f, 0.22f)); continue; }
                var c = s.Tier == WallTier.Wood ? new Color(0.55f, 0.38f, 0.24f) : s.Tier == WallTier.Stone ? new Color(0.58f, 0.58f, 0.6f) : new Color(0.38f, 0.42f, 0.48f); if (s.Gate) c = Color.Lerp(c, new Color(0.9f, 0.7f, 0.3f), 0.5f); float h = s.Gate ? 1.1f : 1.7f;
                Box(root, new Vector3(0, h / 2, 0), new Vector3(0.7f, h, 0.7f), c);
                // Komşuya doğru uzanan kollar, köşeleri kendiliğinden birleştirir.
                Arm(s, root, 2, 0, h, c); Arm(s, root, -1, 0, h, c); Arm(s, root, 0, 2, h, c); Arm(s, root, 0, -1, h, c);
            }
        }
        private void Arm(Structure s, Transform root, int dx, int dy, float h, Color c)
        {
            bool any = false; for (int i = 0; i < 2; i++) any |= _w.Grid.At(s.X + dx + (dx == 0 ? i : 0), s.Y + dy + (dy == 0 ? i : 0)) > 0; if (!any) return;
            float x = dx == 0 ? 0 : dx > 0 ? 0.65f : -0.65f, z = dy == 0 ? 0 : dy > 0 ? 0.65f : -0.65f; Box(root, new Vector3(x, h * 0.45f, z), new Vector3(dx == 0 ? 0.45f : 0.7f, h * 0.9f, dy == 0 ? 0.45f : 0.7f), c);
        }

        private const float FallEnd = 1.4f;
        /// <summary>Kaynağın görünen boyu, 0-1.</summary>
        public float NodeSize(int node) => _nodes[node].Size;
        public void OnGather(int node) { if (node < _nodes.Count) _nodes[node].Shake = 1f; }
        private float _nextFlash; public bool FlashEnabled = true;
        /// <summary>Ev saniyede en çok 3 kez parlar; hızlı yanıp sönme rahatsız eder.</summary>
        public void OnHouseHit() { if (!FlashEnabled || Time.unscaledTime < _nextFlash) return; _nextFlash = Time.unscaledTime + 0.35f; _houseFlash = 1f; }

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
            _houseFlash = Mathf.MoveTowards(_houseFlash, 0, dt * 5f); Piles(); ShowTools(); _houseWalls.color = Color.Lerp(new Color(0.72f, 0.55f, 0.38f), new Color(1f, 0.35f, 0.25f), _houseFlash);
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
        private void OnDestroy() { foreach (var m in _mats.Values) Destroy(m); }
    }
}

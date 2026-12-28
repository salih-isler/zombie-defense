using System.Collections.Generic;
using UnityEngine;
using ZombieDefense.Sim;

namespace ZombieDefense.View
{
    /// <summary>Kurulan yapıların görünüşü. Depolar gerçek miktarı, alet tezgâhı boştaki aletleri gösterir.</summary>
    public sealed partial class WorldView
    {
        private sealed class ToolSlot { public GameObject Root; public Renderer Head; public int Tier = -1; }
        private sealed class Stock { public ResourceKind Kind; public GameObject[] Pieces; public int Shown; }
        private readonly List<ToolSlot> _axes = new List<ToolSlot>(), _picks = new List<ToolSlot>(); private ToolSlot _benchAxe, _benchPick; private readonly List<Stock> _stocks = new List<Stock>();
        private static readonly Color Plank = new Color(0.66f, 0.5f, 0.33f), Beam = new Color(0.42f, 0.29f, 0.19f), Iron = new Color(0.3f, 0.32f, 0.36f), Rock = new Color(0.6f, 0.6f, 0.61f), Army = new Color(0.33f, 0.37f, 0.23f);

        public void RefreshStructures()
        {
            foreach (var g in _structures.Values) Destroy(g); _structures.Clear(); _stocks.Clear(); _axes.Clear(); _picks.Clear(); _benchAxe = _benchPick = null;
            foreach (var s in _w.Grid.Structures)
            {
                var root = new GameObject(s.Kind + " " + s.Id).transform; root.SetParent(_world, false); root.position = V(s.Center); _structures[s.Id] = root.gameObject; Model(root, s.Kind, s.Tier, s.Gate, true); if (s.Kind != StructureKind.Wall) continue;
                // Komşuya doğru uzanan kollar, köşeleri kendiliğinden birleştirir.
                var c = WallColor(s.Tier, s.Gate); float h = WallTop(s.Gate); Arm(s, root, 2, 0, h, c); Arm(s, root, -1, 0, h, c); Arm(s, root, 0, 2, h, c); Arm(s, root, 0, -1, h, c);
            }
        }
        /// <summary>Sürüklenen yapının önizlemesi: boş rafıyla aynı model.</summary>
        public Transform Preview(StructureKind kind, WallTier tier, bool gate, Transform parent)
        {
            var root = new GameObject("önizleme").transform; root.SetParent(parent, false); Model(root, kind, tier, gate, false); if (kind != StructureKind.Wall) return root;
            foreach (int k in new[] { -1, 1 }) Box(root, new Vector3(k * 0.65f, WallTop(gate) * 0.45f, 0), new Vector3(0.7f, WallTop(gate) * 0.9f, 0.45f), WallColor(tier, gate)); return root;
        }

        private static float WallTop(bool gate) => gate ? 1.1f : 1.7f;
        private static Color WallColor(WallTier t, bool gate) { var c = t == WallTier.Wood ? new Color(0.55f, 0.38f, 0.24f) : t == WallTier.Stone ? new Color(0.58f, 0.58f, 0.6f) : new Color(0.38f, 0.42f, 0.48f); return gate ? Color.Lerp(c, new Color(0.9f, 0.7f, 0.3f), 0.5f) : c; }
        private void Arm(Structure s, Transform root, int dx, int dy, float h, Color c)
        {
            bool any = false; for (int i = 0; i < 2; i++) { int id = _w.Grid.At(s.X + dx + (dx == 0 ? i : 0), s.Y + dy + (dy == 0 ? i : 0)); any |= id > 0 && _w.Grid.Find(id).Kind == StructureKind.Wall; } if (!any) return;
            float x = dx == 0 ? 0 : dx > 0 ? 0.65f : -0.65f, z = dy == 0 ? 0 : dy > 0 ? 0.65f : -0.65f; Box(root, new Vector3(x, h * 0.45f, z), new Vector3(dx == 0 ? 0.45f : 0.7f, h * 0.9f, dy == 0 ? 0.45f : 0.7f), c);
        }

        private void Model(Transform r, StructureKind kind, WallTier tier, bool gate, bool live)
        {
            switch (kind)
            {
                case StructureKind.Wall: Box(r, new Vector3(0, WallTop(gate) / 2, 0), new Vector3(0.7f, WallTop(gate), 0.7f), WallColor(tier, gate)); break;
                case StructureKind.Tower: Box(r, new Vector3(0, 1.6f, 0), new Vector3(1.5f, 3.2f, 1.5f), new Color(0.5f, 0.38f, 0.28f)); Box(r, new Vector3(0, 3.35f, 0), new Vector3(2f, 0.3f, 2f), new Color(0.4f, 0.3f, 0.22f)); break;
                case StructureKind.ToolBench: ToolBench(r, live); break;
                case StructureKind.Grindstone:
                    Pad(r); foreach (int z in new[] { -1, 1 }) foreach (int x in new[] { -1, 1 }) Box(r, new Vector3(x * 0.3f, 0.42f, z * 0.2f), new Vector3(0.12f, 0.95f, 0.1f), Beam).localRotation = Quaternion.Euler(0, 0, x * 18);
                    Box(r, new Vector3(0, 0.78f, 0), new Vector3(1.05f, 0.09f, 1.05f), Rock, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90, 0, 0); Box(r, new Vector3(0, 0.78f, 0), new Vector3(0.62f, 0.095f, 0.62f), Rock * 0.88f, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90, 0, 0);
                    Box(r, new Vector3(0, 0.78f, -0.18f), new Vector3(0.12f, 0.12f, 0.46f), Iron); Box(r, new Vector3(0.14f, 0.78f, -0.4f), new Vector3(0.34f, 0.07f, 0.07f), Iron); Box(r, new Vector3(0.7f, 0.2f, 0.35f), new Vector3(0.42f, 0.18f, 0.42f), Beam, PrimitiveType.Cylinder); Box(r, new Vector3(0.7f, 0.385f, 0.35f), new Vector3(0.34f, 0.01f, 0.34f), new Color(0.32f, 0.5f, 0.6f), PrimitiveType.Cylinder); // su kovası
                    break;
                case StructureKind.WeaponBench:
                    Pad(r); Table(r, -0.2f, 1.75f, 0.95f); void gun(Transform p, Vector3 at, float turn) { var g = new GameObject("tüfek").transform; g.SetParent(p, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0, turn, 0); Box(g, Vector3.zero, new Vector3(0.95f, 0.06f, 0.08f), Iron); Box(g, new Vector3(-0.42f, 0, -0.03f), new Vector3(0.36f, 0.07f, 0.15f), Beam); Box(g, new Vector3(0, 0.05f, 0), new Vector3(0.24f, 0.05f, 0.05f), new Color(0.12f, 0.12f, 0.14f)); }
                    gun(r, new Vector3(-0.1f, 0.83f, -0.32f), 8); var rack = new GameObject("askı").transform; rack.SetParent(r, false); rack.localPosition = new Vector3(0, 1.12f, 0.55f); rack.localRotation = Quaternion.Euler(-68, 0, 0); Box(rack, Vector3.zero, new Vector3(1.7f, 0.07f, 0.8f), Plank * 0.85f); gun(rack, new Vector3(0.05f, 0.09f, 0.18f), 0); gun(rack, new Vector3(-0.05f, 0.09f, -0.16f), 0);
                    Box(r, new Vector3(0.62f, 0.9f, 0.02f), new Vector3(0.36f, 0.24f, 0.28f), Army); Box(r, new Vector3(0.62f, 1.03f, 0.02f), new Vector3(0.38f, 0.04f, 0.3f), Army * 0.8f); break; // cephane kutusu
                case StructureKind.WoodStore:
                    Pad(r); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Box(r, new Vector3(x * 0.62f, 0.62f, z * 0.72f), new Vector3(0.12f, 1.2f, 0.12f), Beam); foreach (int x in new[] { -1, 1 }) Box(r, new Vector3(x * 0.62f, 0.1f, 0), new Vector3(0.14f, 0.12f, 1.6f), Beam);
                    if (live) Pieces(r, ResourceKind.Wood, i => { var p = new Vector3(0, 0.29f + i / 4 * 0.27f, (i % 4 - 1.5f) * 0.31f + (i / 4 % 2 == 1 ? 0.06f : -0.03f)); var t = Box(r, p, new Vector3(0.29f, 0.88f, 0.29f), i % 2 == 0 ? new Color(0.6f, 0.41f, 0.25f) : new Color(0.52f, 0.35f, 0.21f), PrimitiveType.Cylinder); t.localRotation = Quaternion.Euler(0, 0, 90); foreach (int k in new[] { -1, 1 }) Box(t, new Vector3(0, k * 1.005f, 0), new Vector3(0.82f, 0.006f, 0.82f), new Color(0.84f, 0.68f, 0.46f), PrimitiveType.Cylinder); return t; });
                    break;
                case StructureKind.StoneStore:
                    Pad(r); Box(r, new Vector3(0, 0.32f, 0.8f), new Vector3(1.8f, 0.6f, 0.16f), Rock * 0.8f); foreach (int x in new[] { -1, 1 }) Box(r, new Vector3(x * 0.82f, 0.25f, 0), new Vector3(0.16f, 0.46f, 1.5f), Rock * 0.72f); Box(r, new Vector3(0, 0.12f, -0.8f), new Vector3(1.8f, 0.2f, 0.14f), Rock * 0.76f);
                    if (live) Pieces(r, ResourceKind.Stone, i => { int layer = i / 8, k = i % 8; var p = layer == 0 ? new Vector3((k % 4 - 1.5f) * 0.37f, 0.22f, k / 4 * 0.52f - 0.3f) : new Vector3((k % 4 - 1.5f) * 0.34f, 0.5f, 0.08f); var t = Box(r, p, new Vector3(0.42f, 0.36f, 0.44f), i % 3 == 0 ? Rock * 1.12f : i % 3 == 1 ? Rock : Rock * 0.9f); t.localRotation = Quaternion.Euler(i * 23 % 30, i * 67, i * 41 % 28); return t; });
                    break;
                case StructureKind.IronStore:
                    Pad(r); foreach (int z in new[] { -1, 0, 1 }) Box(r, new Vector3(0, 0.1f, z * 0.55f), new Vector3(1.6f, 0.1f, 0.2f), Plank); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Box(r, new Vector3(x * 0.84f, 0.5f, z * 0.74f), new Vector3(0.1f, 0.96f, 0.1f), Iron); foreach (int z in new[] { -1, 1 }) Box(r, new Vector3(0, 0.62f, z * 0.74f), new Vector3(1.7f, 0.06f, 0.06f), Iron); foreach (int x in new[] { -1, 1 }) Box(r, new Vector3(x * 0.84f, 0.62f, 0), new Vector3(0.06f, 0.06f, 1.5f), Iron);
                    if (live) Pieces(r, ResourceKind.Iron, i => { int layer = i / 4, k = i % 4; bool cross = layer % 2 == 1; float a = (k - 1.5f) * 0.32f; var t = Box(r, new Vector3(cross ? a : 0, 0.24f + layer * 0.17f, cross ? 0 : a), cross ? new Vector3(0.25f, 0.15f, 1.15f) : new Vector3(1.15f, 0.15f, 0.25f), i % 2 == 0 ? new Color(0.55f, 0.6f, 0.67f) : new Color(0.47f, 0.52f, 0.59f)); return t; });
                    break;
                case StructureKind.FoodStore:
                    Pad(r); foreach (int x in new[] { -1, 1 }) { var c = new Vector3(x * 0.45f, 0, -0.25f); Box(r, c + Vector3.up * 0.12f, new Vector3(0.8f, 0.08f, 0.9f), Plank * 0.7f); foreach (int k in new[] { -1, 1 }) { Box(r, c + new Vector3(k * 0.4f, 0.28f, 0), new Vector3(0.06f, 0.4f, 0.96f), Plank); Box(r, c + new Vector3(0, 0.28f, k * 0.45f), new Vector3(0.8f, 0.4f, 0.06f), Plank * 0.92f); } }
                    foreach (int x in new[] { -1, 0, 1 }) { Box(r, new Vector3(x * 0.52f, 0.36f, 0.62f), new Vector3(0.5f, 0.7f, 0.42f), new Color(0.75f, 0.65f, 0.47f), PrimitiveType.Sphere); Box(r, new Vector3(x * 0.52f, 0.72f, 0.62f), new Vector3(0.16f, 0.1f, 0.16f), Rope); } // çuvallar
                    if (live) Pieces(r, ResourceKind.Food, i => Box(r, new Vector3((i % 2 == 0 ? -0.45f : 0.45f) + (i / 2 % 2 - 0.5f) * 0.36f, 0.36f + (i >= 8 ? 0.04f : 0), -0.25f + (i / 4 - 1) * 0.28f), Vector3.one * 0.32f, i % 5 == 0 ? new Color(0.5f, 0.68f, 0.25f) : i % 3 == 0 ? new Color(0.92f, 0.6f, 0.2f) : new Color(0.82f, 0.24f, 0.18f), PrimitiveType.Sphere));
                    break;
            }
        }
        private void Pad(Transform r) => Box(r, new Vector3(0, 0.02f, 0), new Vector3(1.94f, 0.04f, 1.94f), Earth);
        private void Table(Transform r, float z, float w, float d) { Box(r, new Vector3(0, 0.74f, z), new Vector3(w, 0.1f, d), Plank); foreach (int x in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Box(r, new Vector3(x * (w / 2 - 0.12f), 0.36f, z + k * (d / 2 - 0.12f)), new Vector3(0.12f, 0.7f, 0.12f), Beam); }
        private const int StockPieces = 12;
        private void Pieces(Transform r, ResourceKind kind, System.Func<int, Transform> make) { var s = new Stock { Kind = kind, Pieces = new GameObject[StockPieces] }; for (int i = 0; i < StockPieces; i++) { s.Pieces[i] = make(i).gameObject; s.Pieces[i].SetActive(false); } _stocks.Add(s); }

        /// <summary>Önde tezgâh ve örs, arkada boştaki aletlerin asıldığı eğik tahta.</summary>
        private void ToolBench(Transform r, bool live)
        {
            Pad(r); Table(r, -0.38f, 1.75f, 0.8f); Box(r, new Vector3(0.6f, 0.86f, -0.36f), new Vector3(0.18f, 0.16f, 0.2f), Iron); Box(r, new Vector3(0.56f, 0.98f, -0.36f), new Vector3(0.48f, 0.12f, 0.24f), Iron);
            var board = new GameObject("askı").transform; board.SetParent(r, false); board.localPosition = new Vector3(0, 0.98f, 0.48f); board.localRotation = Quaternion.Euler(-52, 0, 0); Box(board, Vector3.zero, new Vector3(1.8f, 0.07f, 1f), Plank * 0.85f); foreach (int x in new[] { -1, 1 }) Box(r, new Vector3(x * 0.8f, 0.5f, 0.62f), new Vector3(0.1f, 1f, 0.1f), Beam);
            if (!live) { for (int i = 0; i < 6; i++) Show(MakeTool(board, new Vector3((i - 2.5f) * 0.29f, 0.09f, 0), i % 2 == 1), 1); return; }
            for (int i = 0; i < 6; i++) (i % 2 == 0 ? _axes : _picks).Add(MakeTool(board, new Vector3((i - 2.5f) * 0.29f, 0.09f, 0), i % 2 == 1));
            var on = new GameObject("tezgâhtaki").transform; on.SetParent(r, false); on.localPosition = new Vector3(-0.3f, 0.84f, -0.38f); on.localRotation = Quaternion.Euler(0, 62, 0); _benchAxe = MakeTool(on, Vector3.zero, false); _benchPick = MakeTool(on, Vector3.zero, true);
        }
        private ToolSlot MakeTool(Transform parent, Vector3 at, bool pick)
        {
            var root = new GameObject(pick ? "kazma" : "balta").transform; root.SetParent(parent, false); root.localPosition = at; Box(root, Vector3.zero, new Vector3(0.06f, 0.06f, 0.84f), new Color(0.5f, 0.33f, 0.2f));
            var head = pick ? Box(root, new Vector3(0, 0.03f, 0.34f), new Vector3(0.28f, 0.09f, 0.09f), Color.gray) : Box(root, new Vector3(0.07f, 0.03f, 0.3f), new Vector3(0.18f, 0.08f, 0.24f), Color.gray);
            root.gameObject.SetActive(false); return new ToolSlot { Root = root.gameObject, Head = head.GetComponent<Renderer>() };
        }
        private void Show(ToolSlot s, int tier) { if (s.Tier == tier) return; s.Tier = tier; s.Root.SetActive(tier >= 0); if (tier >= 0) s.Head.sharedMaterial = Mat(HeroView.ToolColor(tier)); }

        private void TickStructures()
        {
            foreach (var s in _stocks)
            {
                int n = Mathf.Min(StockPieces, (_w.Storage[s.Kind] * StockPieces + _w.Storage.Limit(s.Kind) - 1) / _w.Storage.Limit(s.Kind)); if (n == s.Shown) continue; s.Shown = n; for (int i = 0; i < StockPieces; i++) s.Pieces[i].SetActive(i < n);
            }
            if (_benchAxe == null) return; int a = 0, p = 0;
            foreach (var t in _w.Tools.Tools) { if (t.Holder != 0) continue; if (t.Kind == ToolKind.Axe) { if (a < _axes.Count) Show(_axes[a++], t.Tier); } else if (p < _picks.Count) Show(_picks[p++], t.Tier); }
            while (a < _axes.Count) Show(_axes[a++], -1); while (p < _picks.Count) Show(_picks[p++], -1);
            Show(_benchAxe, _w.Tools.Crafting == ToolKind.Axe ? _w.Tools.CraftTier : -1); Show(_benchPick, _w.Tools.Crafting == ToolKind.Pickaxe ? _w.Tools.CraftTier : -1);
        }
    }
}

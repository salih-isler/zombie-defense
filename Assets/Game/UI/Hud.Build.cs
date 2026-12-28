using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using ZombieDefense.Sim;

namespace ZombieDefense.UI
{
    /// <summary>İnşa paneli: sağda açılır başlıklar. Yapıya dokununca bilgi kartı çıkar, tutup haritaya sürükleyince kurulur.</summary>
    public sealed partial class Hud
    {
        private const float PanelWidth = 340;
        private VisualElement _panel, _groups, _card, _tools, _hint; private Label _hintText; private BuildGroup? _group = BuildGroup.Wall; private BuildItem? _chosen; private bool _cardOpen, _carrying, _building; private int _buildHash;

        private void MakeBuild()
        {
            _building = _cardOpen = _carrying = false; _chosen = null; _buildHash = 0;
            _panel = Paper(Box(_safe), "kagit", 26, 20); var s = _panel.style; s.position = Position.Absolute; s.right = -10; s.top = -4; s.bottom = -6; s.width = PanelWidth;
            var head = Row(_panel); head.style.justifyContent = Justify.SpaceBetween; head.style.flexShrink = 0; Text(head, "İnşa", 34, true); var x = Btn(head, "", Plain, () => _do.ToggleBuild(), "s_kapat"); x.name = "Bitti"; x.style.marginRight = -20; x.style.marginTop = x.style.marginBottom = -8; _groups = Column(_panel);
            _tools = Row(_safe); _tools.style.position = Position.Absolute; _tools.style.left = 0; _tools.style.bottom = 0; Btn(_tools, "Geri al", Plain, () => _do.UndoBuild(), "h_geri", true); Btn(_tools, "Hepsini onar", Plain, () => _do.RepairAll(), "h_onar", true); Btn(_tools, "Surları yükselt", Plain, () => _do.UpgradeAll(), "h_yukselt", true);
            _hint = Column(_safe); _hint.style.position = Position.Absolute; _hint.style.top = 104; _hint.style.left = 0; _hint.style.right = PanelWidth; _hint.style.alignItems = Align.Center; var paper = Paper(Box(_hint), "serit", 34, 13); paper.pickingMode = PickingMode.Ignore; _hintText = Text(paper, "", 20, true); _hintText.style.marginRight = 0;
            _card = Paper(Box(_safe), "kagit", 30, 24); _card.style.position = Position.Absolute; _card.style.right = PanelWidth - 8; _card.style.top = 212; _card.style.width = 330; ShowBuild(false); Show(_card, false);
        }

        /// <summary>Pencere açılınca panel çekilir, kapanınca döner. Kaynak listesi panelin soluna kayar.</summary>
        private void ShowBuild(bool on) { Show(_panel, on); Show(_tools, on && !_carrying); Show(_hint, on); Show(_card, on && _cardOpen && !_carrying); _res.style.marginRight = _w.Builder.IsOpen ? PanelWidth - 4 : 0; }
        /// <summary>drawing: haritada sur çiziliyor ya da yapı taşınıyor; kart önünü kapatmasın.</summary>
        public void SetBuild(bool on, string text, bool drawing = false)
        {
            if (on != _building) { _building = on; _cardOpen = _carrying = false; _chosen = null; _buildHash = 0; _panel.style.opacity = 1; Clear(); }
            if (!on) return; _hintText.text = text; if (drawing) _cardOpen = false; ShowBuild(!WindowOpen);
            int hash = HashCode.Combine(HashCode.Combine(_w.Wallet.Gold, _w.Storage[ResourceKind.Wood], _w.Storage[ResourceKind.Stone], _w.Storage[ResourceKind.Iron]), _w.Grid.Version, _w.Level.Level, _group, _chosen, _cardOpen);
            if (hash == _buildHash || _carrying || _buildHash != 0 && Held()) return; _buildHash = hash; Groups(); if (_cardOpen && _chosen.HasValue) Card(_chosen.Value);
        }
        /// <summary>Panelde bir başlığı açar; deneme oyunu da kullanır.</summary>
        public void OpenGroup(BuildGroup? g) { _group = g; _cardOpen = false; Choose(null); }
        public bool CardOpen => _cardOpen;

        private static readonly (BuildGroup group, string name, string icon)[] GroupList = { (BuildGroup.Wall, "Duvar", "s_sur"), (BuildGroup.Workshop, "Atölye", "s_atolye"), (BuildGroup.Store, "Depo", "s_depo") };
        private IEnumerable<BuildItem> ItemsOf(BuildGroup g)
        {
            if (g == BuildGroup.Wall) { foreach (var w in _w.Config.Walls) yield return BuildItem.Wall(w.Tier); yield return BuildItem.GateItem; yield break; }
            foreach (var c in _w.Config.Buildings) if (c.Group == g) yield return BuildItem.Of(c.Kind);
        }
        private string NameOf(BuildItem i) => i.Gate ? "Kapı" : i.Kind == StructureKind.Wall ? _w.Config.Walls[(int)i.Tier].Name : _w.Config.Building(i.Kind).Name;
        private static readonly Color[] TierInk = { new Color(0.5f, 0.31f, 0.15f), new Color(0.42f, 0.42f, 0.43f), new Color(0.24f, 0.33f, 0.45f) };
        /// <summary>Yapının simgesi. Depolar kendi kaynağının renkli simgesini taşır.</summary>
        private VisualElement ItemIcon(VisualElement p, BuildItem i, float size, bool faded)
        {
            VisualElement e; if (GameConfig.IsBuilding(i.Kind) && _w.Config.Building(i.Kind).Group == BuildGroup.Store) e = Icon(p, ResourceIcon(_w.Config.Building(i.Kind).Resource), size);
            else e = Art(p, i.Gate ? "s_kapi" : i.Kind == StructureKind.Wall ? "s_sur" : i.Kind == StructureKind.ToolBench ? "s_alet" : i.Kind == StructureKind.Grindstone ? "s_bileme" : "s_cephane", size, i.Kind == StructureKind.Wall ? TierInk[(int)i.Tier] : Ink);
            e.name = "renkli"; e.style.opacity = faded ? 0.35f : 1; return e;
        }
        private static string ResourceIcon(ResourceKind k) => k == ResourceKind.Wood ? "odun" : k == ResourceKind.Stone ? "tas" : k == ResourceKind.Iron ? "demir" : "yiyecek";

        private void Groups()
        {
            _groups.Clear(); bool first = true;
            foreach (var g in GroupList)
            {
                if (!first) Divider(_groups); first = false; bool open = _group == g.group; var group = g.group;
                var b = Btn(_groups, g.name, Plain, () => { _group = _group == group ? null : (BuildGroup?)group; _cardOpen = false; Choose(null); }, g.icon, false, 25); b.style.marginTop = b.style.marginBottom = 0; b.style.marginLeft = b.style.marginRight = -8; b.style.justifyContent = Justify.FlexStart; Pad(b, 12, 0);
                var sign = Text(b, open ? "-" : "+", 32, true); sign.style.position = Position.Absolute; sign.style.right = 16; if (!open) continue;
                var grid = Row(_groups, true); grid.style.marginLeft = grid.style.marginRight = -10; foreach (var i in ItemsOf(group)) Cell(grid, i);
            }
        }
        private void Cell(VisualElement grid, BuildItem i)
        {
            bool locked = !_w.Builder.Unlocked(i), full = !i.Gate && _w.Grid.Count(i.Kind) >= _w.Builder.LimitOf(i); var b = Btn(grid, NameOf(i), Plain, () => { if (_dragged) { _dragged = false; return; } bool same = _cardOpen && _chosen.HasValue && _chosen.Value.Equals(i); _cardOpen = !same; Choose(same ? null : (BuildItem?)i); }, null, true);
            b.Clear(); b.style.width = Length.Percent(50); b.style.minHeight = 100; b.style.marginLeft = b.style.marginRight = b.style.marginTop = b.style.marginBottom = 0; ItemIcon(b, i, 38, locked || full); var name = Text(b, NameOf(i), 16, true); name.style.marginRight = 0; name.style.whiteSpace = WhiteSpace.NoWrap;
            if (locked || full) { var why = Row(b); why.name = "renkli"; if (locked) Art(why, "s_kilit", 18, Red).style.marginRight = 4; var l = Text(why, locked ? $"{_w.Builder.LevelOf(i)}. seviye" : "kuruldu", 15); l.style.color = locked ? Red : InkSoft; }
            else { var price = Row(b); price.name = "renkli"; Price(price, _w.Builder.CostOf(i), 16); if (!_w.CanPay(_w.Builder.CostOf(i))) foreach (var e in price.Children()) if (e is Label l) l.style.color = Red; }
            if (_chosen.HasValue && _chosen.Value.Equals(i)) { Look(b, Accent); b.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); }
            Draggable(b, i);
        }
        private void Choose(BuildItem? i) { _chosen = i; _do.PickBuild(i); _buildHash = 0; }

        /// <summary>Bilgi kartı: ne işe yarar, ne kadar dayanır, neye mal olur, nasıl kurulur.</summary>
        private void Card(BuildItem i)
        {
            _card.Clear(); bool wall = i.Kind == StructureKind.Wall; var top = Row(_card); ItemIcon(top, i, 54, false).style.marginRight = 14; var name = Column(top); name.style.flexShrink = 1; Text(name, NameOf(i), 26, true); int have = _w.Grid.Count(i.Kind), max = _w.Builder.LimitOf(i); Soft(name, wall ? $"{have} parça kurulu, en çok {max}" : $"{have}/{max} kurulu", 16);
            Text(_card, i.Gate ? "Adamların surdan buradan geçer. Kurulu bir surun üstüne de bırakabilirsin." : wall ? _w.Config.Walls[(int)i.Tier].Info : _w.Config.Building(i.Kind).Info, 18).style.marginTop = 6;
            var facts = Row(_card); facts.style.marginTop = 6; Art(facts, "s_can", 24, Ink).style.marginRight = 6; Text(facts, $"{_w.Builder.MaxHpOf(i.Kind, i.Tier):0} can", 19).style.marginRight = 18; if (!wall) Bonus(facts, _w.Config.Building(i.Kind));
            Divider(_card); var pay = Row(_card); Price(pay, _w.Builder.CostOf(i), 21); bool locked = !_w.Builder.Unlocked(i); var note = Text(pay, locked ? $"{_w.Builder.LevelOf(i)}. seviyede açılır" : !wall && have >= max ? "Hepsi kuruldu" : _w.CanPay(_w.Builder.CostOf(i)) ? "" : "Malzeme yetmiyor", 18); note.style.color = Red; note.style.marginLeft = 10;
            if (!locked) Soft(_card, i.Line ? "Tutup haritaya bırak ya da haritada parmağınla yol çiz." : "Kurmak için tutup haritaya sürükle.", 17).style.marginTop = 4;
        }
        private static void Bonus(VisualElement row, BuildingConfig c)
        {
            if (c.Capacity > 0) { Icon(row, ResourceIcon(c.Resource), 26).style.marginRight = 6; Text(row, $"+{c.Capacity} yer", 19); }
            else if (c.Bonus > 0) { Art(row, c.Kind == StructureKind.WeaponBench ? "s_hasar" : "s_hiz", 24, Ink).style.marginRight = 6; Text(row, $"+%{c.Bonus * 100:0} {(c.Kind == StructureKind.WeaponBench ? "hasar" : "toplama")}", 19); }
        }
        /// <summary>Kurulu yapının penceresinin üstü: ne işe yaradığı ve deposunun doluluğu.</summary>
        private void Effect(VisualElement p, BuildingConfig c) { Text(p, c.Info, 19); var row = Row(p); row.style.marginTop = 6; Bonus(row, c); if (c.Capacity > 0) Soft(row, $"şu an {_w.Storage[c.Resource]}/{_w.Storage.Limit(c.Resource)}", 18).style.marginLeft = 14; }

        // ---- Tutup sürükleme ----

        private bool _dragged;
        private void Draggable(Button b, BuildItem item)
        {
            int id = -1; bool drag = false; Vector2 from = default;
            void end(bool over) { drag = _carrying = false; id = -1; _panel.style.opacity = 1; _buildHash = 0; _do.DropBuild(item, over); }
            // Düğme parmağı yakalar; parmak panelden çıksa da olaylar buraya gelir.
            b.RegisterCallback<PointerDownEvent>(e => { id = e.pointerId; from = e.position; drag = _dragged = false; }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != id) return; Vector2 at = e.position; if (!drag) { if (Vector2.Distance(at, from) < 16) return; drag = _dragged = _carrying = true; _panel.style.opacity = 0.35f; }
                // Dokunmada yapı parmağın biraz üstünde durur, parmak örtmez.
                _do.CarryBuild(item, ToScreen(e.pointerType == UnityEngine.UIElements.PointerType.touch ? at + Vector2.down * 54 : at), OverPanel(at));
            }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(e => { if (drag && e.pointerId == id) end(OverPanel(e.position)); }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCancelEvent>(_ => { if (drag) end(true); }); b.RegisterCallback<PointerCaptureOutEvent>(_ => { if (drag) end(true); });
        }
        private bool OverPanel(Vector2 p) => _panel.worldBound.Contains(p);
        private Vector2 ToScreen(Vector2 p) { var all = _root.worldBound; return new Vector2(p.x / all.width * Screen.width, (1 - p.y / all.height) * Screen.height); }
    }
}

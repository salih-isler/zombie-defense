using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using ZombieDefense.Sim;

namespace ZombieDefense.UI
{
    /// <summary>Hud'un istekleri; hepsini GameRunner karşılar. Arayüz kuralları doğrudan değiştirmez.</summary>
    public interface IGameActions
    {
        void SkipDay(); void SkipNight(); void NextDay(); void SelectHero(int id); void ToggleBuild(); void NextSpeed();
        void UpgradeHero(int hero, HeroUpgrade u); void BuyItem(ItemKind k); void GiveItem(int hero, ItemKind k); void UpgradeCamp(); void RepairCamp(); void Craft(ToolKind kind, int tier, Tool upgrade);
        void PickBuild(BuildItem? item); void CarryBuild(BuildItem item, Vector2 screen, bool over); void DropBuild(BuildItem item, bool over); void UndoBuild(); void RepairAll(); void UpgradeAll();
        void StructureAction(int id, StructureCommand c); void ToggleStress(); void NewGame(Difficulty d); void OpenMenu(); void Resume(); void Quit(); bool IsOn(Setting s); void Toggle(Setting s);
    }
    public enum Setting { Sound, Shake, Flash, Vibrate }
    public enum StructureCommand { Upgrade, Repair, Gate, Move, Demolish }

    /// <summary>Ekran arayüzü, çentik boşluğuna uyar. Ekran 640 birim yüksektir; telefon yatayda en az 360 dp olduğundan 86 birim 48 dp eder.</summary>
    [DefaultExecutionOrder(100)] // barlar kameranın son yerine göre dizilir
    public sealed partial class Hud : MonoBehaviour
    {
        private World _w; private IGameActions _do; private VisualElement _root, _safe, _heroes, _campFill, _xpFill, _side, _res, _window, _toasts, _foes, _center, _left; private Label _gold, _wood, _stone, _iron, _food, _phase, _level, _campText, _fps, _foeText, _speedText; private Button _speed, _skip, _build, _toDawn, _shop;
        private readonly Dictionary<Direction, Label> _arrows = new Dictionary<Direction, Label>(); private readonly List<(Button card, int look)> _cards = new List<(Button, int)>();
        private Rect _lastSafe; private float _goldPulse; private Action _refreshWindow;
        public int Selected; public string PerfText = ""; public bool WindowOpen => _window.style.display == DisplayStyle.Flex;

        public void Init(UIDocument doc, World w, IGameActions actions)
        {
            _w = w; _do = actions; _fresh.Clear(); _freshShown = false; _cards.Clear(); _arrows.Clear(); _refreshWindow = null; _root = doc.rootVisualElement; _root.Clear(); if (_pressRoot != _root) { _pressRoot = _root; _root.RegisterCallback<PointerDownEvent>(e => { if (e.target is Button b && b.enabledInHierarchy) Pressed?.Invoke(); }, TrickleDown.TrickleDown); } _root.pickingMode = PickingMode.Ignore; _bars.Clear(); _menu = null; _overhead = Box(_root); _overhead.StretchToParentSize(); _overhead.pickingMode = PickingMode.Ignore; _safe = Box(_root); _safe.StretchToParentSize(); _safe.pickingMode = PickingMode.Ignore; _lastSafe = default; Build();
        }

        private VisualElement _pressRoot;
        /// <summary>Herhangi bir düğmeye basıldı; sesi GameRunner çalar.</summary>
        public event Action Pressed;

        /// <summary>Dokunuş bir arayüz öğesinin üstünde mi?</summary>
        public bool IsOver(Vector2 screen)
        {
            if (_root?.panel == null) return false; var p = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y)); var hit = _root.panel.Pick(p); return hit != null && hit != _root && hit != _safe;
        }

        /// <summary>Düğmenin ekrandaki ortası; deneme oyunu dokunur.</summary>
        public Vector2 ButtonAt(string text) { var q = _root.Query<Button>().Where(b => b.name == text).First().worldBound.center; var all = _root.worldBound; return new Vector2(q.x / all.width * Screen.width, (1 - q.y / all.height) * Screen.height); }
        /// <summary>Görünen düğmelerin en küçük kenarı ve ekran dışına taşanların adı; deneme oyunu denetler. Kaydırılan pencere içi taşma sayılmaz.</summary>
        public (float size, string outside) ButtonCheck()
        {
            float min = float.MaxValue; string bad = ""; var all = _root.worldBound;
            _root.Query<Button>().ForEach(b =>
            {
                for (VisualElement e = b; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None) return;
                var q = b.worldBound; min = Mathf.Min(min, q.width, q.height); if (b.GetFirstAncestorOfType<ScrollView>() == null && (q.xMin < all.xMin || q.yMin < all.yMin || q.xMax > all.xMax + 0.5f || q.yMax > all.yMax + 0.5f)) bad += b.name + " ";
            }); return (min, bad);
        }

        private void Build()
        {
            var top = Row(_safe); top.style.justifyContent = Justify.SpaceBetween; top.style.alignItems = Align.FlexStart;
            var left = _left = Column(top); left.style.width = 190; _level = Text(left, "", 24, true); _xpFill = Bar(left, 120, 7, new Color(0.55f, 0.78f, 0.95f)); _fps = Text(left, "", 14); _fps.style.marginTop = 6;
            var center = _center = Row(top); center.style.alignItems = Align.FlexStart; var mid = Column(center); mid.style.alignItems = Align.Center; _phase = Text(mid, "", 32, true); _phase.style.marginRight = 0; var camp = Row(mid); Art(camp, "h_kamp", 30, Color.white); _campFill = Bar(camp, 170, 9, Good); _campText = Text(camp, "", 16, true); _campText.style.marginLeft = 8;
            _foes = Row(mid); Art(_foes, "h_kafatasi", 34, Color.white); _foeText = Text(_foes, "", 22, true); Show(_foes, false);
            _speed = Btn(center, "Hız", Plain, () => _do.NextSpeed()); _speed.style.alignItems = Align.FlexStart; _speed.style.justifyContent = Justify.FlexStart; _speed.style.marginTop = 0; Pad(_speed, 16, 5); _speedText = _speed.Q<Label>(); SetSpeed(1);
            var res = _res = Column(top); res.style.width = 190; _gold = Resource(res, "altin"); _wood = Resource(res, "odun"); _stone = Resource(res, "tas"); _iron = Resource(res, "demir"); _food = Resource(res, "yiyecek");
            _toasts = Column(_safe); _toasts.style.position = Position.Absolute; _toasts.style.top = 118; _toasts.style.left = 0; _toasts.style.right = 0; _toasts.style.alignItems = Align.Center;
            _heroes = Row(_safe); _heroes.style.position = Position.Absolute; _heroes.style.left = 0; _heroes.style.bottom = 0;
            _side = Row(_safe); _side.style.position = Position.Absolute; _side.style.right = 0; _side.style.bottom = 0;
            _toDawn = Btn(_side, "Sabaha geç", Good, () => _do.SkipNight(), "s_sabah"); Btn(_side, "Karakterler", Plain, () => OpenHeroes(), "h_karakterler", true); _shop = Btn(_side, "Mağaza", Plain, OpenShop, "h_magaza", true); _build = Btn(_side, "İnşa", Plain, () => _do.ToggleBuild(), "h_insa", true); _skip = Btn(_side, "Günü bitir", Plain, () => _do.SkipDay(), "h_aksam", true);
            MakeBuild();
            foreach (Direction d in Enum.GetValues(typeof(Direction)))
            {
                var l = Text(_safe, "", 28, true); l.style.position = Position.Absolute; l.style.color = new Color(1f, 0.5f, 0.38f); _arrows[d] = l;
                if (d == Direction.East) { l.style.right = 6; l.style.top = Length.Percent(46); } else if (d == Direction.West) { l.style.left = 6; l.style.top = Length.Percent(46); } else if (d == Direction.North) { l.style.top = 122; l.style.left = Length.Percent(47); } else { l.style.bottom = 100; l.style.left = Length.Percent(47); }
            }
            _window = Paper(Box(_safe), "kagit", 40, 26); _window.style.position = Position.Absolute; Show(_window, false); _toasts.BringToFront();
        }
        /// <summary>Kaynak satırı: sağda simge, solunda miktar. Depo sınırı küçük yazılır.</summary>
        private static Label Resource(VisualElement p, string file)
        {
            var r = Row(p); r.style.justifyContent = Justify.FlexEnd; r.style.height = 40; var l = Text(r, "", 23, true); l.style.marginRight = 8; Icon(r, file, 38); return l;
        }

        // ---- Pencereler ----

        private ScrollView _scroll; private bool _wide;
        private void Open(string title, Action<VisualElement> fill, bool closable = true, bool wide = false)
        {
            void draw()
            {
                _window.Clear(); var head = Row(_window); head.style.justifyContent = Justify.SpaceBetween; head.style.minHeight = Touch - 16; head.style.flexShrink = 0; var name = Column(head); Text(name, title, 34, true); var line = Box(name); line.pickingMode = PickingMode.Ignore; line.style.height = 10; line.style.marginTop = -4; line.style.marginRight = -20; Fill(line, "cizgi", Red);
                if (closable) { var x = Btn(head, "", Plain, CloseWindow, "s_kapat"); x.name = "Kapat"; x.style.marginRight = -20; x.style.marginTop = x.style.marginBottom = -8; } _scroll = Scroll(_window); fill(_scroll);
            }
            _live = false; _wide = wide; _window.style.left = Length.Percent(wide ? 2 : 21); if (wide) _window.style.right = 160; else _window.style.right = Length.Percent(21); // geniş pencere kaynakları örtmez
             _window.style.top = Length.Percent(wide ? 1 : 3); _window.style.maxHeight = Length.Percent(wide ? 98 : 95);
            _refreshWindow = draw; draw(); Show(_window, true); Clear();
        }
        public void CloseWindow() { _refreshWindow = null; _live = false; Show(_window, false); Clear(); }
        /// <summary>Pencere ya da inşa çubuğu açıkken altında kalacak öğeler gizlenir.</summary>
        private void Clear() { bool open = WindowOpen, free = !open && !_w.Builder.IsOpen; Show(_side, free); Show(_heroes, free); ShowBuild(!open && _w.Builder.IsOpen); _center.style.visibility = open ? Visibility.Hidden : Visibility.Visible; _left.style.visibility = open && _wide ? Visibility.Hidden : Visibility.Visible; _toasts.style.top = open ? StyleKeyword.Auto : _w.Builder.IsOpen ? 176 : 118; _toasts.style.bottom = open ? 6 : StyleKeyword.Auto; } // yerleri korunur, kaynak listesi kaymaz
        public void RefreshWindow() { if (_refreshWindow == null) return; var at = _scroll.scrollOffset; _refreshWindow(); var body = _scroll; body.schedule.Execute(() => body.scrollOffset = at); }

        // ---- Açılış menüsü ----

        private VisualElement _menu; private Difficulty _pick;
        public bool MenuOpen => _menu != null;
        /// <summary>resume null ise devam edilecek oyun yoktur; değilse "Devam et" altında yazar.</summary>
        public void OpenMenu(string resume)
        {
            var p = MenuPage("Zombi Kamp Savunması", "Gündüz topla, gece kampını koru.");
            if (resume != null) { Wide(Btn(p, "Devam et", Good, () => { CloseMenu(); _do.Resume(); }, "s_defter", false, 27)); var at = Soft(p, resume, 18); at.style.marginTop = -10; at.style.marginLeft = 66; }
            Wide(Btn(p, "Yeni oyun", resume == null ? Good : Plain, () => OpenNewGame(resume), "s_ates", false, 27));
            Divider(p); var end = Row(p); Btn(end, "Ayarlar", Plain, () => OpenSettings(resume), "s_ayar"); if (!Application.isMobilePlatform) Btn(end, "Çıkış", Plain, () => _do.Quit(), "s_cikis");
            if (MenuNotice != "") { var n = Text(p, MenuNotice, 18); n.style.color = Red; n.style.maxWidth = 400; }
        }
        /// <summary>Ana menünün altında görünen uyarı.</summary>
        public string MenuNotice = "";
        public void OpenSettings(string resume)
        {
            var p = MenuPage("Ayarlar", "Dokununca açılır ya da kapanır."); var grid = Row(p, true); grid.style.width = 690; // ikişer ikişer: telefonda dört ayar da sığar
            void line(string name, string icon, Setting s) { bool on = _do.IsOn(s); Wide(Btn(grid, name + (on ? ": açık" : ": kapalı"), on ? Good : Plain, () => { _do.Toggle(s); OpenSettings(resume); }, icon)); }
            line("Ses", _do.IsOn(Setting.Sound) ? "s_ses" : "s_sessiz", Setting.Sound); line("Ekran sarsıntısı", "s_sarsinti", Setting.Shake); line("Vuruş parlaması", "s_parlama", Setting.Flash); if (Application.isMobilePlatform || Application.isEditor) line("Titreşim", "s_titresim", Setting.Vibrate);
            Btn(p, "Geri", Plain, () => OpenMenu(resume), "s_geri");
            Divider(p); Soft(p, "Simgeler: Lorc, Delapouite, sbed, John Colburn, Carl Olsen ve skoll, game-icons.net, CC BY 3.0 (creativecommons.org/licenses/by/3.0). Yazı tipleri: Patrick Hand ve Caveat Brush, SIL OFL.", 13).style.maxWidth = 680;
        }
        public void OpenNewGame(string resume)
        {
            var p = MenuPage("Yeni oyun", "Zorluğu seç. Oyun başlayınca değiştirilemez."); var row = Row(p); row.style.alignItems = Align.Stretch; int skulls = 0;
            foreach (var d in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
            {
                var c = _w.Config.DifficultyOf(d); var card = Btn(row, "", Plain, () => { _pick = d; OpenNewGame(resume); }); card.name = c.Name; card.Clear(); card.style.width = 236; card.style.flexDirection = FlexDirection.Column; card.style.alignItems = Align.FlexStart; card.style.justifyContent = Justify.FlexStart; Pad(card, 24, 24);
                var marks = Row(card); marks.name = "renkli"; skulls++; for (int i = 0; i < skulls; i++) Art(marks, "s_kafatasi", 28, Ink); Text(card, c.Name, 27, true); Text(card, c.Info, 17).style.unityTextAlign = TextAnchor.UpperLeft; if (d == _pick) Look(card, Accent);
            }
            Divider(p); if (resume != null) { var warn = Text(p, "Şu anki oyunun kaydı silinir ve geri alınamaz.", 18); warn.style.color = Red; warn.style.marginTop = 4; }
            var end = Row(p); Btn(end, "Geri", Plain, () => OpenMenu(resume), "s_geri"); Wide(Btn(end, "Başla", Good, () => { CloseMenu(); _do.NewGame(_pick); }, "s_ates", false, 27)); end[1].style.width = 230;
        }
        private static void Wide(Button b) { b.style.width = 330; b.style.justifyContent = Justify.FlexStart; b.style.paddingLeft = 26; }
        /// <summary>Haritanın soluna iliştirilmiş, hafif eğri bir sayfa.</summary>
        private VisualElement MenuPage(string title, string line)
        {
            _menu?.RemoveFromHierarchy(); _menu = Box(_root); _menu.StretchToParentSize(); _menu.style.backgroundColor = new Color(0.03f, 0.05f, 0.05f, 0.35f); _menu.style.justifyContent = Justify.Center; _menu.style.alignItems = Align.FlexStart; _menu.style.paddingLeft = Length.Percent(6); Show(_safe, false); Show(_overhead, false);
            var p = Paper(Box(_menu), "kagit", 48, 34); p.style.alignItems = Align.FlexStart; p.style.rotate = new Rotate(Angle.Degrees(-1.2f)); Text(p, title, 44, true); var l = Soft(p, line, 19); l.style.marginBottom = 8; return p;
        }
        public void CloseMenu() { _menu?.RemoveFromHierarchy(); _menu = null; Show(_safe, true); Show(_overhead, true); }

        // ---- Karakter paneli ----

        private bool _live; private int _panelHero, _panelHash;
        /// <summary>Solda sahip olunan karakterler, sağda seçilenin geliştirmeleri ve silahı.</summary>
        public void OpenHeroes(int id = 0)
        {
            if (id == 0) id = Selected; if (_w.FindHero(id) != null) _panelHero = id; if (_w.FindHero(_panelHero) == null) _panelHero = _w.Heroes[0].Id;
            Open("Karakterler", b =>
            {
                _panelHash = PanelHash(); var h = _w.FindHero(_panelHero); var row = Row(b); row.style.alignItems = Align.FlexStart;
                var list = Column(row); list.style.width = 216; list.style.flexShrink = 0; list.style.marginRight = 8; list.style.marginLeft = -14;
                foreach (var x in _w.Heroes)
                {
                    int hero = x.Id; var card = Btn(list, "", Plain, () => { _panelHero = hero; RefreshWindow(); }); card.name = _w.Config.Hero(x.Kind).Name; card.Clear(); card.style.minHeight = 104; card.style.flexDirection = FlexDirection.Column; card.style.alignItems = Align.FlexStart; Pad(card, 24, 6);
                    Text(card, card.name, 25, true); Text(card, _w.Config.Hero(x.Kind).Role + ", " + (x.Injured ? "yaralı" : StateText(x).ToLower(Turkish)), 17).style.unityTextAlign = TextAnchor.UpperLeft; if (x == h) Look(card, Accent);
                }
                DividerUp(row).style.marginRight = 16; var main = Column(row); main.style.flexGrow = 1; main.style.flexShrink = 1; HeroDetails(main, h);
            }, true, true);
            _live = true;
        }
        /// <summary>Parmak ekrandayken pencere yenilenmez, basılan düğme elden kaçmaz. GameRunner verir.</summary>
        public Func<bool> Held = () => false;
        private int PanelHash() { int x = _w.Heroes.Count * 31 + (int)_w.Cycle.Phase; foreach (var h in _w.Heroes) x = HashCode.Combine(x, h.State, h.Injured, (int)h.Hp); return HashCode.Combine(x, _w.Wallet.Gold, _w.Storage[ResourceKind.Wood], _w.Storage[ResourceKind.Stone], _w.Storage[ResourceKind.Iron], HashCode.Combine(_w.Level.Level, _w.TotalKills, _w.TotalWood, _w.Storage[ResourceKind.Food], (int)_w.CampHp, (int)_w.Tools.Crafting, Mathf.CeilToInt(_w.Tools.CraftLeft), _w.Grid.Version)); }
        private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR");
        private string WeaponName(Hero h) => h.Item == ItemKind.None ? _w.Config.Hero(h.Kind).WeaponName : _w.Config.Item(h.Item).Name;

        private void HeroDetails(VisualElement p, Hero h)
        {
            var c = _w.Config; var g = _w.Weapon(h); var top = Row(p); Text(top, c.Hero(h.Kind).Name, 28, true).style.marginRight = 22; void fact(string icon, string t) { Art(top, icon, 24, Ink).style.marginRight = 6; Text(top, t, 19).style.marginRight = 20; }
            fact("s_can", $"{h.Hp:0}/{h.MaxHp:0}"); fact("s_canta", _w.BagSize(h).ToString()); fact(WeaponArt(h), $"{WeaponName(h)}, {g.Range:0} m"); Section(p, "Geliştirmeler");
            float ds = c.WeaponUpgrades.DamageStep, rs = c.WeaponUpgrades.RateStep, hs = c.HeroUpgrades.HpStep, dmg = g.Damage * g.Pellets * _w.DamageFactor, hp = c.Hero(h.Kind).Hp;
            var grid = Row(p, true); VisualElement cell() { var q = Column(grid); q.style.width = Length.Percent(50); q.style.paddingRight = 16; q.style.justifyContent = Justify.Center; return q; }
            Upgrade(cell(), h, HeroUpgrade.Damage, "s_hasar", "Hasar", l => $"{dmg * (1 + ds * l):0.#}"); Upgrade(cell(), h, HeroUpgrade.Rate, "s_hiz", "Atış hızı", l => $"{g.Rate * (1 + rs * l):0.00}/sn"); Upgrade(cell(), h, HeroUpgrade.Hp, "s_can", "Can", l => $"{hp * (1 + hs * l):0}"); Upgrade(cell(), h, HeroUpgrade.Bag, "s_canta", "Çanta", l => $"{c.Hero(h.Kind).Bag + c.HeroUpgrades.BagStep * l}");
            bool dark = _w.Cycle.Phase == Phase.Night || _w.Cycle.Phase == Phase.Dusk, canGive = !dark && h.State == HeroState.Home; Section(p, "Eşya", dark ? "gece değiştirilemez" : canGive ? "" : "vermek için işten dönmeli");
            bool any = false;
            foreach (var item in c.Items)
            {
                var k = item.Kind; int stock = _w.ItemStock[(int)k]; bool held = h.Item == k; if (!held && stock == 0) continue; any = true;
                var row = Entry(p, ItemArt(k), item.Name, Stats(item) + (held ? ", elinde" : $", depoda {stock}")); if (held) Btn(row, "Geri al", Plain, () => { _do.GiveItem(h.Id, ItemKind.None); RefreshWindow(); }, "s_geri").SetEnabled(canGive); else Btn(row, "Ver", Accent, () => { _do.GiveItem(h.Id, k); RefreshWindow(); }).SetEnabled(canGive);
            }
            if (!any) Btn(Entry(p, "s_tufek", "Başka silahın yok", "Yeni silahlar mağazada."), "Mağaza", Accent, OpenShop, "s_magaza");
        }
        private static string Stats(WeaponStats g) => $"{g.Damage * g.Pellets:0} hasar, {g.Rate:0.##}/sn, {g.Range:0} m";
        private static string ItemArt(ItemKind k) { switch (k) { case ItemKind.Revolver: return "s_altipatlar"; case ItemKind.Shotgun: return "s_pompali"; case ItemKind.Crossbow: return "s_arbalet"; case ItemKind.Smg: return "s_makineli"; case ItemKind.Launcher: return "s_bombaatar"; case ItemKind.Sniper: return "s_nisanci"; case ItemKind.MachineGun: return "s_agir"; default: return "s_tufek"; } }
        private string WeaponArt(Hero h) => h.Item != ItemKind.None ? ItemArt(h.Item) : _w.Weapon(h).ProjectileSpeed > 0 ? "s_sapan" : "s_tabanca";

        // ---- Mağaza ----

        private readonly List<ItemKind> _fresh = new List<ItemKind>(); private bool _freshShown;
        /// <summary>Görevi biten silah; mağazaya bakılana kadar düğme sarı durur, şafak özetinde de yazar.</summary>
        public void ItemUnlocked(ItemKind k) { _fresh.Add(k); if (!_live) RefreshWindow(); }
        private static string QuestText(ItemConfig c) { switch (c.Quest) { case QuestKind.Kills: return $"{c.Goal} zombi öldür"; case QuestKind.Nights: return $"{c.Goal} gece hayatta kal"; case QuestKind.BloodMoons: return c.Goal == 1 ? "Kan ayını atlat" : $"{c.Goal} kan ayı atlat"; case QuestKind.Wood: return $"{c.Goal} odun topla"; default: return ""; } }
        public void OpenShop()
        {
            _fresh.Clear(); Open("Mağaza", b =>
            {
                _panelHash = PanelHash(); bool dark = _w.Cycle.Phase == Phase.Night || _w.Cycle.Phase == Phase.Dusk; if (dark) Text(b, "Gece alışveriş yok. Görevlerine buradan bakabilirsin.", 18).style.color = Red;
                var items = new List<ItemConfig>(_w.Config.Items); items.Sort((x, y) => x.Cost.Gold.CompareTo(y.Cost.Gold)); bool any = false;
                foreach (bool open in new[] { true, false }) // önce satıştakiler, çizginin altında görev bekleyenler
                {
                    var part = items.FindAll(x => _w.ItemOpen(x.Kind) == open); if (part.Count == 0) continue; if (any) Divider(b); any = true;
                    var grid = Row(b, true); grid.style.alignItems = Align.Stretch; foreach (var item in part) ShopItem(grid, item, dark);
                }
            }, true, true); _live = true;
        }
        /// <summary>Satıştaki silahta fiyat, kapalı olanda görev ve ilerlemesi yazar.</summary>
        private void ShopItem(VisualElement grid, ItemConfig c, bool dark)
        {
            var k = c.Kind; bool open = _w.ItemOpen(k); int owned = _w.ItemStock[(int)k]; foreach (var h in _w.Heroes) if (h.Item == k) owned++;
            var row = Row(grid); row.style.width = Length.Percent(50); row.style.minHeight = open ? 96 : 86; row.style.paddingRight = 18; var art = Art(row, ItemArt(k), 60, open ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.3f)); art.style.marginRight = 14; if (!open) { var l = Art(art, "s_kilit", 30, Red); l.style.position = Position.Absolute; l.style.right = -6; l.style.bottom = -4; }
            var col = Column(row); col.style.flexGrow = 1; col.style.flexShrink = 1; Text(col, c.Name + (owned > 0 ? $"<size=75%>  {owned} tane var</size>" : ""), 21, true); Soft(col, Stats(c), 16);
            if (open)
            {
                Soft(col, c.Info, 16); bool ok = !dark && _w.CanPay(c.Cost); var b = Btn(row, "", ok ? Good : Plain, () => { _do.BuyItem(k); RefreshWindow(); }); b.name = c.Name; Price(b, c.Cost); Look(b, ok ? Good : Plain); b.SetEnabled(ok); return;
            }
            int at = _w.QuestProgress(k); var q = Row(col); q.style.justifyContent = Justify.SpaceBetween; Text(q, QuestText(c), 17).style.color = Red; Text(q, $"{at}/{c.Goal}", 17, true).style.marginRight = 0;
            var fill = Bar(col, 0, 9, Accent); fill.parent.style.width = Length.Percent(100); fill.parent.style.backgroundColor = new Color(Ink.r, Ink.g, Ink.b, 0.22f); fill.style.width = Length.Percent(100f * at / c.Goal);
        }

        private void Upgrade(VisualElement p, Hero h, HeroUpgrade u, string icon, string name, Func<int, string> value)
        {
            int l = World.UpgradeLevel(h, u), max = _w.MaxUpgradeLevel(u), cost = _w.UpgradeCost(h, u); name += $" {l}/{max}"; if (cost > 0) Buy(p, icon, name, $"{value(l)} > {value(l + 1)}", new Cost(0, 0, 0, cost), () => _do.UpgradeHero(h.Id, u)); else Entry(p, icon, name, value(l) + ", en üst");
        }

        // ---- Baş üstü barlar ----

        private sealed class HeroBars { public VisualElement Root, Hp, Bag; public VisualElement HpFill, BagFill; }
        private readonly Dictionary<int, HeroBars> _bars = new Dictionary<int, HeroBars>(); private VisualElement _overhead; private Camera _cam;
        /// <summary>Kahramanın baş üstü noktası; GameRunner verir.</summary>
        public Func<int, Vector3?> HeadOf = _ => null;
        public (bool bag, bool hp) BarsShown(int hero) => _bars.TryGetValue(hero, out var b) && b.Root.style.display == DisplayStyle.Flex ? (b.Bag.style.display == DisplayStyle.Flex, b.Hp.style.display == DisplayStyle.Flex) : (false, false);

        private HeroBars MakeBars()
        {
            var b = new HeroBars { Root = Box(_overhead) }; b.Root.style.position = Position.Absolute; b.Root.style.left = b.Root.style.top = 0; b.Root.style.width = 92; b.Root.style.height = 32; b.Root.style.justifyContent = Justify.FlexEnd; // alttan dizilir: can üstte, çanta altta
            b.HpFill = Bar(b.Root, 92, 13, Danger); b.Hp = b.HpFill.parent; b.BagFill = Bar(b.Root, 92, 13, new Color(0.35f, 0.85f, 0.35f)); b.Bag = b.BagFill.parent; b.Hp.style.marginBottom = b.Bag.style.marginBottom = 2;
            foreach (var e in new[] { b.Root, b.Hp, b.HpFill, b.Bag, b.BagFill }) e.pickingMode = PickingMode.Ignore; foreach (var e in new[] { b.Hp, b.Bag }) { e.style.paddingLeft = e.style.paddingRight = e.style.paddingTop = e.style.paddingBottom = 2; e.style.backgroundColor = new Color(0, 0, 0, 0.75f); }
            return b;
        }

        /// <summary>Çanta barı yalnız çantada yük varken, can barı yalnız can eksikken görünür.</summary>
        private void LateUpdate()
        {
            if (_cam == null || _root?.panel == null) return;
            foreach (var h in _w.Heroes)
            {
                float bag = _w.BagFill(h), hp = Mathf.Clamp01(h.Hp / h.MaxHp); bool hurt = h.Hp < h.MaxHp - 0.01f; Vector3? at = bag > 0 || hurt ? HeadOf(h.Id) : null;
                if (!_bars.TryGetValue(h.Id, out var b)) { if (at == null) continue; _bars[h.Id] = b = MakeBars(); }
                bool on = at != null && _cam.WorldToViewportPoint(at.Value).z > 0; Show(b.Root, on); if (!on) continue;
                Show(b.Bag, bag > 0); Show(b.Hp, hurt); b.BagFill.style.width = Length.Percent(bag * 100); b.HpFill.style.width = Length.Percent(hp * 100);
                var p = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, at.Value, _cam); b.Root.style.translate = new Translate(p.x - 46, p.y - 32);
            }
        }

        private static readonly string[] Tier = { "Kötü", "Taş", "Demir", "Çelik" };
        private static string ToolName(ToolKind k) => k == ToolKind.Axe ? "balta" : "kazma";
        private static string ToolArt(ToolKind k) => k == ToolKind.Axe ? "s_balta" : "s_kazma";
        public void OpenCamp()
        {
            Open($"Kamp, {_w.CampLevel}. seviye", Camp); _live = true;
        }
        private void Camp(VisualElement b)
        {
            _panelHash = PanelHash();
            if (_w.CampHp < _w.CampMaxHp) Buy(b, "s_onar", "Teli onar", $"{_w.CampHp:0}/{_w.CampMaxHp:0} can, +{_w.Config.Camp.RepairHp:0}", new Cost(_w.Config.Camp.RepairWood, 0, 0, 0), () => _do.RepairCamp()); else Entry(b, "s_tel", $"{_w.CampHp:0}/{_w.CampMaxHp:0} can", "Tel örgü sağlam");
            if (_w.CampLevel < _w.Config.CampLevels.Count) { var n = _w.Config.CampLevels[_w.CampLevel]; string name = $"{_w.CampLevel + 1}. seviye", info = $"{n.Hp:0} can, {n.Storage} depo"; if (_w.Cycle.Night < n.MinNight) Entry(b, "s_yukselt", name, $"{info}, {n.MinNight}. gecede açılır").style.marginTop = 12; else Buy(b, "s_yukselt", name, info, n.Cost, () => _do.UpgradeCamp()); }
            Section(b, "Depo", "İnşa menüsünden depo kurunca yer artar"); var store = Row(b);
            void amount(string file, ResourceKind k) { int n = _w.Storage[k]; var q = Row(store); q.style.width = Length.Percent(25); Icon(q, file, 32).style.marginRight = 8; var l = Text(q, $"{n}<size=70%> /{_w.Storage.Limit(k)}</size>", 21, true); if (_w.Storage.IsFull(k)) l.style.color = Red; }
            amount("odun", ResourceKind.Wood); amount("tas", ResourceKind.Stone); amount("demir", ResourceKind.Iron); amount("yiyecek", ResourceKind.Food);
            Divider(b); var end = Row(b); end.style.marginLeft = -14; Btn(end, "Ana menü", Plain, () => { CloseWindow(); _do.OpenMenu(); }, "s_defter"); Btn(end, "15 dk ölçüm", Plain, () => { CloseWindow(); _do.ToggleStress(); }, "s_hiz");
        }

        private string StructureName(Structure s) => GameConfig.IsBuilding(s.Kind) ? _w.Config.Building(s.Kind).Name : s.Kind == StructureKind.Tower ? "Kule" : s.Gate ? "Kapı" : _w.Config.Walls[(int)s.Tier].Name;
        public void OpenStructure(Structure s)
        {
            Open(StructureName(s), b =>
            {
                _panelHash = PanelHash(); bool bench = s.Kind == StructureKind.ToolBench, building = GameConfig.IsBuilding(s.Kind); if (building && !bench) { var c = _w.Config.Building(s.Kind); Effect(b, c); }
                Entry(b, "s_can", $"{s.Hp:0}/{s.MaxHp:0} can", s.Hp < s.MaxHp ? "hasarlı" : "sağlam"); if (s.Kind == StructureKind.Wall && s.Tier != WallTier.Iron) Buy(b, "s_yukselt", "Yükselt", "", _w.Builder.UpgradeCost(s), () => _do.StructureAction(s.Id, StructureCommand.Upgrade)); if (s.Hp < s.MaxHp) Buy(b, "s_onar", "Onar", "", _w.Builder.RepairCost(s), () => _do.StructureAction(s.Id, StructureCommand.Repair));
                if (bench) ToolList(b);
                Divider(b); var row = Row(b); row.style.marginLeft = -14; if (s.Kind == StructureKind.Wall) Btn(row, s.Gate ? "Sura çevir" : "Kapıya çevir", Plain, () => { _do.StructureAction(s.Id, StructureCommand.Gate); CloseWindow(); }, s.Gate ? "s_sur" : "s_kapi"); if (_w.Builder.IsOpen) Btn(row, "Taşı", Plain, () => { CloseWindow(); _do.StructureAction(s.Id, StructureCommand.Move); }, "s_tasi"); Btn(row, "Yık", Danger, () => { CloseWindow(); _do.StructureAction(s.Id, StructureCommand.Demolish); }, "s_yik").SetEnabled(_w.Builder.CanBuildNow); Soft(b, "Yıkınca malzemenin yarısı geri gelir.", 16);
            });
            _live = true;
        }
        /// <summary>Alet tezgâhının içi: eldeki aletler ve üretim.</summary>
        private void ToolList(VisualElement b)
        {
            Section(b, "Aletler"); var grid = Row(b, true);
            foreach (var t in _w.Tools.Tools) { var holder = _w.FindHero(t.Holder); var q = Row(grid); q.style.width = Length.Percent(50); q.style.marginBottom = 4; Art(q, ToolArt(t.Kind), 24, Ink).style.marginRight = 8; Text(q, $"{Tier[t.Tier]} {ToolName(t.Kind)}", 19); Soft(q, holder == null ? "depoda" : _w.Config.Hero(holder.Kind).Name + " kullanıyor", 16); }
            if (_w.Tools.Crafting != ToolKind.None) Entry(b, ToolArt(_w.Tools.Crafting), $"{Tier[_w.Tools.CraftTier]} {ToolName(_w.Tools.Crafting)} üretiliyor", $"{Mathf.CeilToInt(_w.Tools.CraftLeft)} sn kaldı").style.marginTop = 10;
            else foreach (var kind in new[] { ToolKind.Axe, ToolKind.Pickaxe })
            {
                string name = ToolName(kind); int best = _w.Level.Level >= _w.Config.Tools[1].PlayerLevel ? 1 : 0; Buy(b, ToolArt(kind), $"Yeni {Tier[best].ToLower(Turkish)} {name}", "", _w.Tools.CostOf(best, null), () => _do.Craft(kind, best, null));
                var old = _w.Tools.Tools.Find(t => t.Kind == kind && t.Tier < best && t.Holder == 0); if (old != null) Buy(b, "s_yukselt", $"{Tier[old.Tier]} {name}", $"{Tier[best].ToLower(Turkish)} yap", _w.Tools.CostOf(best, old), () => _do.Craft(kind, best, old));
            }
        }

        public void OpenDawn() => Open(_w.Cycle.LostLastNight ? $"{_w.Cycle.Night}. gece kaybedildi" : $"{_w.Cycle.Night}. gece atlatıldı", b =>
        {
            var sum = Row(b); sum.style.marginTop = 6; Art(sum, "s_kafatasi", 34, Ink).style.marginRight = 10; Text(sum, $"{_w.NightKills} zombi", 24, true).style.marginRight = 30; Icon(sum, "altin", 34).style.marginRight = 8; Text(sum, $"{_w.Wallet.NightGold} altın", 24, true);
            if (_w.Cycle.LostLastNight) Text(b, "Altının yarısı ve bütün XP sende kaldı. Bugün hazırlan, aynı gece yeniden gelecek.", 19).style.marginTop = 8;
            foreach (var h in _w.Heroes) if (h.Injured) { var l = Text(b, $"{_w.Config.Hero(h.Kind).Name} yaralı{(_w.Heroes.Count == 1 ? ", bugün yarı hızda çalışır." : ", bugün dinlenecek.")}", 19); l.style.color = Red; l.style.marginTop = 8; }
            Divider(b); if (_fresh.Count > 0) { var r = Row(b); Art(r, "s_magaza", 26, Ink).style.marginRight = 8; Text(r, "Mağazada yeni: " + string.Join(", ", _fresh.ConvertAll(k => _w.Config.Item(k).Name)), 19); }
            int next = _w.Cycle.LostLastNight ? _w.Cycle.Night : _w.Cycle.Night + 1; bool blood = _w.Waves.IsBloodMoon(next); var n = Text(b, $"Sıradaki gece yaklaşık {_w.Waves.CountFor(next)} zombi{(blood ? ". Kan ayı doğuyor!" : ".")}", 19); n.style.marginTop = 4; if (blood) n.style.color = Red;
            Btn(b, "Yeni gün", Accent, () => { CloseWindow(); _do.NextDay(); }, "s_sabah", false, 26).style.alignSelf = Align.FlexEnd;
        }, false);

        /// <summary>topic verilirse aynı konudaki eski bildirimin yerini alır.</summary>
        public void Toast(string text, bool warn = false, string topic = null)
        {
            if (topic != null) _toasts.Q(topic)?.RemoveFromHierarchy(); if (_toasts.childCount >= 3) _toasts.RemoveAt(0); var t = Paper(Box(_toasts), "serit", 34, 13); t.name = topic; t.pickingMode = PickingMode.Ignore; t.style.marginBottom = -4; var l = Text(t, text, 21, true); l.style.marginRight = 0; if (warn) l.style.color = Red; t.schedule.Execute(() => t.RemoveFromHierarchy()).StartingIn(2800);
        }

        // ---- Her kare ----

        public void SetSpeed(int speed) { _speedText.text = speed + "x"; _speedText.style.color = speed > 1 ? Accent : Cream; }
        public void PulseGold() => _goldPulse = 1f;
        public Vector2 GoldScreen() { var r = _gold.worldBound; var root = _root.worldBound; return root.width <= 0 || float.IsNaN(r.center.x) ? new Vector2(Screen.width * 0.8f, Screen.height * 0.95f) : new Vector2(r.center.x / root.width * Screen.width, (1f - r.center.y / root.height) * Screen.height); }

        public void Tick(Camera cam)
        {
            if (Screen.safeArea != _lastSafe) { _lastSafe = Screen.safeArea; float s = _root.worldBound.height / Mathf.Max(1, Screen.height); if (float.IsNaN(s) || s <= 0) { s = 0; _lastSafe = default; } _safe.style.paddingLeft = 0; _safe.style.left = _lastSafe.xMin * s + 12; _safe.style.right = (Screen.width - _lastSafe.xMax) * s + 12; _safe.style.top = (Screen.height - _lastSafe.yMax) * s + 8; _safe.style.bottom = _lastSafe.yMin * s + 10; }
            var c = _w.Cycle;
            // Metinler yalnız değişince yazılır; her karede çöp üretilmez.
            int clock = _w.ClockMinutes / 10 * 10; /* onar dakika ilerler */ int enemies = c.Phase == Phase.Night ? _w.Waves.Remaining + _w.Zombies.Count : 0;
            int hash = HashCode.Combine(HashCode.Combine(c.Phase, clock, enemies, c.Night), HashCode.Combine(_w.Wallet.Gold, _w.Storage[ResourceKind.Wood], _w.Storage[ResourceKind.Stone], _w.Storage[ResourceKind.Iron], _w.Storage[ResourceKind.Food]), _w.Level.Xp, (int)_w.CampHp, HashCode.Combine(_w.CampLevel, _w.Grid.Version), PerfText); if (hash != _hash) { _hash = hash; Texts(c, clock, enemies); }
            _goldPulse = Mathf.MoveTowards(_goldPulse, 0, Time.unscaledDeltaTime * 5f); float g = 1f + _goldPulse * 0.18f; _gold.style.scale = new Scale(new Vector3(g, g, 1));
            Clear(); Show(_skip, c.Phase == Phase.Day); Show(_toDawn, _w.NightClear); Show(_build, c.Phase == Phase.Day);
            if (_freshShown != _fresh.Count > 0) { _freshShown = !_freshShown; Look(_shop, Plain, _freshShown ? Accent : Cream); _shop[0].style.unityBackgroundImageTintColor = _freshShown ? Accent : Color.white; }
            _cam = cam; Cards(); Arrows(cam); if (_live && _panelHash != PanelHash() && !Held()) RefreshWindow();
        }
        private int _hash;

        private void Texts(DayCycle c, int clock, int enemies)
        {
            string time = $"{clock / 60:00}:{clock % 60:00}"; _phase.text = c.Phase == Phase.Day ? $"{c.Night}. gün  {time}" : c.Phase == Phase.Dusk ? $"{time}  hava kararıyor" : c.Phase == Phase.Night ? $"{(_w.Waves.IsBloodMoon(c.Night) ? "Kan ayı" : c.Night + ". gece")}  {time}{(enemies > 0 ? "" : "  sakin")}" : $"{time}  şafak";
            Show(_foes, enemies > 0); _foeText.text = enemies.ToString(); string of(ResourceKind k) => $"{_w.Storage[k]}<size=70%> /{_w.Storage.Limit(k)}</size>"; _gold.text = _w.Wallet.Gold.ToString(); _wood.text = of(ResourceKind.Wood); _stone.text = of(ResourceKind.Stone); _iron.text = of(ResourceKind.Iron); _food.text = of(ResourceKind.Food);
            int next = _w.Level.NextXp, prev = _w.Level.Limits.Xp; _level.text = "Seviye " + _w.Level.Level; _xpFill.style.width = Length.Percent(next == 0 ? 100 : 100f * (_w.Level.Xp - prev) / (next - prev));
            float hp = Mathf.Clamp01(_w.CampHp / _w.CampMaxHp); _campFill.style.width = Length.Percent(hp * 100); _campFill.style.backgroundColor = hp > 0.5f ? new Color(0.62f, 0.78f, 0.35f) : hp > 0.25f ? Accent : Danger; _campText.text = $"{Mathf.Max(0, _w.CampHp):0}"; _fps.text = PerfText;
        }

        private string StateText(Hero h)
        {
            if (h.State == HeroState.Down) return "Yerde"; if (h.Injured && h.State == HeroState.Home) return "Yaralı";
            switch (h.State) { case HeroState.Home: return _w.InCamp(h.Post) ? "Kampta" : "Dışarıda bekliyor"; case HeroState.OnGuard: return _w.InCamp(h.Post) ? "Nöbette" : "Dışarıda nöbette"; case HeroState.ByFire: return "Ateş başında"; case HeroState.Exploring: return "Keşifte"; case HeroState.Returning: case HeroState.Unloading: return "Dönüyor"; case HeroState.Gathering: return h.Cargo > 0 ? $"Topluyor {h.Cargo}/{_w.BagCapacity(h, h.CargoKind)}" : "Topluyor"; default: return "Yolda"; }
        }
        private void Cards()
        {
            if (_cards.Count != _w.Heroes.Count)
            {
                _heroes.Clear(); _cards.Clear();
                foreach (var h in _w.Heroes) { int id = h.Id; _cards.Add((Btn(_heroes, _w.Config.Hero(h.Kind).Name, Plain, () => _do.SelectHero(id), null, false, 25), -1)); }
            }
            // Yalnız ad: seçilenin arkasında boya izi; yaralının adı sarı, yere düşenin kırmızı.
            for (int i = 0; i < _cards.Count; i++)
            {
                var h = _w.Heroes[i]; bool on = h.Id == Selected; int look = (on ? 1 : 0) + (h.State == HeroState.Down ? 2 : h.Injured ? 4 : 0); if (_cards[i].look == look) continue; var card = _cards[i].card; _cards[i] = (card, look);
                Look(card, on ? Accent : Plain, h.State == HeroState.Down ? (on ? Red : new Color(1f, 0.5f, 0.38f)) : on ? Ink : h.Injured ? Accent : Cream);
            }
        }

        private readonly int[] _count = new int[4], _shown = { -1, -1, -1, -1 };
        private void Arrows(Camera cam)
        {
            Array.Clear(_count, 0, 4); var z = _w.Zombies;
            for (int i = 0; i < z.Count; i++) { var v = cam.WorldToViewportPoint(new Vector3(z.X[i], 0.8f, z.Y[i])); if (v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1) continue; float dx = v.x - 0.5f, dy = v.y - 0.5f; _count[(int)(Mathf.Abs(dx) > Mathf.Abs(dy) ? (dx > 0 ? Direction.East : Direction.West) : dy > 0 ? Direction.North : Direction.South)] += z.Mult[i]; }
            foreach (var a in _arrows) { int n = _count[(int)a.Key]; if (_shown[(int)a.Key] == n) continue; _shown[(int)a.Key] = n; a.Value.text = n == 0 ? "" : a.Key == Direction.East ? n + " >" : a.Key == Direction.West ? "< " + n : a.Key == Direction.North ? "^ " + n : "v " + n; }
        }
    }
}

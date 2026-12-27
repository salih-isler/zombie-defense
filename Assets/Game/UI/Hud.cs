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
        void UpgradeHero(int hero, HeroUpgrade u); void CraftItem(ItemKind k); void GiveItem(int hero, ItemKind k); void UpgradeHouse(); void RepairHouse(); void Craft(ToolKind kind, int tier, Tool upgrade);
        void PickBuild(WallTier tier); void ConfirmBuild(); void CancelBuild(); void UndoBuild(); void RepairAll(); void UpgradeAll();
        void StructureAction(int id, StructureCommand c); void ToggleStress(); void NewGame(Difficulty d); void OpenMenu(); void Resume(); void Quit(); bool IsOn(Setting s); void Toggle(Setting s);
    }
    public enum Setting { Shake, Flash, Vibrate }
    public enum StructureCommand { Upgrade, Repair, Gate, Move, Demolish }

    /// <summary>Ekran arayüzü, çentik boşluğuna uyar. Ekran 640 birim yüksektir; telefon yatayda en az 360 dp olduğundan 86 birim 48 dp eder.</summary>
    [DefaultExecutionOrder(100)] // barlar kameranın son yerine göre dizilir
    public sealed class Hud : MonoBehaviour
    {
        private static readonly Color Panel = new Color(0.09f, 0.11f, 0.13f, 0.88f), Accent = new Color(0.95f, 0.72f, 0.2f), Danger = new Color(0.85f, 0.28f, 0.2f), Quiet = new Color(0.24f, 0.28f, 0.32f, 0.95f), Good = new Color(0.3f, 0.62f, 0.34f);
        private World _w; private IGameActions _do; private VisualElement _root, _safe, _heroes, _houseFill, _xpFill, _side, _buildBar, _window, _toasts; private Label _gold, _wood, _stone, _iron, _food, _phase, _level, _houseText, _fps, _buildText; private Button _speed, _skip, _build, _confirm, _toDawn;
        private readonly Dictionary<Direction, Label> _arrows = new Dictionary<Direction, Label>(); private readonly List<(int id, Button card)> _cards = new List<(int, Button)>();
        private Rect _lastSafe; private float _goldPulse; private Action _refreshWindow;
        public int Selected; public string PerfText = ""; public bool WindowOpen => _window.style.display == DisplayStyle.Flex;

        public void Init(UIDocument doc, World w, IGameActions actions)
        {
            _w = w; _do = actions; _cards.Clear(); _arrows.Clear(); _refreshWindow = null; _root = doc.rootVisualElement; _root.Clear(); _root.pickingMode = PickingMode.Ignore; _bars.Clear(); _menu = null; _overhead = Box(_root); _overhead.StretchToParentSize(); _overhead.pickingMode = PickingMode.Ignore; _safe = Box(_root); _safe.StretchToParentSize(); _safe.pickingMode = PickingMode.Ignore; _lastSafe = default; Build();
        }

        /// <summary>Dokunuş bir arayüz öğesinin üstünde mi?</summary>
        public bool IsOver(Vector2 screen)
        {
            if (_root?.panel == null) return false; var p = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screen.x, Screen.height - screen.y)); var hit = _root.panel.Pick(p); return hit != null && hit != _root && hit != _safe;
        }

        private static VisualElement Box(VisualElement parent) { var e = new VisualElement(); parent.Add(e); return e; }
        private static VisualElement Card(VisualElement parent, Color c, float pad = 10) { var e = Box(parent); e.style.backgroundColor = c; Round(e, 12); e.style.paddingLeft = e.style.paddingRight = pad; e.style.paddingTop = e.style.paddingBottom = pad * 0.6f; return e; }
        private static void Round(VisualElement e, float r) { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; }
        private static Label Text(VisualElement parent, string t, float size = 20, bool bold = false) { var l = new Label(t) { pickingMode = PickingMode.Ignore }; l.style.unityTextGenerator = TextGeneratorType.Standard; /* yeni motor açılışta bazen harfleri bozuyor */ l.style.color = Color.white; l.style.fontSize = size; l.style.marginRight = 6; l.style.whiteSpace = WhiteSpace.Normal; if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold; parent.Add(l); return l; }
        private static Button Btn(VisualElement parent, string t, Color c, Action click)
        {
            var b = new Button(click) { text = t }; b.style.unityTextGenerator = TextGeneratorType.Standard; b.style.backgroundColor = c; b.style.color = Color.white; b.style.fontSize = 20; b.style.minHeight = b.style.minWidth = Touch; b.style.marginTop = b.style.marginBottom = b.style.marginLeft = b.style.marginRight = 7; b.style.paddingLeft = b.style.paddingRight = 16; b.style.unityFontStyleAndWeight = FontStyle.Bold; b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 0; Round(b, 12); parent.Add(b); Press(b); return b;
        }
        public const float Touch = 86;
        /// <summary>Basınca hafif küçülür, bırakınca yaylanarak döner.</summary>
        private static void Press(Button b)
        {
            b.style.transitionProperty = new List<StylePropertyName> { "scale" }; b.style.transitionDuration = new List<TimeValue> { new TimeValue(0.18f, TimeUnit.Second) }; b.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOutBack) };
            void to(float k) => b.style.scale = new Scale(new Vector3(k, k, 1));
            b.RegisterCallback<PointerDownEvent>(_ => { if (b.enabledInHierarchy) to(0.92f); }, TrickleDown.TrickleDown); b.RegisterCallback<PointerUpEvent>(_ => to(1), TrickleDown.TrickleDown); b.RegisterCallback<PointerLeaveEvent>(_ => to(1)); b.RegisterCallback<PointerCancelEvent>(_ => to(1)); b.RegisterCallback<PointerCaptureOutEvent>(_ => to(1));
        }
        /// <summary>Görünen düğmelerin en küçük kenarı ve ekran dışına taşanların adı; deneme oyunu denetler. Kaydırılan pencere içi taşma sayılmaz.</summary>
        public (float size, string outside) ButtonCheck()
        {
            float min = float.MaxValue; string bad = ""; var all = _root.worldBound;
            _root.Query<Button>().ForEach(b =>
            {
                for (VisualElement e = b; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None) return;
                var q = b.worldBound; min = Mathf.Min(min, q.width, q.height); if (b.GetFirstAncestorOfType<ScrollView>() == null && (q.xMin < all.xMin || q.yMin < all.yMin || q.xMax > all.xMax + 0.5f || q.yMax > all.yMax + 0.5f)) bad += b.text + " ";
            }); return (min, bad);
        }
        private static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        private static VisualElement Bar(VisualElement parent, float width, float height, Color c) { var back = Box(parent); back.style.width = width; back.style.height = height; back.style.backgroundColor = new Color(0, 0, 0, 0.55f); Round(back, height / 2); var fill = Box(back); fill.style.height = Length.Percent(100); fill.style.backgroundColor = c; Round(fill, height / 2); return fill; }

        private void Build()
        {
            var top = Box(_safe); top.pickingMode = PickingMode.Ignore; top.style.flexDirection = FlexDirection.Row; top.style.justifyContent = Justify.SpaceBetween; top.style.alignItems = Align.FlexStart;
            var left = Card(top, Panel); _level = Text(left, "", 20, true); _xpFill = Bar(left, 150, 8, new Color(0.4f, 0.7f, 1f)); _fps = Text(left, "", 15);
            var center = Row(top); center.pickingMode = PickingMode.Ignore; center.style.flexWrap = Wrap.NoWrap; center.style.alignItems = Align.FlexStart; var mid = Card(center, Panel); mid.style.alignItems = Align.Center; _phase = Text(mid, "", 22, true); _houseFill = Bar(mid, 280, 14, Good); _houseText = Text(mid, "", 16); _speed = Btn(center, "", Accent, () => _do.NextSpeed()); _speed.style.marginTop = 0; _speed.style.marginLeft = 8; SetSpeed(1);
            var res = Card(top, Panel); res.style.minWidth = 240; _gold = Resource(res, "Altın", "altin"); _gold.style.color = Accent; _wood = Resource(res, "Odun", "odun"); _stone = Resource(res, "Taş", "tas"); _iron = Resource(res, "Demir", "demir"); _food = Resource(res, "Yiyecek", "yiyecek");
            _toasts = Box(_safe); _toasts.pickingMode = PickingMode.Ignore; _toasts.style.position = Position.Absolute; _toasts.style.top = 112; _toasts.style.left = 0; _toasts.style.right = 0; _toasts.style.alignItems = Align.Center;
            _heroes = Box(_safe); _heroes.pickingMode = PickingMode.Ignore; _heroes.style.position = Position.Absolute; _heroes.style.left = 0; _heroes.style.bottom = 0; _heroes.style.flexDirection = FlexDirection.Row;
            _side = Box(_safe); _side.pickingMode = PickingMode.Ignore; _side.style.position = Position.Absolute; _side.style.right = 0; _side.style.bottom = 0; _side.style.alignItems = Align.FlexEnd;
            Btn(_side, "Karakterler", Quiet, () => OpenHeroes()); _toDawn = Btn(_side, "Sabaha geç", Good, () => _do.SkipNight()); _skip = Btn(_side, "Günü bitir", Quiet, () => _do.SkipDay()); _build = Btn(_side, "İnşa", Quiet, () => _do.ToggleBuild());
            _buildBar = Card(_safe, Panel); _buildBar.style.position = Position.Absolute; _buildBar.style.bottom = 0; _buildBar.style.left = _buildBar.style.right = 0; _buildText = Text(_buildBar, "", 18); var row = Row(_buildBar);
            Btn(row, "Ahşap", new Color(0.5f, 0.34f, 0.2f), () => _do.PickBuild(WallTier.Wood)); Btn(row, "Taş", new Color(0.45f, 0.45f, 0.48f), () => _do.PickBuild(WallTier.Stone)); Btn(row, "Demir", new Color(0.3f, 0.36f, 0.45f), () => _do.PickBuild(WallTier.Iron)); _confirm = Btn(row, "Onayla", Good, () => _do.ConfirmBuild()); Btn(row, "Vazgeç", Quiet, () => _do.CancelBuild()); Btn(row, "Geri al", Quiet, () => _do.UndoBuild()); Btn(row, "Hepsini onar", Quiet, () => _do.RepairAll()); Btn(row, "Hepsini yükselt", Quiet, () => _do.UpgradeAll()); Btn(row, "Bitti", Accent, () => _do.ToggleBuild()); row.style.flexWrap = Wrap.NoWrap; row.style.justifyContent = Justify.Center; foreach (var x in row.Children()) { x.style.paddingLeft = x.style.paddingRight = 9; x.style.marginLeft = x.style.marginRight = 6; } /* kısa ekranda da tek satır */ Show(_buildBar, false);
            foreach (Direction d in Enum.GetValues(typeof(Direction)))
            {
                var l = Text(_safe, "", 24, true); l.style.position = Position.Absolute; l.style.color = new Color(1f, 0.45f, 0.35f); _arrows[d] = l;
                if (d == Direction.East) { l.style.right = 6; l.style.top = Length.Percent(42); } else if (d == Direction.West) { l.style.left = 6; l.style.top = Length.Percent(42); } else if (d == Direction.North) { l.style.top = 112; l.style.left = Length.Percent(47); } else { l.style.bottom = 100; l.style.left = Length.Percent(47); }
            }
            _window = Card(_safe, new Color(0.09f, 0.11f, 0.13f, 0.97f), 20); _window.style.position = Position.Absolute; _window.style.left = Length.Percent(22); _window.style.right = Length.Percent(22); _window.style.top = Length.Percent(14); _window.style.maxHeight = Length.Percent(80); Show(_window, false);
        }
        /// <summary>Kaynak satırı: simge, ad ve sağa yaslı miktar. Simgeleri Tools/ikon_uret.py çizer.</summary>
        private static Label Resource(VisualElement p, string name, string file)
        {
            var r = Row(p); r.style.flexWrap = Wrap.NoWrap; r.pickingMode = PickingMode.Ignore; var icon = Icon(r, file, 44); icon.style.marginRight = 10; icon.style.marginTop = icon.style.marginBottom = 1; icon.style.flexShrink = 0;
            Text(r, name, 20).style.flexGrow = 1; return Text(r, "", 22, true);
        }
        private static VisualElement Icon(VisualElement p, string file, float size)
        {
            var icon = Box(p); icon.pickingMode = PickingMode.Ignore; icon.style.width = icon.style.height = size; var image = Resources.Load<Texture2D>("Ikonlar/" + file); if (image == null) Debug.LogError("Simge yok: " + file); icon.style.backgroundImage = new StyleBackground(image); return icon;
        }
        private static VisualElement Row(VisualElement p) { var r = Box(p); r.style.flexDirection = FlexDirection.Row; r.style.flexWrap = Wrap.Wrap; r.style.alignItems = Align.Center; return r; }

        // ---- Pencereler ----

        private ScrollView _body;
        private void Open(string title, Action<VisualElement> fill, bool closable = true, bool wide = false)
        {
            void draw() { _window.Clear(); var head = Row(_window); head.style.justifyContent = Justify.SpaceBetween; Text(head, title, 26, true); if (closable) Btn(head, "Kapat", Quiet, CloseWindow); _body = new ScrollView(); _window.Add(_body); fill(_body); }
            _heroPanel = false; _window.style.left = _window.style.right = Length.Percent(wide ? 5 : 17); _window.style.top = Length.Percent(wide ? 1 : 5); _window.style.maxHeight = Length.Percent(wide ? 98 : 90);
            _refreshWindow = draw; draw(); Show(_window, true);
        }
        public void CloseWindow() { _refreshWindow = null; _heroPanel = false; Show(_window, false); }
        public void RefreshWindow() { if (_refreshWindow == null) return; var at = _body.scrollOffset; _refreshWindow(); var body = _body; body.schedule.Execute(() => body.scrollOffset = at); }

        private static string CostText(Cost c) { var s = ""; if (c.Wood > 0) s += c.Wood + " odun  "; if (c.Stone > 0) s += c.Stone + " taş  "; if (c.Iron > 0) s += c.Iron + " demir  "; if (c.Gold > 0) s += c.Gold + " altın"; return s.Trim(); }
        private void Buy(VisualElement p, string label, Cost cost, Action act) { var row = Row(p); row.style.justifyContent = Justify.SpaceBetween; row.style.flexWrap = Wrap.NoWrap; Text(row, label, 19).style.flexShrink = 1; bool ok = _w.CanPay(cost); var b = Btn(row, CostText(cost), ok ? Good : Quiet, () => { act(); RefreshWindow(); }); b.style.flexShrink = 0; b.SetEnabled(ok); }

        // ---- Açılış menüsü ----

        private VisualElement _menu; private Difficulty _pick;
        public bool MenuOpen => _menu != null;
        /// <summary>resume null ise devam edilecek oyun yoktur; değilse "Devam et" altında yazar.</summary>
        public void OpenMenu(string resume)
        {
            var p = MenuPage("Zombi Ev Savunması", "Gündüz topla, gece evini koru.");
            if (resume != null) { Wide(Btn(p, "Devam et", Good, () => { CloseMenu(); _do.Resume(); })); Text(p, resume, 17).style.marginBottom = 10; }
            Wide(Btn(p, "Yeni oyun", resume == null ? Good : Quiet, () => OpenNewGame(resume)));
            var end = Row(p); end.style.flexWrap = Wrap.NoWrap; bool quit = !Application.isMobilePlatform; Btn(end, "Ayarlar", Quiet, () => OpenSettings(resume)).style.width = quit ? 153 : 320; if (quit) Btn(end, "Çıkış", Quiet, () => _do.Quit()).style.width = 153;
            if (MenuNotice != "") { var n = Text(p, MenuNotice, 17, true); n.style.color = new Color(1f, 0.5f, 0.4f); n.style.maxWidth = 460; n.style.unityTextAlign = TextAnchor.MiddleCenter; }
        }
        /// <summary>Ana menünün altında görünen uyarı.</summary>
        public string MenuNotice = "";
        public void OpenSettings(string resume)
        {
            var p = MenuPage("Ayarlar", "Dokununca açılır ya da kapanır.");
            void line(string name, Setting s) { bool on = _do.IsOn(s); var b = Btn(p, name + (on ? ": açık" : ": kapalı"), on ? Good : Quiet, () => { _do.Toggle(s); OpenSettings(resume); }); Wide(b); }
            line("Ekran sarsıntısı", Setting.Shake); line("Vuruş parlaması", Setting.Flash); if (Application.isMobilePlatform || Application.isEditor) line("Titreşim", Setting.Vibrate);
            Wide(Btn(p, "Geri", Quiet, () => OpenMenu(resume)));
        }
        public void OpenNewGame(string resume)
        {
            var p = MenuPage("Yeni oyun", "Zorluğu seç. Oyun başlayınca değiştirilemez."); var row = Row(p); row.style.flexWrap = Wrap.NoWrap; row.style.alignItems = Align.Stretch;
            foreach (var d in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
            {
                var c = _w.Config.DifficultyOf(d); bool on = d == _pick; var card = Btn(row, "", on ? new Color(0.5f, 0.4f, 0.12f) : Quiet, () => { _pick = d; OpenNewGame(resume); }); card.style.width = 250; card.style.paddingTop = card.style.paddingBottom = 14; card.style.alignItems = Align.FlexStart; card.style.justifyContent = Justify.FlexStart;
                var name = Text(card, c.Name, 24, true); if (on) name.style.color = Accent; var info = Text(card, c.Info, 16); info.style.unityFontStyleAndWeight = FontStyle.Normal; info.style.unityTextAlign = TextAnchor.UpperLeft; info.style.marginTop = 6;
            }
            if (resume != null) { var warn = Text(p, "Şu anki oyunun kaydı silinir ve geri alınamaz.", 17, true); warn.style.color = new Color(1f, 0.5f, 0.4f); warn.style.marginTop = 10; }
            var end = Row(p); end.style.marginTop = 12; Btn(end, "Geri", Quiet, () => OpenMenu(resume)).style.minWidth = 150; Btn(end, "Başla", Good, () => { CloseMenu(); _do.NewGame(_pick); }).style.minWidth = 260;
        }
        private static void Wide(Button b) { b.style.width = 320; b.style.fontSize = 24; }
        private VisualElement MenuPage(string title, string line)
        {
            _menu?.RemoveFromHierarchy(); _menu = Box(_root); _menu.StretchToParentSize(); _menu.style.backgroundColor = new Color(0.04f, 0.06f, 0.07f, 0.72f); _menu.style.alignItems = Align.Center; _menu.style.justifyContent = Justify.Center; Show(_safe, false); Show(_overhead, false);
            var p = Card(_menu, Panel, 34); p.style.alignItems = Align.Center; Text(p, title, 40, true).style.color = Accent; var l = Text(p, line, 18); l.style.marginBottom = 16; return p;
        }
        public void CloseMenu() { _menu?.RemoveFromHierarchy(); _menu = null; Show(_safe, true); Show(_overhead, true); }

        // ---- Karakter paneli ----

        private bool _heroPanel; private int _panelHero, _panelHash;
        /// <summary>Solda sahip olunan karakterler, sağda seçilenin geliştirmeleri ve silahı.</summary>
        public void OpenHeroes(int id = 0)
        {
            if (id == 0) id = Selected; if (_w.FindHero(id) != null) _panelHero = id; if (_w.FindHero(_panelHero) == null) _panelHero = _w.Heroes[0].Id;
            Open("Karakterler", b =>
            {
                _panelHash = PanelHash(); var h = _w.FindHero(_panelHero); var row = Row(b); row.style.flexWrap = Wrap.NoWrap; row.style.alignItems = Align.FlexStart;
                var list = Box(row); list.style.width = 210; list.style.flexShrink = 0; list.style.marginRight = 18;
                foreach (var x in _w.Heroes)
                {
                    int hero = x.Id; var card = Btn(list, "", x == h ? new Color(0.5f, 0.4f, 0.12f) : Quiet, () => { _panelHero = hero; RefreshWindow(); }); card.style.alignItems = Align.FlexStart; card.style.paddingTop = card.style.paddingBottom = 8;
                    Text(card, _w.Config.Hero(x.Kind).Name, 20, true); Text(card, _w.Config.Hero(x.Kind).Role + ", " + WeaponName(x).ToLower(Turkish), 16).style.unityTextAlign = TextAnchor.UpperLeft; Text(card, x.Injured ? "Yaralı" : StateText(x), 16);
                }
                var main = Box(row); main.style.flexGrow = 1; main.style.flexShrink = 1; HeroDetails(main, h);
            }, true, true);
            _heroPanel = true;
        }
        private int PanelHash() { int x = _w.Heroes.Count * 31 + (int)_w.Cycle.Phase; foreach (var h in _w.Heroes) x = HashCode.Combine(x, h.State, h.Injured, (int)h.Hp); return HashCode.Combine(x, _w.Wallet.Gold, _w.Storage[ResourceKind.Wood], _w.Storage[ResourceKind.Stone], _w.Storage[ResourceKind.Iron], _w.Level.Level); }
        private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR");
        private string WeaponName(Hero h) => h.Item == ItemKind.None ? _w.Config.Hero(h.Kind).WeaponName : _w.Config.Item(h.Item).Name;

        private void HeroDetails(VisualElement p, Hero h)
        {
            var c = _w.Config; var g = _w.Weapon(h); Text(p, $"{c.Hero(h.Kind).Name}, {c.Hero(h.Kind).Role.ToLower(Turkish)}    Can {h.Hp:0}/{h.MaxHp:0}    Çanta {_w.BagSize(h)}    Menzil {g.Range:0} m", 19, true); Text(p, "Geliştirmeler", 17).style.color = Accent;
            float ds = c.WeaponUpgrades.DamageStep, rs = c.WeaponUpgrades.RateStep, hs = c.HeroUpgrades.HpStep, dmg = g.Damage * g.Pellets, hp = c.Hero(h.Kind).Hp;
            var grid = Row(p); VisualElement cell() { var q = Box(grid); q.style.width = Length.Percent(50); q.style.paddingRight = 12; q.style.justifyContent = Justify.Center; return q; }
            Upgrade(cell(), h, HeroUpgrade.Damage, "Hasar", l => $"{dmg * (1 + ds * l):0.#}"); Upgrade(cell(), h, HeroUpgrade.Rate, "Atış hızı", l => $"{g.Rate * (1 + rs * l):0.00}/sn"); Upgrade(cell(), h, HeroUpgrade.Hp, "Can", l => $"{hp * (1 + hs * l):0}"); Upgrade(cell(), h, HeroUpgrade.Bag, "Çanta", l => $"{c.Hero(h.Kind).Bag + c.HeroUpgrades.BagStep * l}");
            bool dark = _w.Cycle.Phase == Phase.Night || _w.Cycle.Phase == Phase.Dusk, canGive = !dark && h.State == HeroState.Home;
            Text(p, "Eşya" + (dark ? "   (gece değiştirilemez)" : canGive ? "" : "   (vermek için evde olmalı)"), 17).style.color = Accent;
            var own = Row(p); own.style.justifyContent = Justify.SpaceBetween; Text(own, "Elinde: " + WeaponName(h), 19); if (h.Item != ItemKind.None) Btn(own, "Geri al", Quiet, () => { _do.GiveItem(h.Id, ItemKind.None); RefreshWindow(); }).SetEnabled(canGive);
            foreach (var item in c.Items)
            {
                var k = item.Kind; int stock = _w.ItemStock[(int)k]; var row = Row(p); row.style.justifyContent = Justify.SpaceBetween; row.style.flexWrap = Wrap.NoWrap; Text(row, $"{item.Name}: {item.Damage * item.Pellets:0} hasar, {item.Rate:0.0}/sn, {item.Range:0} m.  Depoda {stock}", 19).style.flexShrink = 1;
                var act = Row(row); act.style.flexWrap = Wrap.NoWrap; act.style.flexShrink = 0; if (stock > 0 && h.Item != k) Btn(act, "Ver", Accent, () => { _do.GiveItem(h.Id, k); RefreshWindow(); }).SetEnabled(canGive);
                bool open = _w.Level.Level >= item.PlayerLevel, ok = open && !dark && _w.CanPay(item.Cost); Btn(act, open ? "Üret: " + CostText(item.Cost) : $"{item.PlayerLevel}. seviyede açılır", ok ? Good : Quiet, () => { _do.CraftItem(k); RefreshWindow(); }).SetEnabled(ok);
            }
        }
        private void Upgrade(VisualElement p, Hero h, HeroUpgrade u, string name, Func<int, string> value)
        {
            int l = World.UpgradeLevel(h, u), max = _w.MaxUpgradeLevel(u), cost = _w.UpgradeCost(h, u); string label = $"{name}  {l}/{max}:  {value(l)}"; if (cost > 0) Buy(p, label + " → " + value(l + 1), new Cost(0, 0, 0, cost), () => _do.UpgradeHero(h.Id, u)); else Text(p, label + "  (en üst)", 19);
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

        public void OpenHouse() => Open($"Ev, {_w.HouseLevel}. seviye", b =>
        {
            Text(b, $"Can {_w.HouseHp:0}/{_w.HouseMaxHp:0}    Depo sınırı {_w.Storage.Capacity}", 18); if (_w.HouseHp < _w.HouseMaxHp) Buy(b, $"Onar: +{_w.Config.House.RepairHp:0} can", new Cost(_w.Config.House.RepairWood, 0, 0, 0), () => _do.RepairHouse());
            if (_w.HouseLevel < _w.Config.HouseLevels.Count) { var n = _w.Config.HouseLevels[_w.HouseLevel]; if (_w.Cycle.Night < n.MinNight) Text(b, $"{_w.HouseLevel + 1}. seviye {n.MinNight}. gecede açılır"); else Buy(b, $"{_w.HouseLevel + 1}. seviye: {n.Hp:0} can, {n.Storage} depo", n.Cost, () => _do.UpgradeHouse()); }
            var test = Row(b); Btn(test, "15 dk ölçüm (aç/kapat)", Quiet, () => { CloseWindow(); _do.ToggleStress(); }); Btn(test, "Ana menü", Quiet, () => { CloseWindow(); _do.OpenMenu(); });
            Text(b, "Aletler", 22, true); string[] tier = { "Kötü", "Taş", "Demir", "Çelik" };
            foreach (var t in _w.Tools.Tools) { string who = "depoda"; var holder = _w.FindHero(t.Holder); if (holder != null) who = _w.Config.Hero(holder.Kind).Name + " kullanıyor"; Text(b, $"{tier[t.Tier]} {(t.Kind == ToolKind.Axe ? "balta" : "kazma")}: {who}", 17); }
            if (_w.Tools.Crafting != ToolKind.None) { Text(b, $"Üretiliyor: {tier[_w.Tools.CraftTier]} {(_w.Tools.Crafting == ToolKind.Axe ? "balta" : "kazma")}, {Mathf.CeilToInt(_w.Tools.CraftLeft)} sn"); return; }
            foreach (var kind in new[] { ToolKind.Axe, ToolKind.Pickaxe })
            {
                string name = kind == ToolKind.Axe ? "balta" : "kazma"; int best = _w.Level.Level >= _w.Config.Tools[1].PlayerLevel ? 1 : 0; Buy(b, $"Yeni {tier[best].ToLowerInvariant()} {name}", _w.Tools.CostOf(best, null), () => _do.Craft(kind, best, null));
                var old = _w.Tools.Tools.Find(t => t.Kind == kind && t.Tier < best && t.Holder == 0); if (old != null) Buy(b, $"{tier[old.Tier]} {name} → {tier[best].ToLowerInvariant()}", _w.Tools.CostOf(best, old), () => _do.Craft(kind, best, old));
            }
        });

        public void OpenStructure(Structure s) => Open(s.Kind == StructureKind.Tower ? "Kule" : s.Gate ? "Kapı" : "Sur", b =>
        {
            Text(b, $"Can {s.Hp:0}/{s.MaxHp:0}", 18); var up = _w.Builder.UpgradeCost(s); if (s.Kind == StructureKind.Wall && s.Tier != WallTier.Iron) Buy(b, "Yükselt", up, () => _do.StructureAction(s.Id, StructureCommand.Upgrade)); if (s.Hp < s.MaxHp) Buy(b, "Onar", _w.Builder.RepairCost(s), () => _do.StructureAction(s.Id, StructureCommand.Repair));
            var row = Row(b); if (s.Kind == StructureKind.Wall) Btn(row, s.Gate ? "Sura çevir" : "Kapıya çevir", Quiet, () => { _do.StructureAction(s.Id, StructureCommand.Gate); CloseWindow(); }); Btn(row, "Taşı", Quiet, () => { CloseWindow(); _do.StructureAction(s.Id, StructureCommand.Move); }); Btn(row, "Yık (yarısı geri gelir)", Danger, () => { CloseWindow(); _do.StructureAction(s.Id, StructureCommand.Demolish); });
        });

        public void OpenDawn() => Open(_w.Cycle.LostLastNight ? $"{_w.Cycle.Night}. gece kaybedildi" : $"{_w.Cycle.Night}. gece atlatıldı", b =>
        {
            Text(b, $"Öldürülen: {_w.NightKills}    Kazanılan altın: {_w.Wallet.NightGold}", 20); if (_w.Cycle.LostLastNight) Text(b, "Altının yarısı ve bütün XP sende kaldı. Bugün hazırlan, aynı gece yeniden gelecek.", 18);
            foreach (var h in _w.Heroes) if (h.Injured) Text(b, $"{_w.Config.Hero(h.Kind).Name} yaralı{(_w.Heroes.Count == 1 ? ", bugün yarı hızda çalışır" : ", bugün dinlenecek")}", 18);
            int next = _w.Cycle.LostLastNight ? _w.Cycle.Night : _w.Cycle.Night + 1; Text(b, $"Sıradaki gece: yaklaşık {_w.Waves.CountFor(next)} zombi{(_w.Waves.IsBloodMoon(next) ? ", KAN AYI" : "")}", 18); Btn(b, "Yeni gün", Accent, () => { CloseWindow(); _do.NextDay(); });
        }, false);

        public void Toast(string text, bool warn = false)
        {
            if (_toasts.childCount >= 3) _toasts.RemoveAt(0); var t = Card(_toasts, warn ? new Color(0.6f, 0.2f, 0.15f, 0.92f) : Panel); t.pickingMode = PickingMode.Ignore; t.style.marginBottom = 4; Text(t, text, 19, true); t.schedule.Execute(() => t.RemoveFromHierarchy()).StartingIn(2800);
        }

        // ---- Her kare ----

        public void SetSpeed(int speed) => _speed.text = $"Hız {speed}x";
        public void PulseGold() => _goldPulse = 1f;
        public Vector2 GoldScreen() { var r = _gold.worldBound; var root = _root.worldBound; return root.width <= 0 || float.IsNaN(r.center.x) ? new Vector2(Screen.width * 0.8f, Screen.height * 0.95f) : new Vector2(r.center.x / root.width * Screen.width, (1f - r.center.y / root.height) * Screen.height); }
        public void SetBuild(bool on, string text, bool canConfirm) { Show(_buildBar, on); _buildText.text = text; _confirm.SetEnabled(canConfirm); }

        public void Tick(Camera cam)
        {
            if (Screen.safeArea != _lastSafe) { _lastSafe = Screen.safeArea; float s = _root.worldBound.height / Mathf.Max(1, Screen.height); if (float.IsNaN(s) || s <= 0) { s = 0; _lastSafe = default; } _safe.style.paddingLeft = 0; _safe.style.left = _lastSafe.xMin * s + 12; _safe.style.right = (Screen.width - _lastSafe.xMax) * s + 12; _safe.style.top = (Screen.height - _lastSafe.yMax) * s + 8; _safe.style.bottom = _lastSafe.yMin * s + 10; }
            var c = _w.Cycle; bool building = _w.Builder.IsOpen;
            // Metinler yalnız değişince yazılır; her karede çöp üretilmez.
            int clock = _w.ClockMinutes / 10 * 10; /* onar dakika ilerler */ int enemies = c.Phase == Phase.Night ? _w.Waves.Remaining + _w.Zombies.Count : 0;
            int hash = HashCode.Combine(HashCode.Combine(c.Phase, clock, enemies, c.Night), HashCode.Combine(_w.Wallet.Gold, _w.Storage[ResourceKind.Wood], _w.Storage[ResourceKind.Stone], _w.Storage[ResourceKind.Iron], _w.Storage[ResourceKind.Food]), _w.Level.Xp, (int)_w.HouseHp, _w.HouseLevel, PerfText); if (hash != _hash) { _hash = hash; Texts(c, clock, enemies); }
            _goldPulse = Mathf.MoveTowards(_goldPulse, 0, Time.unscaledDeltaTime * 5f); float g = 1f + _goldPulse * 0.18f; _gold.style.scale = new Scale(new Vector3(g, g, 1));
            Show(_side, !building); Show(_heroes, !building); Show(_skip, c.Phase == Phase.Day); Show(_toDawn, _w.NightClear); Show(_build, c.Phase == Phase.Day);
            _cam = cam; Cards(); Arrows(cam); if (_heroPanel && _panelHash != PanelHash()) RefreshWindow();
        }
        private int _hash;

        private void Texts(DayCycle c, int clock, int enemies)
        {
string time = $"{clock / 60:00}:{clock % 60:00}"; _phase.text = c.Phase == Phase.Day ? $"{c.Night}. gün   {time}" : c.Phase == Phase.Dusk ? $"{time}   Hava kararıyor" : c.Phase == Phase.Night ? $"{(_w.Waves.IsBloodMoon(c.Night) ? "KAN AYI" : c.Night + ". gece")}   {time}   {(enemies > 0 ? enemies + " zombi" : "sakin")}" : $"{time}   Şafak";
            string max = " / " + _w.Storage.Capacity; _gold.text = _w.Wallet.Gold.ToString(); _wood.text = _w.Storage[ResourceKind.Wood] + max; _stone.text = _w.Storage[ResourceKind.Stone] + max; _iron.text = _w.Storage[ResourceKind.Iron] + max; _food.text = _w.Storage[ResourceKind.Food] + max;
            int next = _w.Level.NextXp, prev = _w.Level.Limits.Xp; _level.text = "★ Seviye " + _w.Level.Level; _xpFill.style.width = Length.Percent(next == 0 ? 100 : 100f * (_w.Level.Xp - prev) / (next - prev));
            float hp = Mathf.Clamp01(_w.HouseHp / _w.HouseMaxHp); _houseFill.style.width = Length.Percent(hp * 100); _houseFill.style.backgroundColor = hp > 0.5f ? Good : hp > 0.25f ? Accent : Danger; _houseText.text = $"Ev {Mathf.Max(0, _w.HouseHp):0} / {_w.HouseMaxHp:0}"; _fps.text = PerfText;
        }

        private string StateText(Hero h)
        {
            if (h.State == HeroState.Down) return "Yerde"; if (h.Injured && h.State == HeroState.Home) return "Yaralı";
            switch (h.State) { case HeroState.Home: return "Evde"; case HeroState.OnRoof: return "Nöbette"; case HeroState.ByFire: return "Ateş başında"; case HeroState.Exploring: return "Keşifte"; case HeroState.Returning: case HeroState.Unloading: return "Dönüyor"; case HeroState.Gathering: return h.Cargo > 0 ? $"Topluyor {h.Cargo}/{_w.BagCapacity(h, h.CargoKind)}" : "Topluyor"; default: return "Yolda"; }
        }
        private void Cards()
        {
            if (_cards.Count != _w.Heroes.Count)
            {
                _heroes.Clear(); _cards.Clear();
                foreach (var h in _w.Heroes) { int id = h.Id; _cards.Add((id, Btn(_heroes, _w.Config.Hero(h.Kind).Name, Panel, () => _do.SelectHero(id)))); }
            }
            // Yalnız ad: seçili olan sarı zeminli, yaralının adı sarı, yere düşenin kırmızı.
            for (int i = 0; i < _cards.Count; i++) { var h = _w.Heroes[i]; var s = _cards[i].card.style; bool on = h.Id == Selected; s.backgroundColor = on ? Accent : Panel; s.color = h.State == HeroState.Down ? (on ? Danger : new Color(1f, 0.45f, 0.35f)) : on ? new Color(0.1f, 0.1f, 0.1f) : h.Injured ? Accent : Color.white; }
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

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using ZombieDefense.Sim;

namespace ZombieDefense.UI
{
    /// <summary>Görünüm: haritanın üstünde kutusuz yazı ve simge, pencerelerde yırtık kâğıt ve mürekkep. Önemli düğmenin arkasında fırça izi vardır.
    /// Görseller Resources/Arayuz altındadır, Tools/arayuz_hazirla.py hazırlar.</summary>
    public sealed partial class Hud
    {
        private static readonly Color Ink = new Color(0.17f, 0.12f, 0.08f), InkSoft = new Color(0.38f, 0.29f, 0.19f), Cream = new Color(0.98f, 0.95f, 0.87f), Red = new Color(0.62f, 0.17f, 0.11f), Plain = Color.clear;
        private static readonly Color Accent = new Color(0.89f, 0.65f, 0.22f), Danger = new Color(0.72f, 0.24f, 0.16f), Good = new Color(0.42f, 0.52f, 0.2f);
        private static Font _body, _head; private static readonly Dictionary<string, Texture2D> Images = new Dictionary<string, Texture2D>();
        private static Texture2D Image(string path) { if (Images.TryGetValue(path, out var t) && t != null) return t; t = Resources.Load<Texture2D>(path); if (t == null) Debug.LogError("Görsel yok: " + path); return Images[path] = t; }

        private static VisualElement Box(VisualElement parent) { var e = new VisualElement(); parent.Add(e); return e; }
        private static VisualElement Row(VisualElement p, bool wrap = false) { var r = Box(p); r.pickingMode = PickingMode.Ignore; r.style.flexDirection = FlexDirection.Row; r.style.flexWrap = wrap ? Wrap.Wrap : Wrap.NoWrap; r.style.alignItems = Align.Center; return r; }
        private static VisualElement Column(VisualElement p) { var c = Box(p); c.pickingMode = PickingMode.Ignore; return c; }
        private static void Round(VisualElement e, float r) { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; }
        private static void Pad(VisualElement e, float x, float y) { e.style.paddingLeft = e.style.paddingRight = x; e.style.paddingTop = e.style.paddingBottom = y; }
        private static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        private static void Fill(VisualElement e, string image, Color tint) { e.style.backgroundImage = new StyleBackground(Image("Arayuz/" + image)); e.style.unityBackgroundImageTintColor = tint; e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); }

        private const string PaperClass = "kagit";
        /// <summary>Öğeyi kâğıda çevirir; içindeki yazılar mürekkep rengi olur.</summary>
        private static VisualElement Paper(VisualElement e, string image, float x, float y) { e.AddToClassList(PaperClass); Fill(e, image, Color.white); Pad(e, x, y); return e; }
        private static bool OnPaper(VisualElement e) { for (; e != null; e = e.parent) if (e.ClassListContains(PaperClass)) return true; return false; }

        /// <summary>head: fırça yazısı (başlık, düğme, sayı); değilse defter yazısı.</summary>
        private static Label Text(VisualElement parent, string t, float size = 20, bool head = false)
        {
            if (_body == null) { _body = Resources.Load<Font>("Arayuz/PatrickHand-Regular"); _head = Resources.Load<Font>("Arayuz/CaveatBrush-Regular"); }
            var l = new Label(t) { pickingMode = PickingMode.Ignore }; l.style.unityTextGenerator = TextGeneratorType.Standard; /* yeni motor açılışta bazen harfleri bozuyor */ l.style.unityFontDefinition = FontDefinition.FromFont(head ? _head : _body); l.style.unityFontStyleAndWeight = FontStyle.Normal;
            l.style.fontSize = size * 1.15f; l.style.whiteSpace = WhiteSpace.Normal; Pad(l, 0, 0); l.style.marginLeft = l.style.marginTop = l.style.marginBottom = 0; l.style.marginRight = 6; parent.Add(l); Tone(l, OnPaper(parent) ? Ink : Cream, !OnPaper(parent)); return l;
        }
        private static void Tone(Label l, Color c, bool shadow) { l.style.color = c; l.style.textShadow = new TextShadow { offset = new Vector2(1f, 1.5f), blurRadius = 5f, color = new Color(0, 0, 0, shadow ? 0.9f : 0f) }; }
        private static Label Soft(VisualElement parent, string t, float size = 17) { var l = Text(parent, t, size); if (OnPaper(parent)) l.style.color = InkSoft; return l; }

        /// <summary>Mürekkep simge. Haritanın üstünde koyu haleli "h_" çeşidi kullanılır.</summary>
        private static VisualElement Art(VisualElement p, string file, float size, Color tint) { var e = Box(p); e.pickingMode = PickingMode.Ignore; e.style.width = e.style.height = size; e.style.flexShrink = 0; Fill(e, file, tint); return e; }
        /// <summary>Kaynakların renkli simgesi; Tools/ikon_uret.py çizer.</summary>
        private static VisualElement Icon(VisualElement p, string file, float size) { var e = Box(p); e.pickingMode = PickingMode.Ignore; e.style.width = e.style.height = size; e.style.flexShrink = 0; e.style.backgroundImage = new StyleBackground(Image("Ikonlar/" + file)); return e; }

        /// <summary>Kutusuz düğme: simge ve yazı. paint verilirse arkasına fırça izi çekilir; ikisi de yoksa yazının altı çizilir. Dokunma alanı görünenden büyüktür.</summary>
        private static Button Btn(VisualElement parent, string t, Color paint, Action click, string icon = null, bool column = false, float size = 21)
        {
            var b = new Button(click) { name = t }; var s = b.style; s.backgroundColor = Color.clear; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 0; s.minHeight = s.minWidth = Touch; s.marginTop = s.marginBottom = s.marginLeft = s.marginRight = 4; Pad(b, column ? 6 : 18, 0);
            s.flexDirection = column ? FlexDirection.Column : FlexDirection.Row; s.alignItems = Align.Center; s.justifyContent = Justify.Center; s.flexShrink = 0; parent.Add(b); Press(b); b.RegisterCallback<GeometryChangedEvent>(_ => Stroke(b)); bool paper = OnPaper(parent);
            if (icon != null) { var i = Art(b, icon, column ? 42 : 32, icon.StartsWith("h_") ? Color.white : paper ? Ink : Cream); if (!column && t != "") i.style.marginRight = 10; }
            else { var line = Box(b); line.name = "cizgi"; line.pickingMode = PickingMode.Ignore; line.style.position = Position.Absolute; line.style.left = 12; line.style.right = 12; line.style.bottom = 17; line.style.height = 8; Fill(line, "cizgi", paper ? new Color(Ink.r, Ink.g, Ink.b, 0.55f) : Plain); }
            var l = Text(b, t, column ? 17 : size, true); l.style.marginRight = 0; l.style.whiteSpace = WhiteSpace.NoWrap; Look(b, paint); return b;
        }
        /// <summary>Düğmenin fırça izini ve yazı rengini değiştirir.</summary>
        private static void Look(Button b, Color paint, Color? text = null)
        {
            bool painted = paint.a > 0, paper = OnPaper(b); b.userData = painted ? (object)paint : null; if (painted) Stroke(b); else b.style.backgroundImage = StyleKeyword.None; var c = text ?? (painted ? (paint == Accent ? Ink : Cream) : paper ? Ink : Cream);
            foreach (var e in b.Children()) if (e is Label l) Tone(l, c, !painted && !paper); else if (e.name == "cizgi") Show(e, !painted); else if (painted && e.name != "renkli") e.style.unityBackgroundImageTintColor = c;
        }
        /// <summary>Dar düğmede kısa fırça izi kullanılır, uzunu sıkışıp saçaklanmasın.</summary>
        private static void Stroke(Button b) { if (b.userData is Color paint) Fill(b, b.layout.width > 2.3f * b.layout.height ? "firca" : "firca_kisa", paint); }

        public const float Touch = 86;
        /// <summary>Basınca hafif küçülür, bırakınca yaylanarak döner.</summary>
        private static void Press(Button b)
        {
            b.style.transitionProperty = new List<StylePropertyName> { "scale" }; b.style.transitionDuration = new List<TimeValue> { new TimeValue(0.18f, TimeUnit.Second) }; b.style.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOutBack) };
            void to(float k) => b.style.scale = new Scale(new Vector3(k, k, 1));
            b.RegisterCallback<PointerDownEvent>(_ => { if (b.enabledInHierarchy) to(0.92f); }, TrickleDown.TrickleDown); b.RegisterCallback<PointerUpEvent>(_ => to(1), TrickleDown.TrickleDown); b.RegisterCallback<PointerLeaveEvent>(_ => to(1)); b.RegisterCallback<PointerCancelEvent>(_ => to(1)); b.RegisterCallback<PointerCaptureOutEvent>(_ => to(1));
        }

        private static VisualElement Bar(VisualElement parent, float width, float height, Color c) { var back = Box(parent); back.pickingMode = PickingMode.Ignore; back.style.width = width; back.style.height = height; back.style.backgroundColor = new Color(0, 0, 0, 0.55f); Round(back, height / 2); var fill = Box(back); fill.pickingMode = PickingMode.Ignore; fill.style.height = Length.Percent(100); fill.style.backgroundColor = c; Round(fill, height / 2); return fill; }

        /// <summary>Kaydırma çubuğu ince bir kurşun kalem çizgisi gibi durur.</summary>
        private static ScrollView Scroll(VisualElement p)
        {
            var v = new ScrollView { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; p.Add(v); v.contentContainer.style.paddingRight = 10; var bar = v.verticalScroller; bar.style.width = 8; bar.style.borderLeftWidth = bar.style.borderRightWidth = 0; bar.style.backgroundColor = Color.clear; Show(bar.lowButton, false); Show(bar.highButton, false);
            bar.slider.style.marginTop = bar.slider.style.marginBottom = 0; bar.slider.style.width = 8;
            foreach (var part in new[] { "unity-tracker", "unity-dragger" }) { var e = bar.Q(part); if (e == null) continue; e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = 0; e.style.width = 6; e.style.left = 1; e.style.backgroundColor = new Color(Ink.r, Ink.g, Ink.b, part == "unity-tracker" ? 0.12f : 0.5f); Round(e, 3); }
            return v;
        }

        /// <summary>Fiyatı kaynak simgeleriyle yazar.</summary>
        private static void Price(VisualElement b, Cost c, float size = 20)
        {
            void one(int n, string file) { if (n == 0) return; Text(b, n.ToString(), size, true).style.marginRight = 2; var i = Icon(b, file, size * 1.4f); i.name = "renkli"; i.style.marginRight = 5; }
            one(c.Wood, "odun"); one(c.Stone, "tas"); one(c.Iron, "demir"); one(c.Gold, "altin");
        }
        /// <summary>Simge, ad ve altında açıklama.</summary>
        private static VisualElement Entry(VisualElement p, string icon, string name, string info)
        {
            var row = Row(p); row.style.justifyContent = Justify.SpaceBetween; var left = Row(row); left.style.flexShrink = 1; if (icon != null) Art(left, icon, 34, Ink).style.marginRight = 12;
            var col = Column(left); col.style.flexShrink = 1; Text(col, name, 20, true); if (!string.IsNullOrEmpty(info)) Soft(col, info); return row;
        }
        private Button Buy(VisualElement p, string icon, string name, string info, Cost cost, Action act)
        {
            bool ok = _w.CanPay(cost); var b = Btn(Entry(p, icon, name, info), "", ok ? Good : Plain, () => { act(); RefreshWindow(); }); b.name = name; Price(b, cost); Look(b, ok ? Good : Plain); b.SetEnabled(ok); return b;
        }
        /// <summary>Farklı bilgi gruplarını ayıran kalem çizgisi. Kâğıttaki her yeni gruptan önce çekilir.</summary>
        private static void Divider(VisualElement p) { var e = Box(p); e.pickingMode = PickingMode.Ignore; e.style.height = 10; e.style.flexShrink = 0; e.style.alignSelf = Align.Stretch; e.style.marginTop = 7; e.style.marginBottom = 5; e.style.marginRight = 6; Fill(e, "ayrac", new Color(Ink.r, Ink.g, Ink.b, 0.6f)); }
        /// <summary>Yan yana duran grupların arasındaki dik çizgi.</summary>
        private static VisualElement DividerUp(VisualElement p) { var e = Box(p); e.pickingMode = PickingMode.Ignore; e.style.width = 10; e.style.flexShrink = 0; e.style.alignSelf = Align.Stretch; Fill(e, "ayrac_dik", new Color(Ink.r, Ink.g, Ink.b, 0.6f)); return e; }
        /// <summary>Çizgiyle ayrılmış yeni grup ve başlığı.</summary>
        private static void Section(VisualElement p, string t, string note = "") { Divider(p); var r = Row(p); Text(r, t, 21, true).style.color = Red; if (note != "") Soft(r, note, 16); }
    }
}

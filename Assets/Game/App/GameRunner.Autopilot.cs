using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using ZombieDefense.Sim;
using ZombieDefense.UI;
using ZombieDefense.View;
using EventType = ZombieDefense.Sim.EventType;
using Phase = ZombieDefense.Sim.Phase;

namespace ZombieDefense.App
{
    /// <summary>Yalnız bilgisayarda: "-otomatik klasör" ile oyunu kendi oynar, ekran görüntüsü alıp kapanır.</summary>
    public sealed partial class GameRunner
    {
        private bool StartAutopilot()
        {
#if UNITY_STANDALONE
            var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-otomatik");
            if (i >= 0 && i + 1 < args.Length) { _autopilot = true; _autopilotQuiet = 0.02f; ApplySettings(); /* deneme sırasında neredeyse sessiz */ Application.runInBackground = true; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; Directory.CreateDirectory(args[i + 1]); Use(new World(_config, 5)); StartCoroutine(Autopilot(args[i + 1])); return true; }
#endif
            return false;
        }

#if UNITY_STANDALONE
        private string _shotDir; private int _shotNo;
        private IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(_shotDir, $"{++_shotNo:00}-{name}.png")); yield return null; yield return null; }
        private IEnumerator Until(Func<bool> done, float speed = 6f) { Time.timeScale = speed; float limit = Time.realtimeSinceStartup + 40f; while (!done() && Time.realtimeSinceStartup < limit) yield return null; if (!done()) Debug.LogError("Otomatik deneme: beklenen duruma gelinmedi"); Time.timeScale = 1; }
        private ResourceNode Nearest(NodeKind k) => _w.Resources.NearestAvailable(k, _w.CampCenter);

        /// <summary>Sanal parmaklarla haritayı kaydırır; dokunma zinciri kopuksa hata yazar.</summary>
        private IEnumerator SwipeTest()
        {
            Debug.Log("Fare algılandı: " + (Mouse.current != null)); var ts = InputSystem.AddDevice<Touchscreen>(); Vector2 c = new Vector2(Screen.width, Screen.height) * 0.5f, step = new Vector2(-Screen.width * 0.012f, 0);
            for (int fingers = 1; fingers <= 2; fingers++)
            {
                float before = Rig.FocusPoint.x;
                for (int k = 0; k <= 21; k++)
                {
                    var phase = k == 0 ? UnityEngine.InputSystem.TouchPhase.Began : k == 21 ? UnityEngine.InputSystem.TouchPhase.Ended : UnityEngine.InputSystem.TouchPhase.Moved;
                    for (int f = 0; f < fingers; f++) InputSystem.QueueStateEvent(ts, new TouchState { touchId = fingers * 10 + f, phase = phase, position = c + step * Mathf.Min(k, 20) + Vector2.up * (f * Screen.height * 0.15f) });
                    yield return null;
                }
                yield return new WaitForSecondsRealtime(1f); float moved = Rig.FocusPoint.x - before; if (moved > 2f) Debug.Log($"Kaydırma tamam, {fingers} parmak: {moved:0.0} m"); else Debug.LogError($"Kaydırma çalışmıyor, {fingers} parmak: {moved:0.0} m"); if (fingers == 1) yield return Shot("kaydirildi");
            }
            float zoom = Rig.ZoomDistance; yield return TwoFingers(ts, 30, c, Vector2.zero, 0.05f, 0.2f); Check("Yakınlaştırma", Rig.ZoomDistance < zoom - 2f, $"{zoom:0} -> {Rig.ZoomDistance:0} m"); Rig.Zoom(zoom / Rig.ZoomDistance);
            InputSystem.RemoveDevice(ts); Rig.Focus(WorldView.V(_w.CampCenter));
        }

        private static void Check(string name, bool ok, string detail) { if (ok) Debug.Log($"{name} tamam: {detail}"); else Debug.LogError($"{name} çalışmıyor: {detail}"); }

        private static void Finger(Touchscreen ts, int id, int k, int last, Vector2 at) => InputSystem.QueueStateEvent(ts, new TouchState { touchId = id, phase = k == 0 ? UnityEngine.InputSystem.TouchPhase.Began : k == last ? UnityEngine.InputSystem.TouchPhase.Ended : UnityEngine.InputSystem.TouchPhase.Moved, position = at });

        /// <summary>İki parmağı orta nokta ve aralık (ekran yüksekliğinin payı) değişerek yürütür.</summary>
        private IEnumerator TwoFingers(Touchscreen ts, int id, Vector2 middle, Vector2 move, float gapFrom, float gapTo)
        {
            for (int k = 0; k <= 21; k++) { float t = Mathf.Min(k, 20) / 20f; var half = Vector2.up * Mathf.Lerp(gapFrom, gapTo, t) * Screen.height; var m = middle + move * t; Finger(ts, id, k, 21, m - half); Finger(ts, id + 1, k, 21, m + half); yield return null; }
            yield return new WaitForSecondsRealtime(0.8f);
        }

        /// <summary>İnşa modunda tek parmak sur çizer, kalkınca kurulur ve harita durur; iki parmak haritayı kaydırır, sur kurulmaz.</summary>
        private IEnumerator BuildSwipeTest()
        {
            PickBuild(BuildItem.Wall(WallTier.Wood)); yield return null; var ts = InputSystem.AddDevice<Touchscreen>(); Vector2 from = At(43, 53), to = At(51, 53); float x = Rig.FocusPoint.x; int n = _w.Grid.Structures.Count;
            for (int k = 0; k <= 21; k++) { Finger(ts, 40, k, 21, Vector2.Lerp(from, to, Mathf.Min(k, 20) / 20f)); yield return null; if (k == 18) yield return Shot("sur-ciziliyor"); }
            yield return null; yield return null; int built = _w.Grid.Structures.Count - n; Check("Parmakla sur çizme", built >= 3 && Mathf.Abs(Rig.FocusPoint.x - x) < 0.1f, $"{built} parça, {_build.Message}"); n = _w.Grid.Structures.Count;
            yield return TwoFingers(ts, 50, new Vector2(Screen.width * 0.42f, Screen.height * 0.5f), Vector2.left * Screen.width * 0.2f, 0.1f, 0.1f); Check("Sur seçiliyken kaydırma", Rig.FocusPoint.x - x > 2f && _w.Grid.Structures.Count == n, $"{Rig.FocusPoint.x - x:0.0} m"); InputSystem.RemoveDevice(ts);
            if (n == 0) yield break; var wall = _w.Grid.Structures[n - 1]; int id = wall.Id; Rig.Focus(new Vector3(x, 0, _w.CampCenter.Y)); yield return new WaitForSecondsRealtime(0.4f); PickBuild(null); _build.DragStart(At(wall.X + 1, wall.Y + 1)); var spot = Spot(BuildItem.Wall(WallTier.Wood), 41, 52); for (int k = 0; k <= 10; k++) { _build.Drag(Vector2.Lerp(At(wall.X + 1, wall.Y + 1), At(spot.x + 1, spot.y + 1), k / 10f)); yield return null; } _build.DragEnd(); wall = _w.Grid.Find(id); Check("Kurulu yapıyı sürükleme", wall != null && Mathf.Abs(wall.X - spot.x) <= 2 && Mathf.Abs(wall.Y - spot.y) <= 2, _build.Message);
            while (_w.Grid.Structures.Count > 0 && _w.Builder.Undo()) { } _view.RefreshStructures(); Rig.Focus(new Vector3(x, 0, _w.CampCenter.Y));
        }
        private Vector2 At(float x, float y) => Rig.Camera.WorldToScreenPoint(new Vector3(x, 0, y));
        /// <summary>İstenen köşeye en yakın kurulabilir yer.</summary>
        private (int x, int y) Spot(BuildItem item, int x, int y)
        {
            for (int r = 0; r < 12; r++) for (int dx = -r; dx <= r; dx++) for (int dy = -r; dy <= r; dy++) if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) == r && _w.Builder.Check(item, x + dx, y + dy) == BuildResult.Ok) return (x + dx, y + dy);
            Debug.LogError("Otomatik deneme: kurulacak yer yok: " + item.Kind); return (x, y);
        }

        /// <summary>Panele fare olayı yollar; pencere odakta olmasa da çalışır.</summary>
        private void Press(UnityEngine.EventType type, Vector2 screen)
        {
            var root = Document.rootVisualElement; var all = root.worldBound; var e = new Event { type = type, button = 0, clickCount = 1, mousePosition = new Vector2(screen.x / Screen.width * all.width, (1 - screen.y / Screen.height) * all.height) };
            if (type == UnityEngine.EventType.MouseDown) { using var d = PointerDownEvent.GetPooled(e); root.panel.visualTree.SendEvent(d); } else if (type == UnityEngine.EventType.MouseUp) { using var u = PointerUpEvent.GetPooled(e); root.panel.visualTree.SendEvent(u); } else { using var m = PointerMoveEvent.GetPooled(e); root.panel.visualTree.SendEvent(m); }
        }
        private IEnumerator PressOn(string button) { var p = _hud.ButtonAt(button); Press(UnityEngine.EventType.MouseDown, p); yield return null; Press(UnityEngine.EventType.MouseUp, p); yield return null; yield return null; }
        /// <summary>Panelden tutup haritaya sürükler ve bırakır.</summary>
        private IEnumerator DragOut(string button, (int x, int y) to, string shot = null)
        {
            Vector2 a = _hud.ButtonAt(button), b = At(to.x + 1, to.y + 1); Press(UnityEngine.EventType.MouseDown, a); yield return null; for (int k = 1; k <= 12; k++) { Press(UnityEngine.EventType.MouseMove, Vector2.Lerp(a, b, k / 12f)); yield return null; } if (shot != null) { yield return null; yield return Shot(shot); }
            Press(UnityEngine.EventType.MouseUp, b); yield return null; yield return null;
        }
        /// <summary>Başlıklar açılıp kapanır, dokununca kart çıkar, sürükleyince kurulur, panelin üstüne bırakınca kurulmaz.</summary>
        private IEnumerator PanelTest()
        {
            yield return Shot("insa-paneli"); Buttons("inşa paneli, duvar"); yield return PressOn("Ahşap sur"); Check("Bilgi kartı", _hud.CardOpen, "Ahşap sur"); yield return Shot("kart-sur"); yield return PressOn("Ahşap sur"); Check("Kart kapanması", !_hud.CardOpen, "ikinci dokunuş");
            yield return PressOn("Atölye"); Buttons("inşa paneli, atölye"); yield return PressOn("Silah tezgâhı"); Check("Atölye kartı", _hud.CardOpen, "Silah tezgâhı"); yield return Shot("kart-silah-tezgahi"); int n = _w.Grid.Structures.Count, wood = _w.Storage[ResourceKind.Wood];
            var p = _hud.ButtonAt("Alet tezgâhı"); Press(UnityEngine.EventType.MouseDown, p); yield return null; foreach (float d in new[] { 0.1f, 0.3f, 0.1f, 0.01f }) { Press(UnityEngine.EventType.MouseMove, p + Vector2.left * (d * Screen.width)); yield return null; } Press(UnityEngine.EventType.MouseUp, p + Vector2.left * (0.01f * Screen.width)); yield return null; yield return null; Check("Panele geri bırakma", _w.Grid.Structures.Count == n && _w.Storage[ResourceKind.Wood] == wood, n + " yapı");
            var full = (x: 49, y: 59); yield return DragOut("Alet tezgâhı", full, "surukleme-olmaz"); Check("Kampın içine bırakma", _w.Grid.Structures.Count == n, _build.Message);
            var at = Spot(BuildItem.Of(StructureKind.ToolBench), 57, 64); yield return DragOut("Alet tezgâhı", at, "surukleme"); Check("Sürükleyip kurma", _w.Has(StructureKind.ToolBench) && _w.Grid.Structures[n].X == at.x && _w.Grid.Structures[n].Y == at.y, _build.Message);
            at = Spot(BuildItem.Of(StructureKind.WeaponBench), 41, 61); yield return DragOut("Silah tezgâhı", at); at = Spot(BuildItem.Of(StructureKind.Grindstone), 41, 56); yield return DragOut("Bileme taşı", at); Check("Atölye", _w.Has(StructureKind.WeaponBench) && _w.Has(StructureKind.Grindstone), $"hasar x{_w.DamageFactor}, toplama x{_w.GatherFactor}");
            yield return PressOn("Depo"); Buttons("inşa paneli, depo"); int room = _w.Storage.Limit(ResourceKind.Wood); int x0 = 42; foreach (var (name, kind) in new[] { ("Odunluk", StructureKind.WoodStore), ("Taş ambarı", StructureKind.StoneStore), ("Demir deposu", StructureKind.IronStore), ("Kiler", StructureKind.FoodStore) }) { at = Spot(BuildItem.Of(kind), x0, 67); x0 += 4; yield return DragOut(name, at); Check("Kurma, " + name, _w.Has(kind), _build.Message); }
            Check("Depo yeri", _w.Storage.Limit(ResourceKind.Wood) == room + 150, room + " > " + _w.Storage.Limit(ResourceKind.Wood)); yield return PressOn("Odunluk"); yield return Shot("kart-odunluk"); yield return PressOn("Odunluk"); yield return PressOn("Duvar");
        }

        /// <summary>Seçili karaktere yere dokunarak nöbet yeri verilir: içeride, dışarıda, çadırda değil.</summary>
        private IEnumerator PostTest()
        {
            var h = _w.Heroes[0]; Rig.Zoom(0.62f); Rig.Focus(WorldView.V(_w.CampCenter)); yield return new WaitForSecondsRealtime(0.6f); var keep = h.Post; var inside = new Vec2(52, 57); _selected = 0; SelectHero(1); yield return null; yield return null; yield return Shot("nobet-secim"); OnTap(At(inside.X, inside.Y)); Check("İçeride nöbet yeri", Vec2.Distance(h.Post, inside) < 0.3f && _selected == 0, h.Post.X + ", " + h.Post.Y); yield return Until(() => Vec2.Distance(h.Pos, h.Post) < 0.1f, 2f); yield return null; Check("Nöbet yeri işareti", _post.Visible, "bayrak"); yield return Shot("nobet-iceride");
            SelectHero(1); OnTap(At(47, 62.6f)); Check("Çadıra dokunma", _hud.WindowOpen && Vec2.Distance(h.Post, inside) < 0.3f, "kamp penceresi"); _hud.CloseWindow(); _selected = 1; var out_ = new Vec2(56.5f, 61.5f); OnTap(At(out_.X, out_.Y)); Check("Dışarıda nöbet yeri", !_w.InCamp(h.Post) && Vec2.Distance(h.Post, out_) < 1.5f, h.Post.X + ", " + h.Post.Y); yield return Until(() => Mathf.Abs(h.Pos.X - 54) < 0.5f, 1f); yield return Shot("kapidan-gecis"); yield return Until(() => Vec2.Distance(h.Pos, h.Post) < 0.1f, 2f); yield return new WaitForSecondsRealtime(0.3f); yield return Shot("nobet-disarida"); Check("Dışarıda korunmasız", _w.Exposed(h), StateName(h)); _w.SetPost(1, keep); Rig.Zoom(1 / 0.62f);
        }
        private static string StateName(Hero h) => h.State.ToString();

        /// <summary>Ağaç devrilip, çalı ve kaya küçülerek kaybolur; yenilenince geri büyür.</summary>
        private IEnumerator DepleteTest()
        {
            var tree = Nearest(NodeKind.Tree); var bush = Nearest(NodeKind.Bush); var rock = Nearest(NodeKind.Rock); int t = tree.Amount, b = bush.Amount, r = rock.Amount; rock.Amount = r / 2; bush.Amount = b / 2; _w.Fog.Reveal(rock.Pos, 12); Rig.Focus(WorldView.V(rock.Pos)); yield return new WaitForSecondsRealtime(0.8f);
            float half = _view.NodeSize(rock.Id); Check("Yarısı alınan kaya", half > 0.5f && half < 0.9f, half.ToString("0.00")); yield return Shot("yarim-kaya"); Rig.Focus(WorldView.V(tree.Pos)); tree.Amount = bush.Amount = rock.Amount = 0; yield return new WaitForSecondsRealtime(1f); yield return Shot("devrilen-agac");
            yield return new WaitForSecondsRealtime(2f); float left = _view.NodeSize(tree.Id) + _view.NodeSize(bush.Id) + _view.NodeSize(rock.Id); Check("Tükenenler kayboldu", left == 0, left.ToString("0.00")); yield return Shot("kaybolan-agac");
            tree.Amount = t; bush.Amount = b; rock.Amount = r; yield return new WaitForSecondsRealtime(1.2f); Check("Yenilenenler geri geldi", _view.NodeSize(tree.Id) == 1 && _view.NodeSize(rock.Id) == 1, _view.NodeSize(tree.Id).ToString("0.00")); Rig.Focus(WorldView.V(_w.CampCenter));
        }

        /// <summary>Kapalı silah alınamaz; görev bitince açılır, alınınca depoya girer.</summary>
        private IEnumerator ShopTest()
        {
            _hud.OpenShop(); yield return new WaitForSecondsRealtime(0.2f); yield return Shot("magaza"); Buttons("mağaza"); int gold = _w.Wallet.Gold; Check("Kapalı silah", _w.BuyItem(ItemKind.Rifle) == BuildResult.Locked && _w.Wallet.Gold == gold, _w.QuestProgress(ItemKind.Rifle) + "/" + _config.Item(ItemKind.Rifle).Goal);
            int night = _w.Cycle.Night; _w.Cycle.Night = 6; BuyItem(ItemKind.Rifle); _hud.RefreshWindow(); yield return new WaitForSecondsRealtime(0.2f); Check("Mağazadan alma", _w.ItemStock[(int)ItemKind.Rifle] == 1 && _w.Wallet.Gold < gold, gold + " > " + _w.Wallet.Gold); yield return Shot("magaza-acik"); _w.Cycle.Night = night; _hud.CloseWindow();
        }
        /// <summary>Nöbetteki iki karakter bütün silahları sırayla dener.</summary>
        private IEnumerator WeaponTest()
        {
            var a = _w.Heroes[0]; var b = _w.Heroes[1]; var old = (a.Item, b.Item); Rig.Zoom(0.45f); void hold(Hero h, ItemKind k) { h.Item = k; h.Ammo = _w.Weapon(h).Magazine; h.ReloadLeft = h.ShotTimer = 0; }
            for (int k = 1; k <= _config.Items.Count; k += 2) { hold(a, (ItemKind)k); hold(b, (ItemKind)(k + 1)); int kills = _w.TotalKills, boom = _sound.Played[(int)Sound.Patlama]; for (int i = 0; i < 9; i++) _w.Zombies.Add(ZombieKind.Walker, _w.CampCenter + new Vec2(7.5f + i % 3, 2.5f + i / 3), 90, 1, 0); if (k + 1 == (int)ItemKind.Launcher) { yield return Until(() => _sound.Played[(int)Sound.Patlama] > boom, 1f); yield return Shot("patlama"); } yield return new WaitForSecondsRealtime(1.2f); yield return Shot($"silah-{(ItemKind)k}-{(ItemKind)(k + 1)}"); yield return new WaitForSecondsRealtime(1f); Check($"{(ItemKind)k} ve {(ItemKind)(k + 1)}", _w.TotalKills > kills, _w.TotalKills - kills + " zombi"); }
            hold(a, old.Item1); hold(b, old.Item2); Rig.Zoom(2f);
        }

        /// <summary>Denemede kendiliğinden olmayan olayları yollar, düğmeye parmakla basar.</summary>
        private IEnumerator SoundTest()
        {
            _hud.CloseWindow(); yield return new WaitForSecondsRealtime(0.1f); var ts = InputSystem.AddDevice<Touchscreen>(); var p = _hud.ButtonAt("Karakterler"); for (int k = 0; k <= 3; k++) { Finger(ts, 60, k, 3, p); yield return null; } yield return null; yield return null; if (Application.isFocused) Check("Düğmeye dokunma", _hud.WindowOpen, p.ToString()); else { _sound.Play(Sound.Dugme); Debug.Log("Düğmeye dokunma atlandı: pencere odakta değil"); } _hud.CloseWindow(); InputSystem.RemoveDevice(ts);
            var h = _w.CampCenter; var sling = _w.Heroes.Find(x => x.Kind == HeroKind.Sling); _w.Events.Add(EventType.ShotFired, sling.Id, 0, 0, sling.Pos, h); _w.Events.Add(EventType.NodeDepleted, 0, (int)NodeKind.Tree, 0, h); _w.Events.Add(EventType.CampDamaged, 0, 0, 1, h); Events(); Struck(Nearest(NodeKind.Rock).Id); yield return new WaitForSecondsRealtime(0.5f);
            _w.Events.Add(EventType.CampDestroyed, 0, 0, 0, h); Events(); yield return new WaitForSecondsRealtime(1f);
        }
        private float _peak; private int _loudFrames, _frames;
        /// <summary>Çıkışın tepe düzeyini ölçer; 1'i geçen kare cızırdar.</summary>
        private IEnumerator Listen() { var l = new float[1024]; var rr = new float[1024]; while (true) { AudioListener.GetOutputData(l, 0); AudioListener.GetOutputData(rr, 1); float m = 0; for (int i = 0; i < l.Length; i++) m = Mathf.Max(m, Mathf.Abs(l[i]), Mathf.Abs(rr[i])); _peak = Mathf.Max(_peak, m); _frames++; if (m > _autopilotQuiet) _loudFrames++; yield return null; } }
        private void SoundReport()
        {
            string all = "", missing = ""; foreach (Sound s in Enum.GetValues(typeof(Sound))) { all += $"{s} {_sound.Played[(int)s]}, "; if (_sound.Played[(int)s] == 0) missing += s + " "; }
            Check("Sesler", missing == "" && _peak > 0 && _loudFrames == 0, $"{all}tepe {_peak / _autopilotQuiet:0.00}, taşan kare {_loudFrames}/{_frames} {(missing == "" ? "" : "çalınmayan: " + missing)}");
        }
        private void Buttons(string where) { var (size, outside) = _hud.ButtonCheck(); Check("Düğme boyu, " + where, size >= Hud.Touch - 1.5f /* piksele yuvarlanır */ && outside == "", $"en küçük {size:0} birim {outside}"); }

        /// <summary>Menü oyunu durdurur, zorluk yeni oyuna geçer. Gerçek kayda dokunmaz.</summary>
        private IEnumerator MenuTest()
        {
            ShowMenu(true); float at = _w.Cycle.Elapsed; yield return new WaitForSecondsRealtime(0.5f); Check("Menüde oyun durur", _w.Cycle.Elapsed == at, at.ToString("0.0")); yield return Shot("menu"); Buttons("menü"); _hud.OpenNewGame("1. gün"); yield return new WaitForSecondsRealtime(0.2f); yield return Shot("yeni-oyun"); Buttons("yeni oyun");
            _hud.OpenSettings("1. gün"); Toggle(Setting.Shake); Rig.Shake(1f); bool off = Rig.ShakeLeft == 0; Toggle(Setting.Shake); Rig.Shake(1f); bool on = Rig.ShakeLeft == 1; yield return new WaitForSecondsRealtime(1.2f); Check("Sarsıntı ayarı", off && on && Rig.ShakeLeft == 0, $"{off} {on} {Rig.ShakeLeft}"); bool loud = AudioListener.volume > 0; Toggle(Setting.Sound); bool mute = AudioListener.volume == 0; Toggle(Setting.Sound); Check("Ses ayarı", loud && mute && AudioListener.volume > 0, AudioListener.volume.ToString("0.00")); yield return Shot("ayarlar"); Buttons("ayarlar");
            _hud.CloseMenu(); NewGame(Difficulty.Easy); yield return new WaitForSecondsRealtime(0.3f); Check("Kolay oyun", _w.Difficulty == Difficulty.Easy && _w.Storage[ResourceKind.Wood] == 40 && _w.Cycle.Elapsed > 0, _w.Storage[ResourceKind.Wood] + " odun"); Use(new World(_config, 5)); yield return new WaitForSecondsRealtime(0.3f);
        }

        /// <summary>1000 zombiyle kare hızı; en yavaş karelerde ne olduğunu da yazar.</summary>
        private IEnumerator PerfTest()
        {
            ToggleStress(); yield return Until(() => _w.Cycle.Phase == Phase.Night); yield return new WaitForSecondsRealtime(2f); var slow = new List<string>();
            for (float end = Time.realtimeSinceStartup + 10.5f; Time.realtimeSinceStartup < end;) { yield return null; if (Time.unscaledDeltaTime > 0.02f) slow.Add($"{Time.unscaledDeltaTime * 1000:0} ms ({_w.TotalKills} öldürme)"); }
            string perf = _perfText; Debug.Log("Yavaş kareler: " + string.Join(", ", slow)); yield return Shot("olcum"); Debug.Log("Otomatik deneme bitti: " + perf);
        }

        /// <summary>"-bolum gun|kamp|dovus" yalnız o parçayı koşar; verilmezse hepsi sırayla koşar ve sesler de denetlenir.</summary>
        private IEnumerator Autopilot(string dir)
        {
            Application.logMessageReceived += (_, _, t) => { if (t == LogType.Exception) Application.Quit(1); }; // yarıda kalan deneme boşuna beklemesin
            var args = Environment.GetCommandLineArgs(); int b = Array.IndexOf(args, "-bolum"); string part = b >= 0 && b + 1 < args.Length ? args[b + 1] : "";
            _shotDir = dir; while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null; if (Array.IndexOf(Environment.GetCommandLineArgs(), "-yalniz-olcum") >= 0) { yield return new WaitForSecondsRealtime(1f); yield return PerfTest(); Application.Quit(); yield break; }
            StartCoroutine(Listen()); yield return new WaitForSecondsRealtime(1.5f);
            if (part == "" || part == "gun") yield return DayPart(); if (part != "gun") { yield return SecondHero(); if (part != "dovus") yield return CampPart(); else { _w.Builder.Open(); _w.Builder.PlaceWalls(WallTier.Wood, new List<(int, int)> { (61, 65), (61, 67), (61, 69) }); _w.Builder.Close(); Events(); } if (part != "kamp") yield return FightPart(); }
            if (part == "") { yield return PerfTest(); SoundReport(); } else Debug.Log("Otomatik deneme bitti: " + part); Application.Quit();
        }

        private IEnumerator DayPart()
        {
            yield return Shot("gunduz"); Buttons("oyun"); yield return MenuTest(); yield return SwipeTest(); yield return DepleteTest();
            _selected = 1; _w.AssignGather(1, Nearest(NodeKind.Tree).Id); yield return Until(() => _w.Heroes[0].State == HeroState.Gathering && _w.Heroes[0].Cargo > 2); Rig.Zoom(0.5f); Rig.Focus(WorldView.V(_w.Heroes[0].Pos)); yield return new WaitForSecondsRealtime(1f); Check("Çanta barı", _hud.BarsShown(1) == (true, false), _hud.BarsShown(1).ToString()); yield return Shot("agac"); _w.Heroes[0].Hp = 55; yield return new WaitForSecondsRealtime(0.2f); Check("Can barı", _hud.BarsShown(1) == (true, true), _hud.BarsShown(1).ToString()); yield return Shot("barlar"); _w.Heroes[0].Hp = _w.Heroes[0].MaxHp;
            Rig.Zoom(2f); yield return Until(() => _w.Heroes[0].State == HeroState.Unloading, 10f); Rig.Zoom(0.3f); Rig.Focus(WorldView.V(_w.CampCenter)); yield return new WaitForSecondsRealtime(0.45f); yield return Shot("kapi"); yield return Until(() => _w.Storage[ResourceKind.Wood] >= 10); yield return new WaitForSecondsRealtime(0.1f); Check("Boş çantada bar yok", _w.Heroes[0].Cargo == 0 && _hud.BarsShown(1) == (false, false), _hud.BarsShown(1).ToString()); Rig.Zoom(2f); _w.SkipToDusk(); Rig.Focus(WorldView.V(_w.CampCenter)); yield return Until(() => _w.Cycle.Elapsed > 14 && _w.Cycle.Phase == Phase.Dusk); yield return Shot("alacakaranlik");
            yield return Until(() => _w.Heroes[0].State == HeroState.OnGuard && Vec2.Distance(_w.Heroes[0].Pos, _w.Heroes[0].Post) < 0.1f); yield return Until(() => _w.NightKills >= 3); yield return Shot("gece1"); yield return Until(() => _w.NightClear, 10f); yield return new WaitForSecondsRealtime(0.3f); yield return Shot("gece-bitti"); Check("Gece sesleri", _sound.Loops.night > 0.1f && _sound.Loops.fire > 0.05f, _sound.Loops.ToString()); Check("Gece saati", _w.ClockMinutes < 360, _w.ClockMinutes / 60 + ":" + _w.ClockMinutes % 60); SkipNight(); yield return Until(() => _w.Cycle.Phase == Phase.Dawn); yield return new WaitForSecondsRealtime(0.5f); yield return Shot("safak");
        }
        private IEnumerator SecondHero()
        {
            _hud.CloseWindow(); if (_w.Cycle.Phase == Phase.Dawn) _w.StartDay(); _w.Level.Add(100); _w.Storage.Capacity = 9999; _w.Refund(new Cost(900, 300, 100, 60)); var n = _w.Survivors[0]; _w.AssignExplore(1, n.Pos); yield return Until(() => _w.Heroes.Count > 1); Rig.Focus(WorldView.V(n.Pos)); yield return new WaitForSecondsRealtime(0.8f); yield return Shot("mahsur"); yield return Until(() => _w.Heroes.TrueForAll(h => h.State == HeroState.Home)); Rig.Focus(WorldView.V(_w.CampCenter));
        }
        private IEnumerator CampPart()
        {
            yield return Until(() => _w.Heroes.TrueForAll(h => h.State == HeroState.Home)); Rig.Focus(WorldView.V(_w.CampCenter)); Rig.Zoom(0.3f); _selected = 1; for (int i = 0; i < 3; i++) { _w.Tools.Tools.Add(new Tool { Kind = ToolKind.Axe, Tier = i + 1 }); _w.Tools.Tools.Add(new Tool { Kind = ToolKind.Pickaxe, Tier = i + 1 }); } yield return new WaitForSecondsRealtime(2f); yield return Shot("kamp-ici"); Rig.Zoom(2f); yield return PostTest(); ToggleBuild(); yield return new WaitForSecondsRealtime(1.2f); yield return BuildSwipeTest(); yield return PanelTest(); Debug.Log("Üretim: " + _w.Tools.Craft(ToolKind.Axe, 1));
            PickBuild(BuildItem.Wall(WallTier.Wood)); _build.DragStart(At(62, 48)); for (int k = 0; k <= 24; k++) { _build.Drag(At(62, 48 + k)); yield return null; } for (int k = 0; k <= 24; k++) { _build.Drag(At(62 - k, 72)); yield return null; } _build.DragEnd(); yield return Shot("insa"); Buttons("inşa");
            var ring = new List<(int, int)>(); for (int x = 37; x <= 59; x += 2) ring.Add((x, 47)); for (int y = 49; y <= 69; y += 2) ring.Add((37, y)); Debug.Log("Kalan sur: " + _w.Builder.PlaceWalls(WallTier.Stone, ring)); Events(); yield return new WaitForSecondsRealtime(0.2f); var gateAt = _w.Grid.At(61, 59) is int g && g > 0 ? _w.Grid.Find(g) : null; if (gateAt != null) { yield return DragOut("Kapı", (gateAt.X, gateAt.Y), "kapi-birakma"); Check("Sura kapı bırakma", gateAt.Gate, _build.Message); } yield return Shot("surlu"); ToggleBuild();
            _w.Storage.Capacity = 250; _w.Refund(new Cost(400, 300, 200, 0)); Rig.Zoom(0.62f); yield return new WaitForSecondsRealtime(1.2f); yield return Shot("yapilar"); Structure bench = null; foreach (var x in _w.Grid.Structures) if (x.Kind == StructureKind.ToolBench) bench = x; _selected = 0; OnTap(At(bench.Center.X, bench.Center.Y)); yield return new WaitForSecondsRealtime(0.2f); Check("Tezgâha dokunma", _hud.WindowOpen, "alet penceresi"); yield return Shot("alet-tezgahi"); Buttons("alet tezgâhı"); foreach (var x in _w.Grid.Structures) if (x.Kind == StructureKind.StoneStore) bench = x; _hud.OpenStructure(bench); yield return new WaitForSecondsRealtime(0.2f); yield return Shot("depo-penceresi"); _hud.CloseWindow(); Rig.Zoom(1 / 0.62f); _w.Storage.Capacity = 9999;
        }
        private IEnumerator FightPart()
        {
            _w.Wallet.AddGold(200); yield return ShopTest(); _hud.OpenHeroes(1); UpgradeHero(1, HeroUpgrade.Bag); UpgradeHero(1, HeroUpgrade.Damage); _hud.RefreshWindow(); yield return Shot("karakterler"); Buttons("karakterler"); GiveItem(1, ItemKind.Rifle); Check("Tüfek verme", _w.Heroes[0].Item == ItemKind.Rifle, _w.Weapon(_w.Heroes[0]).Range + " m"); _hud.RefreshWindow(); yield return Shot("tufekli"); _hud.CloseWindow(); Rig.Zoom(0.3f); yield return new WaitForSecondsRealtime(1f); yield return Shot("tufek-elde"); Rig.Zoom(2f); _hud.OpenCamp(); yield return new WaitForSecondsRealtime(0.2f); yield return Shot("kamp"); Buttons("kamp"); Structure wall = null; foreach (var x in _w.Grid.Structures) if (x.Kind == StructureKind.Wall) wall = x; wall.Hp *= 0.5f; _hud.OpenStructure(wall); yield return new WaitForSecondsRealtime(0.2f); yield return Shot("sur"); Buttons("sur"); _hud.CloseWindow(); _w.Cycle.Night = 15; _w.SkipToDusk(); Rig.Zoom(1.3f); yield return Until(() => _w.Zombies.Count > 40); yield return new WaitForSecondsRealtime(4f); yield return Shot("kan-ayi"); yield return WeaponTest();
            yield return SoundTest();
        }
#endif
    }
}

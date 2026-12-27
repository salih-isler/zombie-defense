using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using ZombieDefense.Sim;
using ZombieDefense.UI;
using ZombieDefense.View;

namespace ZombieDefense.App
{
    /// <summary>Yalnız bilgisayarda: "-otomatik klasör" ile oyunu kendi oynar, ekran görüntüsü alıp kapanır.</summary>
    public sealed partial class GameRunner
    {
        private bool StartAutopilot()
        {
#if UNITY_STANDALONE
            var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, "-otomatik");
            if (i >= 0 && i + 1 < args.Length) { _autopilot = true; Application.runInBackground = true; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; Directory.CreateDirectory(args[i + 1]); Use(new World(_config, 5)); StartCoroutine(Autopilot(args[i + 1])); return true; }
#endif
            return false;
        }

#if UNITY_STANDALONE
        private string _shotDir; private int _shotNo;
        private IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(_shotDir, $"{++_shotNo:00}-{name}.png")); yield return null; yield return null; }
        private IEnumerator Until(Func<bool> done, float speed = 6f) { Time.timeScale = speed; float limit = Time.realtimeSinceStartup + 40f; while (!done() && Time.realtimeSinceStartup < limit) yield return null; if (!done()) Debug.LogError("Otomatik deneme: beklenen duruma gelinmedi"); Time.timeScale = 1; }
        private ResourceNode Nearest(NodeKind k) => _w.Resources.NearestAvailable(k, _w.HouseCenter);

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
            InputSystem.RemoveDevice(ts); Rig.Focus(WorldView.V(_w.HouseCenter));
        }

        private static void Check(string name, bool ok, string detail) { if (ok) Debug.Log($"{name} tamam: {detail}"); else Debug.LogError($"{name} çalışmıyor: {detail}"); }

        private static void Finger(Touchscreen ts, int id, int k, int last, Vector2 at) => InputSystem.QueueStateEvent(ts, new TouchState { touchId = id, phase = k == 0 ? UnityEngine.InputSystem.TouchPhase.Began : k == last ? UnityEngine.InputSystem.TouchPhase.Ended : UnityEngine.InputSystem.TouchPhase.Moved, position = at });

        /// <summary>İki parmağı orta nokta ve aralık (ekran yüksekliğinin payı) değişerek yürütür.</summary>
        private IEnumerator TwoFingers(Touchscreen ts, int id, Vector2 middle, Vector2 move, float gapFrom, float gapTo)
        {
            for (int k = 0; k <= 21; k++) { float t = Mathf.Min(k, 20) / 20f; var half = Vector2.up * Mathf.Lerp(gapFrom, gapTo, t) * Screen.height; var m = middle + move * t; Finger(ts, id, k, 21, m - half); Finger(ts, id + 1, k, 21, m + half); yield return null; }
            yield return new WaitForSecondsRealtime(0.8f);
        }

        /// <summary>İnşa modunda tek parmak sur çizer ve harita durur; iki parmak haritayı kaydırır, çizim bozulmaz.</summary>
        private IEnumerator BuildSwipeTest()
        {
            var ts = InputSystem.AddDevice<Touchscreen>(); var c = new Vector2(Screen.width, Screen.height) * 0.5f; float x = Rig.FocusPoint.x; PickBuild(WallTier.Wood);
            for (int k = 0; k <= 21; k++) { Finger(ts, 40, k, 21, c + Vector2.right * (Screen.width * (0.15f + 0.008f * Mathf.Min(k, 20)))); yield return null; }
            yield return null; Check("Parmakla sur çizme", _build.CanConfirm && Mathf.Abs(Rig.FocusPoint.x - x) < 0.1f, _build.Message); string plan = _build.Message;
            yield return TwoFingers(ts, 50, c, Vector2.left * Screen.width * 0.2f, 0.1f, 0.1f); Check("Sur çizerken kaydırma", Rig.FocusPoint.x - x > 2f && _build.Message == plan, $"{Rig.FocusPoint.x - x:0.0} m");
            InputSystem.RemoveDevice(ts); CancelBuild(); Rig.Focus(WorldView.V(_w.HouseCenter)); PickBuild(WallTier.Wood); yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>Ağaç devrilip, çalı ve kaya küçülerek kaybolur; yenilenince geri büyür.</summary>
        private IEnumerator DepleteTest()
        {
            var tree = Nearest(NodeKind.Tree); var bush = Nearest(NodeKind.Bush); var rock = Nearest(NodeKind.Rock); int t = tree.Amount, b = bush.Amount, r = rock.Amount; rock.Amount = r / 2; bush.Amount = b / 2; _w.Fog.Reveal(rock.Pos, 12); Rig.Focus(WorldView.V(rock.Pos)); yield return new WaitForSecondsRealtime(0.8f);
            float half = _view.NodeSize(rock.Id); Check("Yarısı alınan kaya", half > 0.5f && half < 0.9f, half.ToString("0.00")); yield return Shot("yarim-kaya"); Rig.Focus(WorldView.V(tree.Pos)); tree.Amount = bush.Amount = rock.Amount = 0; yield return new WaitForSecondsRealtime(1f); yield return Shot("devrilen-agac");
            yield return new WaitForSecondsRealtime(2f); float left = _view.NodeSize(tree.Id) + _view.NodeSize(bush.Id) + _view.NodeSize(rock.Id); Check("Tükenenler kayboldu", left == 0, left.ToString("0.00")); yield return Shot("kaybolan-agac");
            tree.Amount = t; bush.Amount = b; rock.Amount = r; yield return new WaitForSecondsRealtime(1.2f); Check("Yenilenenler geri geldi", _view.NodeSize(tree.Id) == 1 && _view.NodeSize(rock.Id) == 1, _view.NodeSize(tree.Id).ToString("0.00")); Rig.Focus(WorldView.V(_w.HouseCenter));
        }

        private void Buttons(string where) { var (size, outside) = _hud.ButtonCheck(); Check("Düğme boyu, " + where, size >= Hud.Touch - 1.5f /* piksele yuvarlanır */ && outside == "", $"en küçük {size:0} birim {outside}"); }

        /// <summary>Menü oyunu durdurur, zorluk yeni oyuna geçer. Gerçek kayda dokunmaz.</summary>
        private IEnumerator MenuTest()
        {
            ShowMenu(true); float at = _w.Cycle.Elapsed; yield return new WaitForSecondsRealtime(0.5f); Check("Menüde oyun durur", _w.Cycle.Elapsed == at, at.ToString("0.0")); yield return Shot("menu"); Buttons("menü"); _hud.OpenNewGame("1. gün"); yield return new WaitForSecondsRealtime(0.2f); yield return Shot("yeni-oyun"); Buttons("yeni oyun");
            _hud.OpenSettings("1. gün"); Toggle(Setting.Shake); Rig.Shake(1f); bool off = Rig.ShakeLeft == 0; Toggle(Setting.Shake); Rig.Shake(1f); bool on = Rig.ShakeLeft == 1; yield return new WaitForSecondsRealtime(1.2f); Check("Sarsıntı ayarı", off && on && Rig.ShakeLeft == 0, $"{off} {on} {Rig.ShakeLeft}"); yield return Shot("ayarlar"); Buttons("ayarlar");
            _hud.CloseMenu(); NewGame(Difficulty.Easy); yield return new WaitForSecondsRealtime(0.3f); Check("Kolay oyun", _w.Difficulty == Difficulty.Easy && _w.Storage[ResourceKind.Wood] == 40 && _w.Cycle.Elapsed > 0, _w.Storage[ResourceKind.Wood] + " odun"); Use(new World(_config, 5)); yield return new WaitForSecondsRealtime(0.3f);
        }

        private IEnumerator Autopilot(string dir)
        {
            _shotDir = dir; yield return new WaitForSecondsRealtime(1.5f); yield return Shot("gunduz"); Buttons("oyun"); yield return MenuTest(); yield return SwipeTest(); yield return DepleteTest();
            _selected = 1; _w.AssignGather(1, Nearest(NodeKind.Tree).Id); yield return Until(() => _w.Heroes[0].State == HeroState.Gathering && _w.Heroes[0].Cargo > 2); Rig.Zoom(0.5f); Rig.Focus(WorldView.V(_w.Heroes[0].Pos)); yield return new WaitForSecondsRealtime(1f); Check("Çanta barı", _hud.BarsShown(1) == (true, false), _hud.BarsShown(1).ToString()); yield return Shot("agac"); _w.Heroes[0].Hp = 55; yield return new WaitForSecondsRealtime(0.2f); Check("Can barı", _hud.BarsShown(1) == (true, true), _hud.BarsShown(1).ToString()); yield return Shot("barlar"); _w.Heroes[0].Hp = _w.Heroes[0].MaxHp;
            Rig.Zoom(2f); yield return Until(() => _w.Heroes[0].State == HeroState.Unloading, 10f); Rig.Zoom(0.3f); Rig.Focus(WorldView.V(_w.HouseCenter)); yield return new WaitForSecondsRealtime(0.45f); yield return Shot("kapi"); yield return Until(() => _w.Storage[ResourceKind.Wood] >= 10); yield return new WaitForSecondsRealtime(0.1f); Check("Boş çantada bar yok", _w.Heroes[0].Cargo == 0 && _hud.BarsShown(1) == (false, false), _hud.BarsShown(1).ToString()); Rig.Zoom(2f); _w.SkipToDusk(); Rig.Focus(WorldView.V(_w.HouseCenter)); yield return Until(() => _w.Cycle.Elapsed > 14 && _w.Cycle.Phase == Phase.Dusk); yield return Shot("alacakaranlik");
            yield return Until(() => _w.NightKills >= 3); yield return Shot("gece1"); yield return Until(() => _w.NightClear, 10f); yield return new WaitForSecondsRealtime(0.3f); yield return Shot("gece-bitti"); Check("Gece saati", _w.ClockMinutes < 360, _w.ClockMinutes / 60 + ":" + _w.ClockMinutes % 60); SkipNight(); yield return Until(() => _w.Cycle.Phase == Phase.Dawn); yield return new WaitForSecondsRealtime(0.5f); yield return Shot("safak");
            _hud.CloseWindow(); _w.StartDay(); _w.Level.Add(100); _w.Storage.Capacity = 9999; _w.Refund(new Cost(900, 300, 100, 60)); var n = _w.Survivors[0]; _w.AssignExplore(1, n.Pos); yield return Until(() => _w.Heroes.Count > 1); Rig.Focus(WorldView.V(n.Pos)); yield return new WaitForSecondsRealtime(0.8f); yield return Shot("mahsur");
            yield return Until(() => _w.Heroes.TrueForAll(h => h.State == HeroState.Home)); Rig.Focus(WorldView.V(_w.HouseCenter)); Rig.Zoom(0.3f); _selected = 1; for (int i = 0; i < 3; i++) { _w.Tools.Tools.Add(new Tool { Kind = ToolKind.Axe, Tier = i + 1 }); _w.Tools.Tools.Add(new Tool { Kind = ToolKind.Pickaxe, Tier = i + 1 }); } Debug.Log("Üretim: " + _w.Tools.Craft(ToolKind.Axe, 1)); yield return new WaitForSecondsRealtime(2.5f); yield return Shot("ev-ici"); Rig.Zoom(2f); ToggleBuild(); PickBuild(WallTier.Wood); yield return new WaitForSecondsRealtime(1.2f); yield return BuildSwipeTest();
            var c = Rig.Camera; Vector2 at(float x, float y) => c.WorldToScreenPoint(new Vector3(x, 0, y)); _build.DragStart(at(62, 48)); for (int k = 0; k <= 24; k++) { _build.Drag(at(62, 48 + k)); yield return null; } for (int k = 0; k <= 24; k++) { _build.Drag(at(62 - k, 72)); yield return null; } _build.DragEnd(); yield return Shot("insa"); Buttons("inşa"); ConfirmBuild();
            var ring = new List<(int, int)>(); for (int x = 37; x <= 59; x += 2) ring.Add((x, 47)); for (int y = 49; y <= 69; y += 2) ring.Add((37, y)); Debug.Log("Kalan sur: " + _w.Builder.PlaceWalls(WallTier.Stone, ring)); int gate = _w.Grid.At(61, 59); if (gate > 0) _w.Builder.ToggleGate(gate); Events(); yield return Shot("surlu"); ToggleBuild();
            _w.Wallet.AddGold(200); _hud.OpenHeroes(1); UpgradeHero(1, HeroUpgrade.Bag); UpgradeHero(1, HeroUpgrade.Damage); CraftItem(ItemKind.Rifle); _hud.RefreshWindow(); yield return Shot("karakterler"); Buttons("karakterler"); GiveItem(1, ItemKind.Rifle); Check("Tüfek verme", _w.Heroes[0].Item == ItemKind.Rifle, _w.Weapon(_w.Heroes[0]).Range + " m"); _hud.RefreshWindow(); yield return Shot("tufekli"); _hud.CloseWindow(); Rig.Zoom(0.3f); yield return new WaitForSecondsRealtime(1f); yield return Shot("tufek-elde"); Rig.Zoom(2f); _hud.OpenHouse(); yield return Shot("ev"); _hud.CloseWindow(); _w.Cycle.Night = 15; _w.SkipToDusk(); Rig.Zoom(1.3f); yield return Until(() => _w.Zombies.Count > 40); yield return new WaitForSecondsRealtime(4f); yield return Shot("kan-ayi");
            ToggleStress(); yield return Until(() => _w.Cycle.Phase == Phase.Night); yield return new WaitForSecondsRealtime(12f); yield return Shot("olcum"); Debug.Log("Otomatik deneme bitti: " + _perfText); Application.Quit();
        }
#endif
    }
}

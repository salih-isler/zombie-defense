using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ZombieDefense.Sim;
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
            if (i >= 0 && i + 1 < args.Length) { _autopilot = true; Directory.CreateDirectory(args[i + 1]); Use(new World(_config, 5)); StartCoroutine(Autopilot(args[i + 1])); return true; }
#endif
            return false;
        }

#if UNITY_STANDALONE
        private string _shotDir; private int _shotNo;
        private IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(_shotDir, $"{++_shotNo:00}-{name}.png")); yield return null; yield return null; }
        private IEnumerator Until(Func<bool> done, float speed = 6f) { Time.timeScale = speed; float limit = Time.realtimeSinceStartup + 40f; while (!done() && Time.realtimeSinceStartup < limit) yield return null; if (!done()) Debug.LogError("Otomatik deneme: beklenen duruma gelinmedi"); Time.timeScale = 1; }
        private ResourceNode Nearest(NodeKind k) => _w.Resources.NearestAvailable(k, _w.HouseCenter);

        private IEnumerator Autopilot(string dir)
        {
            _shotDir = dir; yield return new WaitForSecondsRealtime(1.5f); yield return Shot("gunduz");
            _selected = 1; _w.AssignGather(1, Nearest(NodeKind.Tree).Id); yield return Until(() => _w.Heroes[0].State == HeroState.Gathering && _w.Heroes[0].Cargo > 2); Rig.Zoom(0.5f); Rig.Focus(WorldView.V(_w.Heroes[0].Pos)); yield return new WaitForSecondsRealtime(1f); yield return Shot("agac");
            Rig.Zoom(2f); yield return Until(() => _w.Heroes[0].State == HeroState.Unloading, 10f); Rig.Zoom(0.3f); Rig.Focus(WorldView.V(_w.HouseCenter)); yield return new WaitForSecondsRealtime(0.45f); yield return Shot("kapi"); yield return Until(() => _w.Storage[ResourceKind.Wood] >= 10); Rig.Zoom(2f); _w.SkipToDusk(); Rig.Focus(WorldView.V(_w.HouseCenter)); yield return Until(() => _w.Cycle.Elapsed > 14 && _w.Cycle.Phase == Phase.Dusk); yield return Shot("alacakaranlik");
            yield return Until(() => _w.NightKills >= 3); yield return Shot("gece1"); yield return Until(() => _w.Cycle.Phase == Phase.Dawn); yield return new WaitForSecondsRealtime(0.5f); yield return Shot("safak");
            _hud.CloseWindow(); _w.StartDay(); _w.Level.Add(100); _w.Storage.Capacity = 9999; _w.Refund(new Cost(900, 300, 100, 60)); var n = _w.Survivors[0]; _w.AssignExplore(1, n.Pos); yield return Until(() => _w.Heroes.Count > 1); Rig.Focus(WorldView.V(n.Pos)); yield return new WaitForSecondsRealtime(0.8f); yield return Shot("mahsur");
            yield return Until(() => _w.Heroes.TrueForAll(h => h.State == HeroState.Home)); Rig.Focus(WorldView.V(_w.HouseCenter)); Rig.Zoom(0.3f); _selected = 1; yield return new WaitForSecondsRealtime(2.5f); yield return Shot("ev-ici"); Rig.Zoom(2f); ToggleBuild(); PickBuild(WallTier.Wood); yield return new WaitForSecondsRealtime(1.2f);
            var c = Rig.Camera; Vector2 at(float x, float y) => c.WorldToScreenPoint(new Vector3(x, 0, y)); _build.DragStart(at(62, 48)); for (int k = 0; k <= 24; k++) { _build.Drag(at(62, 48 + k)); yield return null; } for (int k = 0; k <= 24; k++) { _build.Drag(at(62 - k, 72)); yield return null; } _build.DragEnd(); yield return Shot("insa"); ConfirmBuild();
            var ring = new List<(int, int)>(); for (int x = 37; x <= 59; x += 2) ring.Add((x, 47)); for (int y = 49; y <= 69; y += 2) ring.Add((37, y)); Debug.Log("Kalan sur: " + _w.Builder.PlaceWalls(WallTier.Stone, ring)); int gate = _w.Grid.At(61, 59); if (gate > 0) _w.Builder.ToggleGate(gate); Events(); yield return Shot("surlu"); ToggleBuild();
            _hud.OpenHero(_w.Heroes[0]); yield return Shot("kahraman"); _hud.OpenHouse(); yield return Shot("ev"); _hud.CloseWindow(); _w.Cycle.Night = 15; _w.SkipToDusk(); Rig.Zoom(1.3f); yield return Until(() => _w.Zombies.Count > 120); yield return new WaitForSecondsRealtime(4f); yield return Shot("kan-ayi");
            ToggleStress(); yield return Until(() => _w.Cycle.Phase == Phase.Night); yield return new WaitForSecondsRealtime(12f); yield return Shot("olcum"); Debug.Log("Otomatik deneme bitti: " + _perfText); Application.Quit();
        }
#endif
    }
}

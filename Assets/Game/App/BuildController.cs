using System.Collections.Generic;
using UnityEngine;
using ZombieDefense.Sim;
using ZombieDefense.View;

namespace ZombieDefense.App
{
    /// <summary>İnşa modu: parmakla sur dizme, hayalet, taşıma, menzil halkası.</summary>
    public sealed class BuildController
    {
        private readonly World _w; private readonly CameraRig _cam; private readonly Transform _root; private readonly Material _ok, _bad, _area;
        private readonly List<Transform> _ghosts = new List<Transform>(); private readonly List<Vec2> _path = new List<Vec2>(); private readonly List<(int x, int y)> _plan = new List<(int, int)>(), _corner = new List<(int, int)>();
        private WallTier? _tier; private int _moving; private bool _drawing;
        public string Message = "";
        public bool CanConfirm => _plan.Count > 0; public bool Placing => _tier.HasValue || _moving != 0;

        public BuildController(World w, CameraRig cam, GameAssets a, Transform parent)
        {
            _w = w; _cam = cam; _root = new GameObject("İnşa").transform; _root.SetParent(parent); _ok = new Material(a.Overlay); _ok.SetColor("_BaseColor", new Color(0.3f, 0.95f, 0.4f, 0.5f)); _bad = new Material(a.Overlay); _bad.SetColor("_BaseColor", new Color(1f, 0.25f, 0.2f, 0.55f)); _area = new Material(a.Overlay); _area.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.09f));
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(_root); g.transform.position = WorldView.V(w.HouseCenter, 0.05f); float r = w.Builder.Radius * 2; g.transform.localScale = new Vector3(r, 0.01f, r); g.GetComponent<Renderer>().sharedMaterial = _area; _cam.TopView = true; Idle();
        }
        public void Dispose() { _cam.TopView = false; Object.Destroy(_root.gameObject); Object.Destroy(_ok); Object.Destroy(_bad); Object.Destroy(_area); }

        private void Idle() => Message = "Sur türünü seç, sonra parmağını sürükle. Kurulu parçaya dokunursan menüsü açılır.";
        public void Pick(WallTier t) { Cancel(); _tier = t; Message = "Surun geçeceği yolu parmağınla çiz."; }
        public void StartMove(int id) { Cancel(); _moving = id; Message = "Yeni yerine dokun."; }
        public void Cancel() { _tier = null; _moving = 0; _drawing = false; _path.Clear(); _plan.Clear(); Ghosts(null); Idle(); }

        public void DragStart(Vector2 s) { if (_tier.HasValue && _cam.Ground(s, out var p)) { _drawing = true; _path.Clear(); _path.Add(new Vec2(p.x, p.z)); Preview(); } }
        /// <summary>true: sürükleme sur çizimine gitti, kamera kaymasın.</summary>
        public bool Drag(Vector2 s)
        {
            if (!_drawing || !_cam.Ground(s, out var g)) return _drawing; var p = new Vec2(g.x, g.z);
            // Son iki nokta aynı eksendeyse uzat, parmak yan eksene döndüyse köşe ekle.
            if (_path.Count == 1) _path.Add(p); var a = _path[_path.Count - 2]; bool horizontal = Mathf.Abs(_path[_path.Count - 1].X - a.X) >= Mathf.Abs(_path[_path.Count - 1].Y - a.Y); var end = horizontal ? new Vec2(p.X, a.Y) : new Vec2(a.X, p.Y); float side = horizontal ? Mathf.Abs(p.Y - a.Y) : Mathf.Abs(p.X - a.X);
            _path[_path.Count - 1] = end; if (side > 2.5f && Vec2.Distance(a, end) > 1.5f) _path.Add(p); Preview(); return true;
        }
        public void DragEnd() => _drawing = false;

        public void Tap(Vector2 s, System.Action<Structure> open)
        {
            if (!_cam.Ground(s, out var g)) return; var p = new Vec2(g.x, g.z);
            if (_moving != 0) { var r = _w.Builder.Move(_moving, (int)p.X - 1, (int)p.Y - 1); if (r == BuildResult.Ok) Cancel(); else Message = Explain(r); return; }
            int id = _w.Grid.At(p); if (id > 0) { open(_w.Grid.Find(id)); return; }
            if (_tier.HasValue) { _path.Clear(); _path.Add(p); Preview(); }
        }

        private void Preview()
        {
            _w.Builder.PlanWalls(_path, _plan); var cost = _w.Builder.WallCost(_tier.Value, _plan.Count); bool pay = _w.CanPay(cost); Ghosts(pay ? _ok : _bad);
            Message = $"{_plan.Count} parça: {(cost.Wood > 0 ? cost.Wood + " odun " : "")}{(cost.Stone > 0 ? cost.Stone + " taş " : "")}{(cost.Iron > 0 ? cost.Iron + " demir" : "")}{(pay ? "" : "  (yetmiyor)")}";
        }

        private void Ghosts(Material m)
        {
            while (_ghosts.Count < _plan.Count) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(_root); g.transform.localScale = new Vector3(1.9f, 1.7f, 1.9f); _ghosts.Add(g.transform); }
            for (int i = 0; i < _ghosts.Count; i++) { bool on = i < _plan.Count && m != null; _ghosts[i].gameObject.SetActive(on); if (!on) continue; _ghosts[i].position = new Vector3(_plan[i].x + 1, 0.85f, _plan[i].y + 1); _ghosts[i].GetComponent<Renderer>().sharedMaterial = m; }
        }

        public BuildResult Confirm()
        {
            if (!_tier.HasValue) return BuildResult.Invalid; var r = _w.Builder.PlaceWalls(_tier.Value, _plan); if (r == BuildResult.Ok) { _path.Clear(); _plan.Clear(); Ghosts(null); Message = _w.Builder.HouseSealed() ? "Uyarı: kapı yok, adamların çıkamaz. Bir sura dokunup kapıya çevir." : "Kuruldu. Devam edebilirsin."; } else Message = Explain(r); return r;
        }

        public static string Explain(BuildResult r)
        {
            switch (r) { case BuildResult.Locked: return "Sur 3. oyuncu seviyesinde açılır."; case BuildResult.OutOfRange: return "İnşa alanının dışında."; case BuildResult.Blocked: return "Burası dolu."; case BuildResult.TooCloseToTower: return "Kuleler arasında 1 metre boşluk olmalı."; case BuildResult.LimitReached: return "Sınıra ulaştın."; case BuildResult.NotEnough: return "Malzeme yetmiyor."; case BuildResult.NotNow: return "Şimdi inşa edilemez."; case BuildResult.Ok: return ""; default: return "Yapılamadı."; }
        }
    }
}

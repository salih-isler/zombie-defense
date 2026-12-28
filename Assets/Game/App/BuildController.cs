using System.Collections.Generic;
using UnityEngine;
using ZombieDefense.Sim;
using ZombieDefense.View;

namespace ZombieDefense.App
{
    /// <summary>
    /// İnşa modu. Panelden tutulan yapı parmağı izler, bırakınca kurulur. Panelde sur seçiliyken parmakla yol çizilir.
    /// Kurulu yapı tutulup sürüklenirse taşınır.
    /// </summary>
    public sealed class BuildController
    {
        private readonly World _w; private readonly CameraRig _cam; private readonly WorldView _view; private readonly Transform _root; private readonly Material _ok, _bad, _area; private readonly Mesh _grid;
        private readonly List<Transform> _ghosts = new List<Transform>(); private readonly List<Vec2> _path = new List<Vec2>(); private readonly List<(int x, int y)> _plan = new List<(int, int)>();
        private BuildItem? _pick, _model; private Transform _preview; private readonly Transform _foot; private int _moving; private bool _drawing, _dragMove; private (int x, int y) _spot; private BuildResult _can = BuildResult.Invalid;
        public string Message = "";
        /// <summary>Haritada çizim ya da taşıma sürüyor.</summary>
        public bool Busy => _drawing || _dragMove;
        /// <summary>Son hamleden sonra çağrılır: ses, titreşim ve görüntü yenilenir.</summary>
        public System.Action<BuildResult, Vec2> Placed = (_, _) => { };

        public BuildController(World w, CameraRig cam, GameAssets a, WorldView view, Transform parent)
        {
            _w = w; _cam = cam; _view = view; _root = new GameObject("İnşa").transform; _root.SetParent(parent); Material tint(float r, float g, float b, float al) { var m = new Material(a.Overlay); m.SetColor("_BaseColor", new Color(r, g, b, al)); return m; }
            _ok = tint(0.3f, 0.95f, 0.4f, 0.5f); _bad = tint(1f, 0.25f, 0.2f, 0.55f); _area = tint(1f, 1f, 1f, 0.16f); _grid = MeshFactory.Grid(w.Builder.Radius);
            var g = new GameObject("kareler", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(_root); g.transform.position = WorldView.V(w.CampCenter, 0.07f); g.GetComponent<MeshFilter>().sharedMesh = _grid; g.GetComponent<MeshRenderer>().sharedMaterial = _area;
            _foot = Cube(new Vector3(2.9f, 0.04f, 2.9f)); _foot.gameObject.SetActive(false); _cam.TopView = true; Idle();
        }
        public void Dispose() { _cam.TopView = false; Object.Destroy(_root.gameObject); Object.Destroy(_ok); Object.Destroy(_bad); Object.Destroy(_area); Object.Destroy(_grid); }
        private Transform Cube(Vector3 size) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(_root); g.transform.localScale = size; return g.transform; }

        private void Idle() => Message = _pick.HasValue ? "Tutup haritaya bırak ya da parmağınla yol çiz." : "Sağdan bir yapı tutup haritaya bırak.";
        /// <summary>Panelde seçilen satır; yalnız sur seçiliyken haritaya çizilir.</summary>
        public void Pick(BuildItem? item) { Cancel(); _pick = item.HasValue && item.Value.Line && _w.Builder.Unlocked(item.Value) ? item : null; Idle(); }
        public void StartMove(int id) { Cancel(); _moving = id; Message = "Yeni yerine dokun."; }
        public void Cancel() { _moving = 0; _drawing = _dragMove = false; _path.Clear(); _plan.Clear(); Ghosts(null); Hide(); Idle(); }

        // ---- Panelden sürükleme ----

        /// <summary>Tutulan yapı parmağın altında gezer. over: parmak hâlâ panelin üstünde.</summary>
        public void Carry(BuildItem item, Vector2 screen, bool over)
        {
            if (over || !_cam.Ground(screen, out var g)) { Hide(); _can = BuildResult.Invalid; Idle(); return; }
            _spot = _w.Builder.Snap(item, new Vec2(g.x, g.z)); _can = _w.Builder.Check(item, _spot.x, _spot.y); ShowModel(item); Message = _can == BuildResult.Ok ? (item.Gate && _w.Builder.GateSpot(_spot.x, _spot.y) != null ? "Bırakınca bu sur kapı olur." : "Bırakınca buraya kurulur.") : Explain(_can, item);
        }
        /// <summary>Parmak kalktı: uygunsa kurar.</summary>
        public BuildResult Drop(BuildItem item, bool over)
        {
            bool shown = _preview != null && _preview.gameObject.activeSelf; Hide(); if (over || !shown) { Idle(); return BuildResult.Invalid; }
            var r = _can == BuildResult.Ok ? _w.Builder.Place(item, _spot.x, _spot.y) : _can; Message = r == BuildResult.Ok ? After() : Explain(r, item); Placed(r, new Vec2(_spot.x + 1, _spot.y + 1)); return r;
        }
        private string After() => _w.Builder.CampSealed() ? "Uyarı: kapı yok, adamların çıkamaz. Surun üstüne bir kapı bırak." : "Kuruldu.";

        private void ShowModel(BuildItem item)
        {
            if (_preview == null || !_model.HasValue || !_model.Value.Equals(item)) { if (_preview != null) Object.Destroy(_preview.gameObject); _preview = _view.Preview(item.Kind, item.Tier, item.Gate, _root); _model = item; }
            _preview.gameObject.SetActive(true); _preview.position = new Vector3(_spot.x + 1, 0.3f, _spot.y + 1); _foot.gameObject.SetActive(true); _foot.position = new Vector3(_spot.x + 1, 0.1f, _spot.y + 1); _foot.GetComponent<Renderer>().sharedMaterial = _can == BuildResult.Ok ? _ok : _bad;
        }
        private void Hide() { if (_preview != null) _preview.gameObject.SetActive(false); _foot.gameObject.SetActive(false); }

        // ---- Haritada sürükleme ----

        public void DragStart(Vector2 s)
        {
            if (!_cam.Ground(s, out var g)) return; var p = new Vec2(g.x, g.z);
            if (_pick.HasValue) { _drawing = true; _path.Clear(); _path.Add(p); Preview(); return; }
            int id = _w.Grid.At(p); if (id > 0) { _moving = id; _dragMove = true; _can = BuildResult.Invalid; }
        }
        /// <summary>true: sürükleme inşaya gitti, kamera kaymasın.</summary>
        public bool Drag(Vector2 s)
        {
            if (!_drawing && !_dragMove) return false; if (!_cam.Ground(s, out var g)) return true; var p = new Vec2(g.x, g.z);
            if (_dragMove)
            {
                var x = _w.Grid.Find(_moving); if (x == null) return true; var item = x.Kind != StructureKind.Wall ? BuildItem.Of(x.Kind) : x.Gate ? BuildItem.GateItem : BuildItem.Wall(x.Tier);
                _spot = _w.Builder.Snap(item.Gate ? BuildItem.Wall(x.Tier) : item, p, _moving); _can = _w.Builder.CheckMove(_moving, _spot.x, _spot.y); ShowModel(item); Message = _can == BuildResult.Ok ? "Bırakınca buraya taşınır." : Explain(_can, item); return true;
            }
            // Son iki nokta aynı eksendeyse uzat, parmak yan eksene döndüyse köşe ekle. Çizgi kısayken yön parmağa göre yeniden seçilir.
            if (_path.Count == 1) _path.Add(p); var a = _path[_path.Count - 2]; var way = Vec2.Distance(a, _path[_path.Count - 1]) < 1.5f ? p : _path[_path.Count - 1]; bool horizontal = Mathf.Abs(way.X - a.X) >= Mathf.Abs(way.Y - a.Y); var end = horizontal ? new Vec2(p.X, a.Y) : new Vec2(a.X, p.Y); float side = horizontal ? Mathf.Abs(p.Y - a.Y) : Mathf.Abs(p.X - a.X);
            _path[_path.Count - 1] = end; if (side > 2.5f && Vec2.Distance(a, end) > 1.5f) _path.Add(p); Preview(); return true;
        }
        /// <summary>Parmak kalkınca çizilen sur kurulur, tutulan yapı taşınır.</summary>
        public void DragEnd()
        {
            if (_dragMove) { _dragMove = false; int id = _moving; _moving = 0; Hide(); var r = _w.Builder.Move(id, _spot.x, _spot.y); if (_can != BuildResult.Invalid) { Message = r == BuildResult.Ok ? "Taşındı." : Explain(r); Placed(r, new Vec2(_spot.x + 1, _spot.y + 1)); } }
            else if (_drawing) { _drawing = false; Build(); }
        }
        /// <summary>İkinci parmak değdi: çizim ya da taşıma bırakılır, harita kayar.</summary>
        public void Abort() { if (_drawing || _dragMove) Cancel(); }

        private void Build()
        {
            var at = _plan.Count > 0 ? new Vec2(_plan[_plan.Count - 1].x + 1, _plan[_plan.Count - 1].y + 1) : default; int n = _plan.Count; var r = n == 0 ? BuildResult.Blocked : _w.Builder.PlaceWalls(_pick.Value.Tier, _plan);
            _path.Clear(); _plan.Clear(); Ghosts(null); Message = r == BuildResult.Ok ? (_w.Builder.CampSealed() ? After() : n + " parça kuruldu.") : Explain(r); Placed(r, at);
        }

        public void Tap(Vector2 s, System.Action<Structure> open)
        {
            if (!_cam.Ground(s, out var g)) return; var p = new Vec2(g.x, g.z);
            if (_moving != 0) { var r = _w.Builder.Move(_moving, (int)p.X - 1, (int)p.Y - 1); if (r == BuildResult.Ok) { Cancel(); Message = "Taşındı."; } else Message = Explain(r); Placed(r, p); return; }
            int id = _w.Grid.At(p); if (id > 0) { open(_w.Grid.Find(id)); return; }
            if (_pick.HasValue) { _path.Clear(); _path.Add(p); Preview(); Build(); }
        }

        private void Preview()
        {
            _w.Builder.PlanWalls(_path, _plan); var cost = _w.Builder.WallCost(_pick.Value.Tier, _plan.Count); bool pay = _w.CanPay(cost); Ghosts(pay ? _ok : _bad);
            Message = $"{_plan.Count} parça: {(cost.Wood > 0 ? cost.Wood + " odun " : "")}{(cost.Stone > 0 ? cost.Stone + " taş " : "")}{(cost.Iron > 0 ? cost.Iron + " demir" : "")}{(pay ? "" : "  (yetmiyor)")}";
        }

        private void Ghosts(Material m)
        {
            while (_ghosts.Count < _plan.Count) _ghosts.Add(Cube(new Vector3(1.9f, 1.7f, 1.9f)));
            for (int i = 0; i < _ghosts.Count; i++) { bool on = i < _plan.Count && m != null; _ghosts[i].gameObject.SetActive(on); if (!on) continue; _ghosts[i].position = new Vector3(_plan[i].x + 1, 0.85f, _plan[i].y + 1); _ghosts[i].GetComponent<Renderer>().sharedMaterial = m; }
        }

        private string Explain(BuildResult r, BuildItem i) => r == BuildResult.Locked ? $"{_w.Builder.LevelOf(i)}. oyuncu seviyesinde açılır." : r == BuildResult.LimitReached ? $"Bundan en çok {_w.Builder.LimitOf(i)} tane kurulur." : Explain(r);
        public static string Explain(BuildResult r)
        {
            switch (r) { case BuildResult.Locked: return "Seviyen henüz yetmiyor."; case BuildResult.OutOfRange: return "İnşa alanının dışında."; case BuildResult.Blocked: return "Burası dolu."; case BuildResult.TooCloseToTower: return "Kuleler arasında 1 metre boşluk olmalı."; case BuildResult.LimitReached: return "Sınıra ulaştın."; case BuildResult.NotEnough: return "Malzeme yetmiyor."; case BuildResult.NotNow: return "Şimdi inşa edilemez."; case BuildResult.Ok: return ""; default: return "Yapılamadı."; }
        }
    }
}

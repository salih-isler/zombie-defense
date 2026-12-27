using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using ZombieDefense.Platform;
using ZombieDefense.Sim;
using ZombieDefense.SimJobs;
using ZombieDefense.UI;
using ZombieDefense.View;
using EventType = ZombieDefense.Sim.EventType;

namespace ZombieDefense.App
{
    /// <summary>Açılış ve ana döngü: girdi → komut → sabit adım → olaylar → çizim.</summary>
    public sealed partial class GameRunner : MonoBehaviour, IGameActions
    {
        public GameAssets Assets; public CameraRig Rig; public UIDocument Document;
        private World _w; private GameConfig _config; private WorldView _view; private Hud _hud; private TouchInput _input; private QualityScaler _quality; private PerfLog _perf; private EffectsPool _fx; private ZombieRenderer _zombies; private BuildController _build;
        private readonly Dictionary<int, HeroView> _heroViews = new Dictionary<int, HeroView>(); private float _acc; private int _selected; private bool _stress; private Rng _stressRng;

        private void Awake()
        {
            var json = Resources.Load<TextAsset>("balance"); _config = GameConfig.Parse(json.text);
            _quality = gameObject.AddComponent<QualityScaler>(); _perf = gameObject.AddComponent<PerfLog>(); _input = gameObject.AddComponent<TouchInput>(); _hud = gameObject.AddComponent<Hud>(); _view = new GameObject("Görüntü").AddComponent<WorldView>();
            _fx = new EffectsPool(Assets.Crowd) { CoinArrived = () => _hud.PulseGold() }; _zombies = new ZombieRenderer(Assets.Crowd);
            _input.Blocked = p => _hud.IsOver(p) || _hud.WindowOpen || _hud.MenuOpen; _input.Tap += OnTap; _input.DragStart += p => _build?.DragStart(p); _input.Drag += (a, b) => { if (_build == null || !_build.Drag(b)) Rig.Drag(a, b); }; _input.DragEnd += _ => _build?.DragEnd(); _input.Down += () => Rig.Stop(); _input.Pan += (a, b) => Rig.Drag(a, b); _input.Pinch += f => Rig.Zoom(f);
            _hud.HeadOf = id => _heroViews.TryGetValue(id, out var v) ? v.BarAnchor : (Vector3?)null;
            _quality.Changed += ApplyQuality;
            _settings = new GameSettings(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-otomatik") < 0); ApplySettings();
            if (StartAutopilot()) return;
            var save = GameStorage.Main.Read(); if (GameStorage.Main.Unreadable) _hud.MenuNotice = save != null ? "Son kayıt okunamadı, bir önceki sabaha dönüldü." : "Kayıtlı oyun okunamadı. Dosyanın bir kopyası saklandı.";
            Use(save != null ? save.Restore(_config) : NewWorld()); if (_w.Cycle.Phase == Phase.Dawn) _hud.OpenDawn();
            ShowMenu(save != null);
        }

        private bool _autopilot; // deneme oyunu gerçek kaydın üstüne yazmaz
        private World NewWorld(Difficulty d = Difficulty.Normal) => new World(_config, (ulong)System.DateTime.UtcNow.Ticks, 1000, d);

        private void Use(World w)
        {
            _build?.Dispose(); _build = null; _w = w; _w.Kernels = new BurstCrowdKernels(); _acc = 0; _selected = 0; foreach (var v in _heroViews.Values) Destroy(v.gameObject); _heroViews.Clear(); _zombies.Clear();
            _view.Build(w, Assets); _hud.Init(Document, w, this); _daySpeed = 1; SetSpeed(1); Rig.MapSize = new Vector2(w.Config.Map.Width, w.Config.Map.Height); Rig.Focus(WorldView.V(w.HouseCenter), true); ApplyQuality();
        }

        private GameSettings _settings;
        private void ApplySettings() { Rig.ShakeEnabled = _settings.Shake; _view.FlashEnabled = _zombies.FlashEnabled = _settings.Flash; }
        public bool IsOn(Setting s) => s == Setting.Shake ? _settings.Shake : s == Setting.Flash ? _settings.Flash : _settings.Vibrate;
        public void Toggle(Setting s) { if (s == Setting.Shake) _settings.Shake = !_settings.Shake; else if (s == Setting.Flash) _settings.Flash = !_settings.Flash; else _settings.Vibrate = !_settings.Vibrate; _settings.Save(); ApplySettings(); }

        private void ApplyQuality() { _w.Waves.AliveCap = _quality.ZombieCap; _fx.Amount = _quality.EffectScale; if (GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp) urp.renderScale = _quality.RenderScale; }

        private void OnApplicationPause(bool paused) { if (_w != null) _w.Paused = paused || _hud.MenuOpen; }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f * Mathf.Max(1f, Time.timeScale)); _acc += dt; int steps = 0, max = Mathf.Max(4, Mathf.CeilToInt(Time.timeScale * 1.5f)); // zayıf telefonda hız düşer, oyun kilitlenmez
            while (_acc >= World.Tick && steps++ < max) { if (_stress) Stress(); _w.Step(); _acc -= World.Tick; Events(); }
            if (steps > max) _acc = 0; float alpha = _w.TimeStopped ? 1f : Mathf.Clamp01(_acc / World.Tick);
            foreach (var h in _w.Heroes) { if (!_heroViews.TryGetValue(h.Id, out var v)) _heroViews[h.Id] = v = HeroView.Create(h, Assets.Lit, transform); v.Selected = h.Id == _selected; v.Tick(_w, h, alpha, dt); if (v.Struck) Struck(h.Job.NodeId); }
            _view.Tick(dt); _zombies.Draw(_w.Zombies, alpha, dt); Projectiles(); var gold = _hud.GoldScreen(); _fx.Draw(dt, Rig.Camera.ScreenToWorldPoint(new Vector3(gold.x, gold.y, 14f)), Rig.Camera);
            _hud.Selected = _selected; _hud.PerfText = PerfText(); if (_build != null) _hud.SetBuild(true, _build.Message, _build.CanConfirm); _hud.Tick(Rig.Camera);
        }

        private float _perfNext; private string _perfText = "";
        private string PerfText() { if (Time.unscaledTime >= _perfNext) { _perfNext = Time.unscaledTime + 1f; _perfText = $"{_perf.Average:0} FPS, en kötü %1: {_perf.Low:0}{(_stress ? $", {_w.Zombies.Count} zombi" : "")}"; } return _perfText; }

        private InstancedBatch _shots;
        private void Projectiles()
        {
            _shots ??= new InstancedBatch(MeshFactory.Cube(), Assets.Crowd); var p = _w.Projectiles;
            for (int i = 0; i < p.Count; i++) { float t = Mathf.Clamp01(p.Age[i] / p.Life[i]); var at = WorldView.V(p.Pos(i), Mathf.Lerp(WorldView.RoofHeight + 1f, 0.9f, t) + p.Arc(i) * 1.2f); _shots.Add(Matrix4x4.TRS(at, Quaternion.Euler(Time.time * 700, 0, 0), Vector3.one * 0.2f), new Vector4(0.8f, 0.8f, 0.8f, 1), Vector4.zero); }
            _shots.Flush();
        }

        // ---- Olaylar ----

        private void Events()
        {
            var q = _w.Events;
            for (int i = 0; i < q.Count; i++)
            {
                var e = q[i];
                switch (e.Type)
                {
                    case EventType.ShotFired: if (_heroViews.TryGetValue(e.A, out var hv)) { hv.OnShot(); var hero = _w.FindHero(e.A); if (hero != null && _w.Weapon(hero).ProjectileSpeed <= 0) { _fx.Shot(hv.Muzzle, WorldView.V(e.To, 1f)); Rig.Shake(0.15f); } } break;
                    case EventType.ZombieHit: _fx.Burst(WorldView.V(e.To, 1.1f), new Vector3(e.To.X - e.From.X, 0, e.To.Y - e.From.Y).normalized, 3, new Color(0.35f, 0.5f, 0.25f), 4f, 0.12f); break;
                    case EventType.ZombieDied: _zombies.OnDeath(e); _fx.Burst(WorldView.V(e.From, 0.8f), Vector3.up, 6, new Color(0.3f, 0.45f, 0.22f), 3.5f, 0.16f); break;
                    case EventType.CoinDropped: _fx.DropCoin(WorldView.V(e.From), e.A); break;
                    case EventType.HouseDamaged: _view.OnHouseHit(); Rig.Shake(0.3f); break;
                    case EventType.HouseDestroyed: Rig.Shake(1f); _fx.Burst(WorldView.V(_w.HouseCenter, 2f), Vector3.up, 60, new Color(0.6f, 0.45f, 0.3f), 9f, 0.5f); Buzz(); break;
                    case EventType.StructureDamaged: _fx.Burst(WorldView.V(e.From, 0.9f), Vector3.up, 2, new Color(0.55f, 0.4f, 0.25f), 3f, 0.14f); break;
                    case EventType.StructureDestroyed: _fx.Burst(WorldView.V(e.From, 0.8f), Vector3.up, 18, new Color(0.55f, 0.4f, 0.25f), 6f, 0.3f); Rig.Shake(0.5f); break;
                    case EventType.StructuresChanged: _view.RefreshStructures(); break;
                    case EventType.NodeDepleted: if (e.B != (int)NodeKind.Tree) _fx.Burst(WorldView.V(e.From, 0.5f), Vector3.up, 12, e.B == (int)NodeKind.Bush || e.B == (int)NodeKind.FruitTree ? new Color(0.35f, 0.6f, 0.3f) : new Color(0.6f, 0.6f, 0.62f), 2.5f, 0.18f); break;
                    case EventType.StorageFull: _hud.Toast("Depo dolu. Evi büyütürsen daha çok sığar.", true); break;
                    case EventType.NoToolAvailable: _hud.Toast(e.B == (int)NodeKind.Tree ? "Boşta balta yok. Evden üretebilirsin." : e.B == (int)NodeKind.Iron ? "Demir için en az taş kazma gerekir." : "Boşta kazma yok. Evden üretebilirsin.", true); break;
                    case EventType.NoPath: _hud.Toast("Yol yok. Surda bir kapı aç.", true); break;
                    case EventType.ToolCrafted: _hud.Toast("Yeni alet hazır."); _hud.RefreshWindow(); break;
                    case EventType.HeroDown: _hud.Toast(Name(e.A) + " yere düştü!", true); Buzz(); break;
                    case EventType.SurvivorFound: _hud.Toast(e.B == 1 ? Name(e.A) + " bulundu! Birlikte eve dönüyorlar." : "Birini buldun! Seviye atlayıp yer açılınca eve gelecek."); break;
                    case EventType.HeroJoined: _hud.Toast(Name(e.A) + " aramıza katıldı."); break;
                    case EventType.SurvivorWaiting: _hud.Toast("Yakında duman tütüyor, biri yardım istiyor."); break;
                    case EventType.FireMissing: _hud.Toast("Odun yok, ateş yanmadı: atış hızı düşük.", true); break;
                    case EventType.LevelUp: _hud.Toast($"★ Seviye {e.A}! {Unlocks(e.A)}"); break;
                    case EventType.NewDirectionWarning: _hud.Toast((e.B == 1 ? "Yarın gece " : "Bu gece ") + "zombiler " + DirectionName((Direction)e.A) + " da gelecek!", true); break;
                    case EventType.PhaseChanged: PhaseChanged((Phase)e.A); break;
                }
            }
            q.Clear();
        }

        private void Struck(int node)
        {
            var n = _w.FindNode(node); if (n == null) return; _view.OnGather(node); var at = WorldView.V(n.Pos, 1f); if (n.Kind == NodeKind.Tree) _fx.Burst(at, Vector3.up, 4, new Color(0.75f, 0.55f, 0.35f), 3f, 0.13f); else if (n.Kind == NodeKind.Bush || n.Kind == NodeKind.FruitTree) _fx.Burst(at, Vector3.up, 2, new Color(0.35f, 0.6f, 0.3f), 1.5f, 0.12f); else _fx.Burst(at, Vector3.up, 4, new Color(2.5f, 1.8f, 0.8f), 4.5f, 0.07f);
        }

        private void PhaseChanged(Phase p)
        {
            if (p == Phase.Dusk) _hud.Toast("Hava kararıyor. Herkes eve dönüyor.", true);
            if (p == Phase.Night) { SetSpeed(1); _hud.CloseWindow(); Rig.Focus(WorldView.V(_w.HouseCenter)); }
            if (p != Phase.Dawn || _stress) return; if (_build != null) ToggleBuild(); Save(); _hud.OpenDawn();
        }

        private void Save() { if (_autopilot) return; try { GameStorage.Main.Write(SaveGame.Capture(_w)); } catch (System.IO.IOException x) { Debug.LogError("Kayıt yazılamadı: " + x.Message); _hud.Toast("Kayıt yapılamadı. Telefonda yer olduğundan emin ol.", true); } }
        private string Name(int hero) { var h = _w.FindHero(hero); return h == null ? "" : _config.Hero(h.Kind).Name; }
        private static string Unlocks(int l) => l == 2 ? "Taş aletler ve ikinci adam için yer açıldı." : l == 3 ? "Artık sur kurabilirsin." : "";
        private static string DirectionName(Direction d) => d == Direction.North ? "kuzeyden" : d == Direction.South ? "güneyden" : d == Direction.West ? "arkadan" : "sağdan";
        private void Buzz() {
#if UNITY_ANDROID || UNITY_IOS
            if (_settings.Vibrate) Handheld.Vibrate();
#endif
        }

        // ---- Dokunma ----

        private void OnTap(Vector2 s)
        {
            if (_build != null) { _build.Tap(s, x => _hud.OpenStructure(x)); return; }
            foreach (var h in _w.Heroes) if (_heroViews.TryGetValue(h.Id, out var hv) && Near(s, hv.transform.position + Vector3.up * 0.9f, h.State == HeroState.Home ? 0.8f : 1.3f)) { SelectHero(h.Id); return; }
            var roof = _w.FindHero(_selected); if (roof != null && roof.State == HeroState.OnRoof) for (int i = 0; i < World.RoofSlots; i++) if (Near(s, WorldView.V(_w.RoofPosition(i), WorldView.RoofHeight), 1.1f)) { _w.HeroSystem.SetRoofSlot(roof, i); return; }
            if (_w.Cycle.Phase == Phase.Night) { int best = -1; float bd = float.MaxValue; for (int i = 0; i < _w.Zombies.Count; i++) { var p = WorldView.V(_w.Zombies.Pos(i), 0.9f); if (!Near(s, p, 1.6f)) continue; float d = Pixels(s, p); if (d < bd) { bd = d; best = i; } } if (best >= 0) { _w.SetPriority(_selected, _w.Zombies.Id[best]); _hud.Toast("Öncelikli hedef"); return; } }
            if (!Rig.Ground(s, out var g)) return; var at = new Vec2(g.x, g.z); var hero = _w.FindHero(_selected);
            foreach (var n in _w.Resources.Nodes) if (!n.Empty && _w.Fog.IsSeen(n.Pos) && Near(s, WorldView.V(n.Pos, 0.9f), 1.9f)) { if (hero == null) _hud.Toast("Önce bir adam seç."); else Report(_w.AssignGather(hero.Id, n.Id)); return; }
            if (_w.DistanceToHouse(at) < 1.5f) { if (hero != null && hero.Outside) { _w.Recall(hero.Id); return; } _hud.OpenHouse(); return; }
            if (hero != null && (!_w.Fog.IsSeen(at) || NearSurvivor(at))) { Report(_w.AssignExplore(hero.Id, at)); return; }
            _selected = 0;
        }
        private bool NearSurvivor(Vec2 p) { foreach (var x in _w.Survivors) if (!x.Joined && Vec2.Distance(x.Pos, p) < 4f) return true; return false; }
        private float Pixels(Vector2 s, Vector3 w) => Vector2.Distance(s, Rig.Camera.WorldToScreenPoint(w));
        private bool Near(Vector2 s, Vector3 w, float meters) { float px = Vector2.Distance(Rig.Camera.WorldToScreenPoint(w), Rig.Camera.WorldToScreenPoint(w + Vector3.right * meters)); return Pixels(s, w) < Mathf.Max(px, Screen.dpi * 0.15f); }
        private void Report(AssignResult r) { if (r == AssignResult.NotNow) _hud.Toast("Şimdi işe gidilmez.", true); else if (r == AssignResult.Injured) _hud.Toast("Yaralı, bugün dinlenmeli.", true); else if (r == AssignResult.StorageFull) _hud.Toast("Depoda buna yer yok.", true); else if (r == AssignResult.Invalid) _hud.Toast("Burada toplanacak bir şey kalmadı.", true); }

        // ---- Arayüz istekleri ----

        public void SelectHero(int id) { if (_selected == id) { var h = _w.FindHero(id); if (h != null) _hud.OpenHeroes(id); return; } _selected = id; }
        public void SkipDay() => _w.SkipToDusk();
        public void SkipNight() => _w.SkipToDawn();
        public void NextDay() { _w.StartDay(); SetSpeed(_daySpeed); }

        // Gündüz 6, gece 4 dakika sürer; oyuncu hızlandırabilir. Gece 1x başlar, sabah gündüzün son hızına döner.
        private static readonly int[] Speeds = { 1, 2, 5, 10 }; private int _speed = 1, _daySpeed = 1;
        public void NextSpeed() { SetSpeed(Speeds[(System.Array.IndexOf(Speeds, _speed) + 1) % Speeds.Length]); if (_w.Cycle.Phase == Phase.Day) _daySpeed = _speed; }
        private void SetSpeed(int s) { _speed = s; _hud.SetSpeed(s); if (!_autopilot) Time.timeScale = s; }
        public void UpgradeHero(int hero, HeroUpgrade u) => Tell(_w.UpgradeHero(hero, u));
        public void CraftItem(ItemKind k) { var r = _w.CraftItem(k); if (r == BuildResult.Ok) _hud.Toast(_config.Item(k).Name + " depoda, bir karaktere verebilirsin."); else Tell(r); }
        public void GiveItem(int hero, ItemKind k) => Tell(_w.GiveItem(hero, k));
        private void Tell(BuildResult r) { if (r != BuildResult.Ok) _hud.Toast(r == BuildResult.NotNow ? "Şimdi yapılamaz." : r == BuildResult.Locked ? "Seviyen henüz yetmiyor." : BuildController.Explain(r), true); }
        public void UpgradeHouse() => _w.UpgradeHouse();
        public void RepairHouse() => _w.RepairHouse();
        public void Craft(ToolKind kind, int tier, Tool upgrade) => _w.Tools.Craft(kind, tier, upgrade);
        public void ToggleBuild()
        {
            if (_build != null) { _build.Dispose(); _build = null; _w.Builder.Close(); _hud.SetBuild(false, "", false); return; }
            if (_w.Level.Level < _config.Build.WallLevel) { _hud.Toast(BuildController.Explain(BuildResult.Locked)); return; }
            if (!_w.Builder.Open()) { _hud.Toast(BuildController.Explain(BuildResult.NotNow)); return; } _hud.CloseWindow(); _build = new BuildController(_w, Rig, Assets, transform);
        }
        public void PickBuild(WallTier t) => _build?.Pick(t);
        public void ConfirmBuild() { if (_build != null && _build.Confirm() == BuildResult.Ok) { Buzz(); Events(); } }
        public void CancelBuild() => _build?.Cancel();
        public void UndoBuild() { if (_build == null) return; if (_w.Builder.Undo()) Events(); else _hud.Toast("Geri alınacak hamle yok."); }
        public void RepairAll() { _hud.Toast(_w.Builder.RepairAll() + " parça onarıldı."); Events(); }
        public void UpgradeAll() { int n = _w.Builder.UpgradeAll(WallTier.Wood); if (n == 0) n = _w.Builder.UpgradeAll(WallTier.Stone); _hud.Toast(n + " parça yükseltildi."); Events(); }
        public void StructureAction(int id, StructureCommand c)
        {
            var b = _w.Builder; BuildResult r; switch (c) { case StructureCommand.Upgrade: r = b.Upgrade(id); break; case StructureCommand.Repair: r = b.Repair(id); break; case StructureCommand.Gate: r = b.ToggleGate(id); break; case StructureCommand.Demolish: r = b.Demolish(id); break; default: _build?.StartMove(id); return; }
            if (r != BuildResult.Ok) _hud.Toast(BuildController.Explain(r), true); Events();
        }
        public void NewGame(Difficulty d) { if (!_autopilot) GameStorage.Main.Delete(); _stress = false; _perf.StopRecording(); Use(NewWorld(d)); }
        public void OpenMenu() => ShowMenu(true);
        public void Resume() => _w.Paused = false;
        public void Quit() => Application.Quit();
        /// <summary>Menü açıkken oyun durur.</summary>
        private void ShowMenu(bool canResume) { _w.Paused = true; _hud.OpenMenu(canResume ? $"{_w.Cycle.Day}. gün, {_config.DifficultyOf(_w.Difficulty).Name.ToLower(new System.Globalization.CultureInfo("tr-TR"))} zorluk" : null); }

        // ---- 15 dakikalık ölçüm (Aşama 1) ----

        public void ToggleStress()
        {
            if (_stress) { _stress = false; _perf.StopRecording(); var s = GameStorage.Main.Read(); Use(s != null ? s.Restore(_config) : NewWorld()); if (_w.Cycle.Phase == Phase.Dawn) _hud.OpenDawn(); return; }
            Use(new World(_config, 42)); _stressRng = new Rng(42); _w.SkipToDusk(); _stress = true; _hud.Toast("Ölçüm başladı: " + _perf.StartRecording(_quality.ZombieCap + " zombi"));
        }
        private void Stress()
        {
            _w.HouseHp = _w.HouseMaxHp; if (_w.Cycle.Phase != Phase.Night) return; float a;
            while (_w.Zombies.Count < _quality.ZombieCap) { a = _stressRng.Range(0f, 6.283f); float d = _stressRng.Range(25f, 45f); _w.Zombies.Add(ZombieKind.Walker, new Vec2(Mathf.Clamp(50 + d * Mathf.Cos(a), 1, 159), 60 + d * Mathf.Sin(a)), 40, 1, _stressRng.NextFloat() * 10); }
        }
    }
}

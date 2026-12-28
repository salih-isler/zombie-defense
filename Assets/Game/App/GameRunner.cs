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
            _fx = new EffectsPool(Assets.Crowd) { CoinArrived = () => { _hud.PulseGold(); _sound.Play(Sound.Altin); } }; _sound = SoundPlayer.Create(Rig); _hud.Pressed += () => _sound.Play(Sound.Dugme); _zombies = new ZombieRenderer(Assets.Crowd);
            _input.Blocked = p => _hud.IsOver(p) || _hud.WindowOpen || _hud.MenuOpen; _input.Tap += OnTap; _input.DragStart += p => _build?.DragStart(p); _input.Drag += (a, b) => { if (_build == null || !_build.Drag(b)) Rig.Drag(a, b); }; _input.DragEnd += _ => _build?.DragEnd(); _input.DragCancel += () => _build?.Abort(); _post = new PostMarker(Assets, transform); _input.Down += () => Rig.Stop(); _input.Pan += (a, b) => Rig.Drag(a, b); _input.Pinch += f => Rig.Zoom(f);
            _hud.Held = () => UnityEngine.InputSystem.Pointer.current?.press.isPressed ?? false; _hud.HeadOf = id => _heroViews.TryGetValue(id, out var v) ? v.BarAnchor : (Vector3?)null;
            _quality.Changed += ApplyQuality;
            _settings = new GameSettings(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-otomatik") < 0); ApplySettings();
            if (StartAutopilot()) return;
            var save = GameStorage.Main.Read(); if (GameStorage.Main.Unreadable) _hud.MenuNotice = save != null ? "Son kayıt okunamadı, bir önceki sabaha dönüldü." : "Kayıtlı oyun okunamadı. Dosyanın bir kopyası saklandı.";
            Use(save != null ? save.Restore(_config) : NewWorld()); if (_w.Cycle.Phase == Phase.Dawn) _hud.OpenDawn();
            ShowMenu(save != null);
        }

        private float _autopilotQuiet = 1f; private bool _autopilot; // deneme oyunu gerçek kaydın üstüne yazmaz
        private World NewWorld(Difficulty d = Difficulty.Normal) => new World(_config, (ulong)System.DateTime.UtcNow.Ticks, 1000, d);

        private void Use(World w)
        {
            _build?.Dispose(); _build = null; _post.Hide(); _w = w; _w.Kernels = new BurstCrowdKernels(); _acc = 0; _selected = 0; foreach (var v in _heroViews.Values) Destroy(v.gameObject); _heroViews.Clear(); _zombies.Clear();
            _view.Build(w, Assets); _hud.Init(Document, w, this); _daySpeed = 1; SetSpeed(1); Rig.MapSize = new Vector2(w.Config.Map.Width, w.Config.Map.Height); Rig.Focus(WorldView.V(w.CampCenter), true); ApplyQuality();
        }

        private GameSettings _settings; private SoundPlayer _sound;
        private void ApplySettings() { AudioListener.volume = !_settings.Sound ? 0 : _autopilotQuiet; Rig.ShakeEnabled = _settings.Shake; _view.FlashEnabled = _zombies.FlashEnabled = _settings.Flash; }
        public bool IsOn(Setting s) => s == Setting.Sound ? _settings.Sound : s == Setting.Shake ? _settings.Shake : s == Setting.Flash ? _settings.Flash : _settings.Vibrate;
        public void Toggle(Setting s) { if (s == Setting.Sound) _settings.Sound = !_settings.Sound; else if (s == Setting.Shake) _settings.Shake = !_settings.Shake; else if (s == Setting.Flash) _settings.Flash = !_settings.Flash; else _settings.Vibrate = !_settings.Vibrate; _settings.Save(); ApplySettings(); }

        private void ApplyQuality() { _w.Waves.AliveCap = _quality.ZombieCap; _fx.Amount = _quality.EffectScale; if (GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp) urp.renderScale = _quality.RenderScale; }

        private void OnApplicationPause(bool paused) { if (_w != null) _w.Paused = paused || _hud.MenuOpen; AudioListener.pause = paused; }
        private void OnApplicationFocus(bool focus) { if (!_autopilot) AudioListener.pause = !focus; } // telefon çalınca ya da başka uygulamada susar

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f * Mathf.Max(1f, Time.timeScale)); _acc += dt; int steps = 0, max = Mathf.Max(4, Mathf.CeilToInt(Time.timeScale * 1.5f)); // zayıf telefonda hız düşer, oyun kilitlenmez
            while (_acc >= World.Tick && steps++ < max) { if (_stress) Stress(); _w.Step(); _acc -= World.Tick; Events(); }
            if (steps > max) _acc = 0; float alpha = _w.TimeStopped ? 1f : Mathf.Clamp01(_acc / World.Tick);
            foreach (var h in _w.Heroes) { if (!_heroViews.TryGetValue(h.Id, out var v)) _heroViews[h.Id] = v = HeroView.Create(h, Assets.Lit, transform); v.Selected = h.Id == _selected; v.Tick(_w, h, alpha, dt); if (v.Struck) Struck(h.Job.NodeId); }
            Ambience(); _view.Tick(dt); _zombies.Draw(_w.Zombies, alpha, dt); Projectiles(); var gold = _hud.GoldScreen(); _fx.Draw(dt, Rig.Camera.ScreenToWorldPoint(new Vector3(gold.x, gold.y, 14f)), Rig.Camera);
            _hud.Selected = _selected; _hud.PerfText = _stress ? PerfText() : ""; if (_build != null) _hud.SetBuild(true, _build.Message, _build.Busy); _post.Tick(_w, _selected, _build == null && !_hud.MenuOpen && !_stress); _hud.Tick(Rig.Camera);
        }

        private float _nextMoan;
        private void Ambience()
        {
            bool night = _w.Cycle.Phase == Phase.Night || _w.Cycle.Phase == Phase.Dusk; _sound.Ambience(night, _w.FireBurning, WorldView.FirePosition(_w));
            if (_w.Zombies.Count == 0 || _w.Paused || Time.unscaledTime < _nextMoan) return; _nextMoan = Time.unscaledTime + Random.Range(1.2f, 3.5f) / (1f + _w.Zombies.Count / 60f); _sound.Play(Sound.Inilti, WorldView.V(_w.Zombies.Pos(Random.Range(0, _w.Zombies.Count))));
        }

        private float _perfNext; private string _perfText = "";
        private string PerfText() { if (Time.unscaledTime >= _perfNext) { _perfNext = Time.unscaledTime + 1f; _perfText = $"{_perf.Average:0} FPS, en kötü %1: {_perf.Low:0}{(_stress ? $", {_w.Zombies.Count} zombi" : "")}"; } return _perfText; }

        private InstancedBatch _shots; private PostMarker _post;
        private void Projectiles()
        {
            _shots ??= new InstancedBatch(MeshFactory.Cube(), Assets.Crowd); var p = _w.Projectiles;
            for (int i = 0; i < p.Count; i++)
            {
                float t = Mathf.Clamp01(p.Age[i] / p.Life[i]); bool bomb = p.Item[i] == ItemKind.Launcher, bolt = p.Item[i] == ItemKind.Crossbow; var at = WorldView.V(p.Pos(i), Mathf.Lerp(WorldView.GunHeight, 0.9f, t) + p.Arc(i) * (bomb ? 3f : bolt ? 0.3f : 1.2f)); var d = p.To[i] - p.From[i];
                if (bolt && d.LengthSq > 0.01f) _shots.Add(Matrix4x4.TRS(at, Quaternion.LookRotation(new Vector3(d.X, -0.4f, d.Y)), new Vector3(0.07f, 0.07f, 0.9f)), new Vector4(0.85f, 0.75f, 0.55f, 1), Vector4.zero);
                else _shots.Add(Matrix4x4.TRS(at, Quaternion.Euler(Time.time * 700, 0, 0), Vector3.one * (bomb ? 0.34f : 0.2f)), bomb ? new Vector4(0.16f, 0.2f, 0.12f, 1) : new Vector4(0.8f, 0.8f, 0.8f, 1), Vector4.zero);
            }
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
                    case EventType.ShotFired: ShotFired(e); break;
                    case EventType.ProjectileLanded: if (e.B == (int)ItemKind.Launcher) { _fx.Explosion(WorldView.V(e.To, 0.5f), e.Amount); _sound.Play(Sound.Patlama, WorldView.V(e.To)); Rig.Shake(0.35f); } break;
                    case EventType.ItemUnlocked: _sound.Play(Sound.Seviye); _hud.Toast(_config.Item((ItemKind)e.A).Name + " mağazada satışa çıktı!"); _hud.ItemUnlocked((ItemKind)e.A); break;
                    case EventType.ZombieHit: _fx.Burst(WorldView.V(e.To, 1.1f), new Vector3(e.To.X - e.From.X, 0, e.To.Y - e.From.Y).normalized, 3, new Color(0.35f, 0.5f, 0.25f), 4f, 0.12f); break;
                    case EventType.ZombieDied: _zombies.OnDeath(e); _sound.Play(Sound.Olum, WorldView.V(e.From)); _fx.Burst(WorldView.V(e.From, 0.8f), Vector3.up, 6, new Color(0.3f, 0.45f, 0.22f), 3.5f, 0.16f); break;
                    case EventType.CoinDropped: _fx.DropCoin(WorldView.V(e.From), e.A); break;
                    case EventType.CampDamaged: _view.OnCampHit(); _sound.Play(Sound.Darbe, WorldView.V(_w.CampCenter)); Rig.Shake(0.3f); break;
                    case EventType.CampDestroyed: _sound.Play(Sound.Yikim); _sound.Play(Sound.Kirilma); Rig.Shake(1f); _fx.Burst(WorldView.V(_w.CampCenter, 2f), Vector3.up, 60, new Color(0.6f, 0.45f, 0.3f), 9f, 0.5f); Buzz(); break;
                    case EventType.StructureDamaged: _sound.Play(Sound.Darbe, WorldView.V(e.From), 0.6f); _fx.Burst(WorldView.V(e.From, 0.9f), Vector3.up, 2, new Color(0.55f, 0.4f, 0.25f), 3f, 0.14f); break;
                    case EventType.StructureDestroyed: _sound.Play(Sound.Kirilma, WorldView.V(e.From)); _fx.Burst(WorldView.V(e.From, 0.8f), Vector3.up, 18, new Color(0.55f, 0.4f, 0.25f), 6f, 0.3f); Rig.Shake(0.5f); break;
                    case EventType.StructuresChanged: _view.RefreshStructures(); break;
                    case EventType.NodeDepleted: if (e.B == (int)NodeKind.Tree) _sound.Play(Sound.Devrilme, WorldView.V(e.From)); if (e.B != (int)NodeKind.Tree) _fx.Burst(WorldView.V(e.From, 0.5f), Vector3.up, 12, e.B == (int)NodeKind.Bush || e.B == (int)NodeKind.FruitTree ? new Color(0.35f, 0.6f, 0.3f) : new Color(0.6f, 0.6f, 0.62f), 2.5f, 0.18f); break;
                    case EventType.StorageFull: _hud.Toast("Depo dolu. İnşa menüsünden depo kurarsan daha çok sığar.", true); break;
                    case EventType.NoToolAvailable: _hud.Toast(e.B == (int)NodeKind.Tree ? (_w.Has(StructureKind.ToolBench) ? "Boşta balta yok. Alet tezgâhında üretebilirsin." : "Boşta balta yok. Üretmek için alet tezgâhı kur.") : e.B == (int)NodeKind.Iron ? "Demir için en az taş kazma gerekir." : _w.Has(StructureKind.ToolBench) ? "Boşta kazma yok. Alet tezgâhında üretebilirsin." : "Boşta kazma yok. Üretmek için alet tezgâhı kur.", true); break;
                    case EventType.NoPath: _hud.Toast("Yol yok. Surda bir kapı aç.", true); break;
                    case EventType.ToolCrafted: _hud.Toast("Yeni alet hazır."); _hud.RefreshWindow(); break;
                    case EventType.HeroDown: _hud.Toast(Name(e.A) + " yere düştü!", true); Buzz(); break;
                    case EventType.SurvivorFound: _hud.Toast(e.B == 1 ? Name(e.A) + " bulundu! Birlikte kampa dönüyorlar." : "Birini buldun! Seviye atlayıp yer açılınca kampa gelecek."); break;
                    case EventType.HeroJoined: _hud.Toast(Name(e.A) + " aramıza katıldı."); break;
                    case EventType.SurvivorWaiting: _hud.Toast("Yakında duman tütüyor, biri yardım istiyor."); break;
                    case EventType.FireMissing: _hud.Toast("Odun yok, ateş yanmadı: atış hızı düşük.", true); break;
                    case EventType.LevelUp: _sound.Play(Sound.Seviye); _hud.Toast($"Seviye {e.A}! {Unlocks(e.A)}"); break;
                    case EventType.NewDirectionWarning: _hud.Toast((e.B == 1 ? "Yarın gece " : "Bu gece ") + "zombiler " + DirectionName((Direction)e.A) + " da gelecek!", true); break;
                    case EventType.PhaseChanged: PhaseChanged((Phase)e.A); break;
                }
            }
            q.Clear();
        }

        private void ShotFired(in GameEvent e)
        {
            var hero = _w.FindHero(e.A); if (hero == null || !_heroViews.TryGetValue(e.A, out var v)) return; var g = _w.Weapon(hero); v.OnShot(); _sound.Play(ShotSound(hero.Item, g), WorldView.V(e.From)); if (g.ProjectileSpeed > 0) return;
            var to = WorldView.V(e.To, 1f); _fx.Shot(v.Muzzle, to); if (g.SplashRadius > 0) for (int i = 0; i < 5; i++) { var q = Random.insideUnitCircle * g.SplashRadius; _fx.Trace(v.Muzzle, to + new Vector3(q.x, 0, q.y)); }
            Rig.Shake(g.Rate > 4 ? 0.07f : g.SplashRadius > 0 || g.Damage > 100 ? 0.28f : 0.15f); // seri atışta ekran titremesin
        }
        private static Sound ShotSound(ItemKind k, WeaponStats g) => k == ItemKind.Shotgun ? Sound.Pompali : k == ItemKind.MachineGun ? Sound.Agir : k == ItemKind.Rifle || k == ItemKind.Sniper ? Sound.Tufek : g.ProjectileSpeed > 0 ? Sound.Sapan : Sound.Tabanca;

        private void Struck(int node)
        {
            var n = _w.FindNode(node); if (n == null) return; _view.OnGather(node); var at = WorldView.V(n.Pos, 1f); if (n.Kind == NodeKind.Tree) _sound.Play(Sound.Odun, at); else if (n.Kind != NodeKind.Bush && n.Kind != NodeKind.FruitTree) _sound.Play(Sound.Kaya, at); if (n.Kind == NodeKind.Tree) _fx.Burst(at, Vector3.up, 4, new Color(0.75f, 0.55f, 0.35f), 3f, 0.13f); else if (n.Kind == NodeKind.Bush || n.Kind == NodeKind.FruitTree) _fx.Burst(at, Vector3.up, 2, new Color(0.35f, 0.6f, 0.3f), 1.5f, 0.12f); else _fx.Burst(at, Vector3.up, 4, new Color(2.5f, 1.8f, 0.8f), 4.5f, 0.07f);
        }

        private void PhaseChanged(Phase p)
        {
            if (p == Phase.Dusk) _hud.Toast("Hava kararıyor. Herkes kampa dönüyor.", true);
            if (p == Phase.Night) { _sound.Play(Sound.Gece); SetSpeed(1); _hud.CloseWindow(); Rig.Focus(WorldView.V(_w.CampCenter)); }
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
            foreach (var h in _w.Heroes) if (_heroViews.TryGetValue(h.Id, out var hv) && Near(s, hv.transform.position + Vector3.up * 0.9f, h.State == HeroState.Home ? 0.6f : 0.9f)) { SelectHero(h.Id); return; }
            if (_w.Cycle.Phase == Phase.Night) { int best = -1; float bd = float.MaxValue; for (int i = 0; i < _w.Zombies.Count; i++) { var p = WorldView.V(_w.Zombies.Pos(i), 0.9f); if (!Near(s, p, 1.6f)) continue; float d = Pixels(s, p); if (d < bd) { bd = d; best = i; } } if (best >= 0) { _w.SetPriority(_selected, _w.Zombies.Id[best]); _hud.Toast("Öncelikli hedef"); return; } }
            if (!Rig.Ground(s, out var g)) return; var at = new Vec2(g.x, g.z); var hero = _w.FindHero(_selected);
            foreach (var n in _w.Resources.Nodes) if (!n.Empty && _w.Fog.IsSeen(n.Pos) && Near(s, WorldView.V(n.Pos, 0.9f), 1.9f)) { if (hero == null) _hud.Toast("Önce bir adam seç."); else Report(_w.AssignGather(hero.Id, n.Id)); return; }
            if (hero != null && (!_w.Fog.IsSeen(at) || NearSurvivor(at))) { Report(_w.AssignExplore(hero.Id, at)); return; }
            int id = _w.Grid.At(at); var built = id > 0 ? _w.Grid.Find(id) : null; if (built != null && built.Kind != StructureKind.Wall) { _hud.OpenStructure(built); return; }
            bool camp = _w.InCamp(at); if (camp && (hero == null || !_w.CanStand(at) && !hero.OnJob)) { _hud.OpenCamp(); return; } // çadıra ya da kimse seçili değilken kampa dokunma
            if (hero == null) return;
            if (camp && hero.OnJob) _w.Recall(hero.Id); if (!camp || _w.CanStand(at)) SetPost(hero, at);
        }

        /// <summary>Seçili karakterin nöbet yerini dokunulan noktaya taşır.</summary>
        private void SetPost(Hero h, Vec2 at)
        {
            var r = _w.SetPost(h.Id, at); if (r != AssignResult.Ok) { _hud.Toast(r == AssignResult.NoPath ? "Oraya yol yok. Surda bir kapı aç." : r == AssignResult.NotNow ? "Şu an yer değiştiremez." : "Orada durulmaz.", true, "nobet"); return; }
            _post.Point(h.Id); _sound.Play(Sound.Darbe, WorldView.V(h.Post), 0.35f); bool inside = _w.InCamp(h.Post); _hud.Toast($"{Name(h.Id)} {(h.OnJob ? "işi bitince " : "")}{(inside ? "kampın içinde" : "dışarıda")} nöbet tutacak{(inside ? "." : ": telin dışında zombiler ona saldırabilir.")}", false, "nobet"); _selected = 0;
        }
        private bool _postHint;
        private bool NearSurvivor(Vec2 p) { foreach (var x in _w.Survivors) if (!x.Joined && Vec2.Distance(x.Pos, p) < 4f) return true; return false; }
        private float Pixels(Vector2 s, Vector3 w) => Vector2.Distance(s, Rig.Camera.WorldToScreenPoint(w));
        private bool Near(Vector2 s, Vector3 w, float meters) { float px = Vector2.Distance(Rig.Camera.WorldToScreenPoint(w), Rig.Camera.WorldToScreenPoint(w + Vector3.right * meters)); return Pixels(s, w) < Mathf.Max(px, Screen.dpi * 0.15f); }
        private void Report(AssignResult r) { if (r == AssignResult.NotNow) _hud.Toast("Şimdi işe gidilmez.", true); else if (r == AssignResult.Injured) _hud.Toast("Yaralı, bugün dinlenmeli.", true); else if (r == AssignResult.StorageFull) _hud.Toast("Depoda buna yer yok.", true); else if (r == AssignResult.Invalid) _hud.Toast("Burada toplanacak bir şey kalmadı.", true); }

        // ---- Arayüz istekleri ----

        public void SelectHero(int id)
        {
            if (_selected == id) { var h = _w.FindHero(id); if (h != null) _hud.OpenHeroes(id); return; } _selected = id; if (_postHint) return;
            _postHint = true; _hud.Toast("Nöbet yerini seçmek için yere dokun: kampın içi ya da dışı.", false, "nobet"); // oyun açılışında bir kez
        }
        public void SkipDay() => _w.SkipToDusk();
        public void SkipNight() => _w.SkipToDawn();
        public void NextDay() { _w.StartDay(); SetSpeed(_daySpeed); }

        // Gündüz 6, gece 4 dakika sürer; oyuncu hızlandırabilir. Gece 1x başlar, sabah gündüzün son hızına döner.
        private static readonly int[] Speeds = { 1, 2, 5, 10 }; private int _speed = 1, _daySpeed = 1;
        public void NextSpeed() { SetSpeed(Speeds[(System.Array.IndexOf(Speeds, _speed) + 1) % Speeds.Length]); if (_w.Cycle.Phase == Phase.Day) _daySpeed = _speed; }
        private void SetSpeed(int s) { _speed = s; _hud.SetSpeed(s); if (!_autopilot) Time.timeScale = s; }
        public void UpgradeHero(int hero, HeroUpgrade u) => Tell(_w.UpgradeHero(hero, u));
        public void BuyItem(ItemKind k) { var r = _w.BuyItem(k); if (r == BuildResult.Ok) { _sound.Play(Sound.Altin); _hud.Toast(_config.Item(k).Name + " alındı. Karakterler'den birine ver."); } else Tell(r); }
        public void GiveItem(int hero, ItemKind k) => Tell(_w.GiveItem(hero, k));
        private void Tell(BuildResult r) { if (r != BuildResult.Ok) _hud.Toast(r == BuildResult.NotNow ? "Şimdi yapılamaz." : r == BuildResult.Locked ? "Seviyen henüz yetmiyor." : BuildController.Explain(r), true); }
        public void UpgradeCamp() => _w.UpgradeCamp();
        public void RepairCamp() => _w.RepairCamp();
        public void Craft(ToolKind kind, int tier, Tool upgrade) => _w.Tools.Craft(kind, tier, upgrade);
        public void ToggleBuild()
        {
            if (_build != null) { _build.Dispose(); _build = null; _w.Builder.Close(); _hud.SetBuild(false, ""); return; }
            if (!_w.Builder.Open()) { _hud.Toast(BuildController.Explain(BuildResult.NotNow)); return; } _hud.CloseWindow(); _selected = 0; _build = new BuildController(_w, Rig, Assets, _view, transform) { Placed = OnPlaced };
            Rig.Focus(WorldView.V(_w.CampCenter) + Vector3.right * (Rig.ZoomDistance * 0.16f)); // panel sağı örtünce kamp boş kalan yerin ortasında durur
        }
        private void OnPlaced(BuildResult r, Vec2 at) { if (r != BuildResult.Ok) return; Buzz(); _sound.Play(Sound.Odun, WorldView.V(at)); _fx.Burst(WorldView.V(at, 0.3f), Vector3.up, 12, new Color(0.6f, 0.52f, 0.38f), 3f, 0.2f); Events(); }
        public void PickBuild(BuildItem? item) => _build?.Pick(item);
        public void CarryBuild(BuildItem item, Vector2 screen, bool over) => _build?.Carry(item, screen, over);
        public void DropBuild(BuildItem item, bool over) => _build?.Drop(item, over);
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
            _w.CampHp = _w.CampMaxHp; if (_w.Cycle.Phase != Phase.Night) return; float a;
            while (_w.Zombies.Count < _quality.ZombieCap) { a = _stressRng.Range(0f, 6.283f); float d = _stressRng.Range(25f, 45f); _w.Zombies.Add(ZombieKind.Walker, new Vec2(Mathf.Clamp(50 + d * Mathf.Cos(a), 1, 159), 60 + d * Mathf.Sin(a)), 40, 1, _stressRng.NextFloat() * 10); }
        }
    }
}

using System;
using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    public enum Phase { Day, Dusk, Night, Dawn }

    public sealed class DayCycle
    {
        public Phase Phase = Phase.Day;
        /// <summary>Kaçıncı gece hazırlanıyor. Kayıpta artmaz (D5).</summary>
        public int Night = 1;
        /// <summary>Geçen toplam gün; kayıp günleri de sayar.</summary>
        public int Day = 1;
        public float Elapsed;
        public bool LostLastNight;
    }

    /// <summary>
    /// Oyunun bütün durumu ve sabit adımı. Görüntü bunu okur, yalnız komut yöntemleriyle değiştirir.
    /// </summary>
    public sealed class World
    {
        public const float Tick = 1f / 30f;
        private const float ZombieReach = 0.9f, FenceGap = 0.45f, HeroGap = 0.8f;

        public readonly GameConfig Config; public readonly Rng Rng; public readonly EventQueue Events = new EventQueue();
        public readonly DayCycle Cycle = new DayCycle();
        public readonly BuildGrid Grid; public readonly PathFinder Paths; public readonly FlowField Flow;
        public readonly ZombieStore Zombies; public readonly SpatialGrid ZGrid; public readonly WaveSpawner Waves;
        public readonly ProjectileStore Projectiles = new ProjectileStore();
        public readonly List<Hero> Heroes = new List<Hero>(6); public readonly HeroSystem HeroSystem;
        public readonly Wallet Wallet = new Wallet(); public readonly Storage Storage = new Storage(); public readonly PlayerLevel Level;
        public readonly ToolRack Tools; public readonly ResourceMap Resources; public readonly FogOfWar Fog;
        public readonly List<Survivor> Survivors = new List<Survivor>();
        public readonly Builder Builder;
        public ICrowdKernels Kernels = new ManagedCrowdKernels();

        public int CampLevel = 1; public float CampHp;
        public bool Paused, FireBurning;
        public int NightKills;
        /// <summary>Oyunun başından beri; mağaza görevleri sayar.</summary>
        public int TotalKills, TotalWood;
        public float CampMaxHp => Config.CampLevels[CampLevel - 1].Hp;
        public Vec2 CampCenter => new Vec2(Config.Map.CampX, Config.Map.CampY);
        public bool TimeStopped => Paused || Builder.IsOpen;
        internal int NextHeroId = 1;

        public readonly Difficulty Difficulty; private readonly float _zombieDamage;

        public World(GameConfig config, ulong seed, int zombieCapacity = 1000, Difficulty difficulty = Difficulty.Normal)
        {
            Config = config; Rng = new Rng(seed); Difficulty = difficulty; var level = config.DifficultyOf(difficulty); _zombieDamage = level.ZombieDamage;
            Grid = new BuildGrid(config.Map); Paths = new PathFinder(Grid, config.Map); Flow = new FlowField(Grid, config.Build.PathCostPerHp);
            Zombies = new ZombieStore(zombieCapacity); ZGrid = new SpatialGrid(config.Map.Width, config.Map.Height, zombieCapacity);
            Waves = new WaveSpawner(config, Rng) { HpScale = level.ZombieHp }; Level = new PlayerLevel(config); Tools = new ToolRack(this);
            Resources = new ResourceMap(config, Rng); Fog = new FogOfWar(config.Map); HeroSystem = new HeroSystem(this); Builder = new Builder(this);
            Storage.Capacity = config.CampLevels[0].Storage; CampHp = CampMaxHp;
            Tools.Tools.Add(new Tool { Kind = ToolKind.Axe }); Tools.Tools.Add(new Tool { Kind = ToolKind.Pickaxe });
            foreach (var s in config.Survivors)
            {
                var spot = s.Spots[Rng.Range(0, s.Spots.Length)]; // tür kapalı olsa da çekilir; dizilim kararlı kalır
                if (s.Enabled) Survivors.Add(new Survivor { Hero = s.Hero, FromDay = s.FromDay, Pos = new Vec2(spot[0], spot[1]) });
            }
            Refund(level.Start); Storage.Add(ResourceKind.Food, level.StartFood);
            var first = AddHero(HeroKind.Pistol, CampCenter); first.Pos = first.Prev = first.Post;
            Flow.Update(); CheckQuests(true);
        }

        // ---- Sorgular ----

        public ResourceNode? FindNode(int id) => id >= 0 && id < Resources.Nodes.Count ? Resources.Nodes[id] : null;
        public Hero? FindHero(int id) { foreach (var h in Heroes) if (h.Id == id) return h; return null; }
        public Vec2 Door => Config.Map.Door;
        public float DistanceToCamp(Vec2 p)
        {
            float dx = Math.Max(0, Math.Abs(p.X - Config.Map.CampX) - Config.Map.CampHalf), dy = Math.Max(0, Math.Abs(p.Y - Config.Map.CampY) - Config.Map.CampHalf);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
        public bool InCamp(Vec2 p) => Config.Map.InCamp(p);
        /// <summary>Telin dışında ve ayakta: zombiler saldırabilir. Kapıda yük boşaltan korunur.</summary>
        public bool Exposed(Hero h) => h.State != HeroState.Down && h.State != HeroState.Unloading && !InCamp(h.Pos);
        public Vec2 FirePosition => Config.Map.Fire;
        /// <summary>Ateşin çevresindeki yeri; herkesinki ayrıdır.</summary>
        public Vec2 FireSeat(Hero h) { double a = (h.Id % 6) * Math.PI / 3; return FirePosition + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * 1.6f; }

        // ---- Nöbet yeri ----

        /// <summary>Burada durulabilir mi? Yapı, çadır ve ateşin üstü olmaz.</summary>
        public bool CanStand(Vec2 p)
        {
            if (p.X < 0.5f || p.Y < 0.5f || p.X > Config.Map.Width - 0.5f || p.Y > Config.Map.Height - 0.5f || Vec2.Distance(p, FirePosition) < 0.9f) return false;
            int x = (int)p.X, y = (int)p.Y, v = Grid.At(x, y); return v == BuildGrid.CampCell ? !Config.Map.InTent(x, y) : v == BuildGrid.Free;
        }
        private bool PostFree(Vec2 p, Hero? me) { foreach (var o in Heroes) if (o != me && Vec2.Distance(o.Post, p) < HeroGap) return false; return CanStand(p); }
        /// <summary>Telin tam üstüne basılmaz: nokta hangi yandaysa o yana biraz çekilir.</summary>
        private Vec2 OffFence(Vec2 p)
        {
            var m = Config.Map; float h = m.CampHalf;
            if (InCamp(p)) return new Vec2(Math.Max(m.CampX - h + FenceGap, Math.Min(m.CampX + h - FenceGap, p.X)), Math.Max(m.CampY - h + FenceGap, Math.Min(m.CampY + h - FenceGap, p.Y)));
            float dx = p.X - m.CampX, dy = p.Y - m.CampY; if (DistanceToCamp(p) >= FenceGap) return p;
            return Math.Abs(dx) > Math.Abs(dy) ? new Vec2(m.CampX + Math.Sign(dx) * (h + FenceGap), p.Y) : new Vec2(p.X, m.CampY + Math.Sign(dy) * (h + FenceGap));
        }
        private readonly List<Vec2> _probe = new List<Vec2>();

        /// <summary>Nöbet yerini seçer. Yer doluysa hemen yanına kayar.</summary>
        public AssignResult SetPost(int heroId, Vec2 at)
        {
            var h = FindHero(heroId); if (h == null || h.State == HeroState.Down) return AssignResult.NotNow;
            var p = OffFence(at); bool inside = InCamp(p);
            if (!CanStand(p) || !Fog.IsSeen(p)) return AssignResult.Invalid;
            for (int i = 0; !PostFree(p, h); i++) { if (i == 8) return AssignResult.Invalid; double a = i * Math.PI / 4; var q = OffFence(at + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (HeroGap + 0.1f)); if (InCamp(q) == inside) p = q; }
            if (!Paths.Find(Door, p, _probe)) return AssignResult.NoPath;
            h.Post = p; HeroSystem.PostChanged(h); return AssignResult.Ok;
        }
        /// <summary>Kampın içindeki ilk boş nöbet yeri.</summary>
        private Vec2 CampPost(Hero? me)
        {
            foreach (var x in Config.Map.Posts) { var p = CampCenter + new Vec2(x[0], x[1]); if (PostFree(p, me)) return p; }
            return CampCenter + new Vec2(Config.Map.Posts[0][0], Config.Map.Posts[0][1]);
        }

        // ---- Atölye ve depolar ----

        public bool Has(StructureKind k) => Grid.Count(k) > 0;
        /// <summary>Bileme taşı ve silah tezgâhının herkese verdiği çarpan.</summary>
        public float GatherFactor { get; private set; } = 1f;
        public float DamageFactor { get; private set; } = 1f;
        /// <summary>Yapılar değişince çağrılır: depo yerini ve çarpanları yeniden sayar, üstüne yapı gelen nöbet yerini kampa alır.</summary>
        internal void RefreshBuildings()
        {
            Array.Clear(Storage.Extra, 0, Storage.Extra.Length); GatherFactor = DamageFactor = 1f;
            foreach (var s in Grid.Structures)
            {
                if (!GameConfig.IsBuilding(s.Kind)) continue; var c = Config.Building(s.Kind); Storage.Extra[(int)c.Resource] += c.Capacity;
                if (s.Kind == StructureKind.Grindstone) GatherFactor += c.Bonus; else if (s.Kind == StructureKind.WeaponBench) DamageFactor += c.Bonus;
            }
            foreach (var h in Heroes) if (!CanStand(h.Post)) { h.Post = CampPost(h); HeroSystem.PostChanged(h); }
        }
        /// <summary>Elindeki silah: verilen eşya, yoksa karakterin kendi silahı.</summary>
        public WeaponStats Weapon(Hero h) => h.Item == ItemKind.None ? (WeaponStats)Config.Hero(h.Kind) : Config.Item(h.Item);
        public int BagSize(Hero h) => Config.Hero(h.Kind).Bag + Config.HeroUpgrades.BagStep * h.BagLevel;
        /// <summary>Çantaya bu kaynaktan kaç tane sığar.</summary>
        public int BagCapacity(Hero h, NodeKind k) => Math.Max(1, (int)(BagSize(h) / Config.Node(k).Weight + 0.001f));
        /// <summary>Çantanın doluluğu, 0-1.</summary>
        public float BagFill(Hero h) => h.Cargo <= 0 ? 0f : Math.Min(1f, h.Cargo / (float)BagCapacity(h, h.CargoKind));
        public float MaxHpOf(Hero h) => Config.Hero(h.Kind).Hp * (1f + Config.HeroUpgrades.HpStep * h.HpLevel);
        public float FireRate(Hero h) => Weapon(h).Rate * (1f + Config.WeaponUpgrades.RateStep * h.RateLevel)
            * (Cycle.Phase == Phase.Night && !FireBurning ? Config.HeroRules.NoFireRateFactor : 1f);
        public float ShotDamage(Hero h) => Weapon(h).Damage * (1f + Config.WeaponUpgrades.DamageStep * h.DamageLevel) * DamageFactor;
        /// <summary>Zengin damar: maden her 5 günde bir 2,2 kat değerlenir ve öyle kalır.</summary>
        public float GoldVeinFactor() => (float)Math.Pow(Config.Map.RichVeinFactor, (Cycle.Night - 1) / Config.Map.RichVeinEvery);

        // ---- Ödeme ----

        public bool CanPay(Cost c) => Storage.Has(c) && Wallet.Gold >= c.Gold;
        public bool TryPay(Cost c) { if (!CanPay(c)) return false; Storage.Take(c); Wallet.SpendGold(c.Gold); return true; }
        public void Refund(Cost c) { Storage.Add(ResourceKind.Wood, c.Wood); Storage.Add(ResourceKind.Stone, c.Stone); Storage.Add(ResourceKind.Iron, c.Iron); Wallet.AddGold(c.Gold); }

        // ---- Komutlar ----

        public AssignResult AssignGather(int heroId, int nodeId) { var h = FindHero(heroId); return h == null ? AssignResult.Invalid : HeroSystem.Assign(h, new Job { Kind = JobKind.Gather, NodeId = nodeId }); }
        public AssignResult AssignExplore(int heroId, Vec2 p) { var h = FindHero(heroId); return h == null ? AssignResult.Invalid : HeroSystem.Assign(h, new Job { Kind = JobKind.Explore, Point = p }); }
        public void Recall(int heroId) { var h = FindHero(heroId); if (h != null) HeroSystem.Recall(h); }
        /// <summary>Hava kararınca kendiliğinden çalışır; oyuncunun çağırması gerekmez.</summary>
        public void RecallAll() { foreach (var h in Heroes) HeroSystem.Recall(h); }

        public bool SetPriority(int heroId, int zombieId)
        {
            if (Zombies.IndexOf(zombieId) < 0) return false;
            if (heroId == 0) { foreach (var h in Heroes) h.PriorityTarget = zombieId; return true; }
            var x = FindHero(heroId); if (x == null) return false; x.PriorityTarget = zombieId; return true;
        }

        public BuildResult RepairCamp()
        {
            if (Cycle.Phase == Phase.Night || Cycle.Phase == Phase.Dusk) return BuildResult.NotNow;
            if (CampHp >= CampMaxHp) return BuildResult.Invalid;
            if (!TryPay(new Cost(Config.Camp.RepairWood, 0, 0, 0))) return BuildResult.NotEnough;
            CampHp = Math.Min(CampMaxHp, CampHp + Config.Camp.RepairHp); return BuildResult.Ok;
        }

        public BuildResult UpgradeCamp()
        {
            if (Cycle.Phase == Phase.Night || Cycle.Phase == Phase.Dusk) return BuildResult.NotNow;
            if (CampLevel >= Config.CampLevels.Count) return BuildResult.Invalid;
            var next = Config.CampLevels[CampLevel];
            if (Cycle.Night < next.MinNight) return BuildResult.Locked;
            if (!TryPay(next.Cost)) return BuildResult.NotEnough;
            float gain = next.Hp - CampMaxHp; CampLevel++; CampHp += gain; Storage.Capacity = next.Storage;
            Events.Add(EventType.CampUpgraded, CampLevel); return BuildResult.Ok;
        }

        private int[] UpgradeCosts(HeroUpgrade u) => u == HeroUpgrade.Hp ? Config.HeroUpgrades.HpCosts : u == HeroUpgrade.Bag ? Config.HeroUpgrades.BagCosts : Config.WeaponUpgrades.Costs;
        public static int UpgradeLevel(Hero h, HeroUpgrade u) => u == HeroUpgrade.Damage ? h.DamageLevel : u == HeroUpgrade.Rate ? h.RateLevel : u == HeroUpgrade.Hp ? h.HpLevel : h.BagLevel;
        public int MaxUpgradeLevel(HeroUpgrade u) => UpgradeCosts(u).Length;
        /// <summary>Sıradaki seviyenin altını; en üstteyse 0.</summary>
        public int UpgradeCost(Hero h, HeroUpgrade u) { var c = UpgradeCosts(u); int l = UpgradeLevel(h, u); return l < c.Length ? c[l] : 0; }
        private bool Dark => Cycle.Phase == Phase.Night || Cycle.Phase == Phase.Dusk;

        public BuildResult UpgradeHero(int heroId, HeroUpgrade u)
        {
            var h = FindHero(heroId); if (h == null) return BuildResult.Invalid;
            if (Dark) return BuildResult.NotNow;
            int cost = UpgradeCost(h, u);
            if (cost == 0) return BuildResult.LimitReached;
            if (!Wallet.SpendGold(cost)) return BuildResult.NotEnough;
            switch (u)
            {
                case HeroUpgrade.Damage: h.DamageLevel++; break;
                case HeroUpgrade.Rate: h.RateLevel++; break;
                case HeroUpgrade.Bag: h.BagLevel++; break;
                default: h.HpLevel++; float old = h.MaxHp; h.MaxHp = MaxHpOf(h); h.Hp += h.MaxHp - old; break;
            }
            Events.Add(EventType.WeaponUpgraded, h.Id, (int)u); return BuildResult.Ok;
        }

        // ---- Eşya ----

        /// <summary>Depoda bekleyen eşya sayısı, ItemKind sırasıyla.</summary>
        public readonly int[] ItemStock = new int[Enum.GetValues(typeof(ItemKind)).Length];

        /// <summary>Atlatılan gece sayısı. Kaybedilen gece sayılmaz.</summary>
        public int NightsWon => Cycle.Night - 1 + (Cycle.Phase == Phase.Dawn && !Cycle.LostLastNight ? 1 : 0);
        /// <summary>Silahın görevinde gelinen yer, en çok hedef kadar. Hiçbiri azalmaz: açılan silah açık kalır.</summary>
        public int QuestProgress(ItemKind k)
        {
            var c = Config.Item(k); int n = 0;
            switch (c.Quest)
            {
                case QuestKind.Kills: n = TotalKills; break; case QuestKind.Wood: n = TotalWood; break; case QuestKind.Nights: n = NightsWon; break;
                case QuestKind.BloodMoons: foreach (int b in Config.Wave.BloodMoonNights) if (b <= NightsWon) n++; break;
            }
            return Math.Min(n, c.Goal);
        }
        public bool ItemOpen(ItemKind k) => k != ItemKind.None && QuestProgress(k) >= Config.Item(k).Goal;
        private readonly bool[] _open = new bool[Enum.GetValues(typeof(ItemKind)).Length];
        /// <summary>Görevi yeni biten silahları bir kez haber verir. silent: kayıttan açılırken haber verilmez.</summary>
        internal void CheckQuests(bool silent = false)
        {
            foreach (var c in Config.Items) if (!_open[(int)c.Kind] && ItemOpen(c.Kind)) { _open[(int)c.Kind] = true; if (!silent) Events.Add(EventType.ItemUnlocked, (int)c.Kind); }
        }

        /// <summary>Mağazadan silah alır; depoya girer.</summary>
        public BuildResult BuyItem(ItemKind k)
        {
            if (k == ItemKind.None) return BuildResult.Invalid;
            if (Dark) return BuildResult.NotNow;
            if (!ItemOpen(k)) return BuildResult.Locked;
            if (!TryPay(Config.Item(k).Cost)) return BuildResult.NotEnough;
            ItemStock[(int)k]++; return BuildResult.Ok;
        }

        /// <summary>Depodaki eşyayı verir, eskisi depoya döner. None: eşyayı geri alır. Karakter işte olmamalı.</summary>
        public BuildResult GiveItem(int heroId, ItemKind k)
        {
            var h = FindHero(heroId); if (h == null || h.Item == k) return BuildResult.Invalid;
            if (Dark || h.State != HeroState.Home) return BuildResult.NotNow;
            if (k != ItemKind.None) { if (ItemStock[(int)k] <= 0) return BuildResult.NotEnough; ItemStock[(int)k]--; }
            if (h.Item != ItemKind.None) ItemStock[(int)h.Item]++;
            h.Item = k; h.Ammo = Weapon(h).Magazine; h.ReloadLeft = h.ShotTimer = 0; return BuildResult.Ok;
        }

        /// <summary>Şafak özetini kapatır, yeni günü başlatır.</summary>
        public bool StartDay()
        {
            if (Cycle.Phase != Phase.Dawn) return false;
            Cycle.Day++; if (!Cycle.LostLastNight) Cycle.Night++;
            SetPhase(Phase.Day); Resources.NewDay(Cycle.Day);
            foreach (var h in Heroes) if (h.State != HeroState.Down && !h.OnJob && h.State != HeroState.Unloading) HeroSystem.GoHome(h); // yolda kalan yükünü getirmeye devam eder
            WelcomeWaiting();
            foreach (var s in Survivors) if (!s.Found && s.FromDay == Cycle.Day) Events.Add(EventType.SurvivorWaiting, (int)s.Hero, 0, 0, s.Pos);
            return true;
        }

        /// <summary>Hazır olan oyuncu gündüzü beklemeden bitirebilir.</summary>
        public void SkipToDusk() { if (Cycle.Phase == Phase.Day) Cycle.Elapsed = Config.Day.DaySeconds; }

        /// <summary>Bu gece gelecek ve sahnede zombi kalmadı.</summary>
        public bool NightClear => Cycle.Phase == Phase.Night && Waves.Done && Zombies.Count == 0;
        /// <summary>Son zombi de öldüyse oyuncu sabahı beklemeyebilir.</summary>
        public void SkipToDawn() { if (NightClear) Cycle.Elapsed = Config.Day.NightSeconds; }

        /// <summary>Oyun saati, gece yarısından beri dakika. Gün 06:00'da başlar; gündüz ve gece aynı hızla akar, zombi bitmeden 06:00 olmaz.</summary>
        public int ClockMinutes
        {
            get
            {
                var d = Config.Day; if (Cycle.Phase == Phase.Dawn) return 360; float at = Cycle.Elapsed; if (Cycle.Phase != Phase.Day) at += d.DaySeconds; if (Cycle.Phase == Phase.Night) at += d.DuskSeconds;
                return (360 + Math.Min(1439, (int)(at * 1440f / (d.DaySeconds + d.DuskSeconds + d.NightSeconds) + 0.001f))) % 1440;
            }
        }

        // ---- Adım ----

        public void Step(float dt = Tick)
        {
            if (TimeStopped) return;
            for (int i = 0; i < Zombies.Count; i++) { Zombies.PrevX[i] = Zombies.X[i]; Zombies.PrevY[i] = Zombies.Y[i]; }
            Flow.Update(4000);
            if (Cycle.Phase == Phase.Day || Cycle.Phase == Phase.Dusk) Tools.Step(dt);
            StepPhase(dt);
            ZGrid.Build(Zombies.X, Zombies.Y, Zombies.Count);
            HeroSystem.Step(dt);
            if (Zombies.Count > 0 || Projectiles.Count > 0) { StepProjectiles(dt); StepZombies(dt); Reap(); }
        }

        private void StepPhase(float dt)
        {
            Cycle.Elapsed += dt;
            switch (Cycle.Phase)
            {
                case Phase.Day: if (Cycle.Elapsed >= Config.Day.DaySeconds) { SetPhase(Phase.Dusk); RecallAll(); foreach (var h in Heroes) if (h.State == HeroState.Home) HeroSystem.Stand(h, HeroState.ByFire); } break;
                case Phase.Dusk: if (Cycle.Elapsed >= Config.Day.DuskSeconds) BeginNight(); break;
                case Phase.Night:
                    Waves.Step(dt, Zombies);
                    if (CampHp <= 0) EndNight(true); else if (NightClear && Cycle.Elapsed >= Config.Day.NightSeconds) EndNight(false); // zombi kaldıysa sabah olmaz
                    break;
            }
        }

        private void SetPhase(Phase p) { Cycle.Phase = p; Cycle.Elapsed = 0; Events.Add(EventType.PhaseChanged, (int)p, Cycle.Night); }

        private void BeginNight()
        {
            // Odun yetiyorsa ateş kendiliğinden yanar.
            FireBurning = Storage.Take(ResourceKind.Wood, Config.HeroRules.FireWood);
            Events.Add(FireBurning ? EventType.FireLit : EventType.FireMissing);
            foreach (var h in Heroes)
            {
                if (h.OnJob || h.State == HeroState.Down) continue;
                bool ate = Storage.Take(ResourceKind.Food, Config.HeroRules.FoodPerHero);
                h.Hp = Math.Max(h.Hp, ate ? h.MaxHp : h.MaxHp * Config.HeroRules.HungryHpFactor);
                Events.Add(ate ? EventType.DinnerServed : EventType.DinnerMissing, h.Id);
            }
            NightKills = 0; Wallet.BeginNight(); SetPhase(Phase.Night); Waves.Begin(Cycle.Night);
            foreach (var h in Heroes) if (h.State == HeroState.ByFire || h.State == HeroState.Home) HeroSystem.Guard(h);
        }

        private void EndNight(bool lost)
        {
            Cycle.LostLastNight = lost; Waves.Stop();
            if (lost) { Zombies.Clear(); Projectiles.Count = 0; Wallet.LoseHalfOfNight(); CampHp = CampMaxHp * Config.Camp.LostHp; Events.Add(EventType.CampDestroyed); }
            else CampHp = Math.Min(CampMaxHp, CampHp + CampMaxHp * Config.Camp.DawnHeal);
            FireBurning = false; SetPhase(Phase.Dawn); CheckQuests();
            foreach (var h in Heroes)
            {
                h.Injured = false; h.PriorityTarget = 0;
                if (h.State == HeroState.Down)
                {
                    h.Injured = true; h.Hp = h.MaxHp * Config.HeroRules.HungryHpFactor;
                    h.Pos = h.Prev = CampPost(h); Events.Add(EventType.HeroRecovered, h.Id); // arkadaşları kampa taşır
                }
                else if (h.OnJob || h.State == HeroState.Unloading) continue; // sabaha çıktı: yükünü kampa kendisi getirir
                HeroSystem.GoHome(h);
            }
            var dir = Waves.NewDirectionTomorrow(lost ? Cycle.Night - 1 : Cycle.Night);
            if (Waves.NewDirectionTomorrow(Cycle.Night + (lost ? 0 : 1)) is Direction soon) Events.Add(EventType.NewDirectionWarning, (int)soon, 1);
            else if (dir.HasValue) Events.Add(EventType.NewDirectionWarning, (int)dir.Value, 0);
        }

        // ---- Mahsurlar ----

        internal void CheckSurvivors(Hero finder)
        {
            foreach (var s in Survivors)
            {
                if (s.Found || Vec2.Distance(s.Pos, finder.Pos) > 4f) continue;
                s.Found = true;
                if (Heroes.Count < Level.Limits.Heroes)
                {
                    s.Joined = true; var h = AddHero(s.Hero, s.Pos); Events.Add(EventType.SurvivorFound, h.Id, 1, 0, s.Pos);
                    HeroSystem.Recall(finder); h.State = HeroState.Returning; // birlikte dönerler
                }
                else Events.Add(EventType.SurvivorFound, 0, 0, 0, s.Pos); // yer yok: işaretli kalır, sonra gelir
                return;
            }
        }

        private void WelcomeWaiting()
        {
            foreach (var s in Survivors)
                if (s.Found && !s.Joined && Heroes.Count < Level.Limits.Heroes)
                { s.Joined = true; var h = AddHero(s.Hero, Door); Events.Add(EventType.HeroJoined, h.Id); }
        }

        public Hero AddHero(HeroKind kind, Vec2 pos)
        {
            var c = Config.Hero(kind);
            var h = new Hero { Id = NextHeroId++, Kind = kind, Pos = pos, Prev = pos, Post = CampPost(null), Hp = c.Hp, MaxHp = c.Hp, Ammo = c.Magazine };
            Heroes.Add(h); return h;
        }

        // ---- Savaş ----

        public void HitZombie(int i, float damage, float stun, Vec2 from, bool ignoreArmor = false)
        {
            if (Zombies.Hp[i] <= 0) return;
            float d = Config.Zombies[Zombies.Kind[i]].Armor; d = Damage.AfterArmor(damage, d, Config.HeroRules.ArmorMinFactor, ignoreArmor);
            Zombies.Hp[i] -= d; Zombies.Flash[i] = 0.12f; if (stun > Zombies.Stun[i]) Zombies.Stun[i] = stun;
            Events.Add(EventType.ZombieHit, Zombies.Id[i], 0, d, from, Zombies.Pos(i));
        }

        /// <summary>Dairenin içindeki herkese tam hasar verir.</summary>
        public void HitArea(Vec2 at, float radius, float damage, float stun, Vec2 from) { for (int z = 0; z < Zombies.Count; z++) if (Vec2.DistanceSq(Zombies.Pos(z), at) <= radius * radius) HitZombie(z, damage, stun, from); }

        private void StepProjectiles(float dt)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                Projectiles.Age[i] += dt; if (Projectiles.Age[i] < Projectiles.Life[i]) continue;
                var at = Projectiles.To[i]; float splash = Projectiles.Splash[i];
                if (splash > 0) HitArea(at, splash, Projectiles.Damage[i], Projectiles.Stun[i], Projectiles.From[i]);
                else { int z = ZGrid.Nearest(Zombies, at, 0.9f); if (z >= 0) HitZombie(z, Projectiles.Damage[i], Projectiles.Stun[i], Projectiles.From[i]); }
                Events.Add(EventType.ProjectileLanded, (int)Projectiles.Kind[i], (int)Projectiles.Item[i], splash, Projectiles.From[i], at);
                Projectiles.RemoveAt(i);
            }
        }

        private readonly List<Hero> _prey = new List<Hero>(6);
        private void StepZombies(float dt)
        {
            Kernels.Separate(Zombies, ZGrid);
            var z = Zombies; float sight = Config.HeroRules.ZombieSightRange; _prey.Clear(); foreach (var h in Heroes) if (Exposed(h)) _prey.Add(h);
            for (int i = 0; i < z.Count; i++)
            {
                if (z.Hp[i] <= 0) continue;
                var cfg = Config.Zombies[z.Kind[i]]; var p = z.Pos(i);
                if (z.Flash[i] > 0) z.Flash[i] -= dt;
                if (z.AttackTimer[i] > 0) z.AttackTimer[i] -= dt;
                z.Attacking[i] = false;
                if (z.Stun[i] > 0) { z.Stun[i] -= dt; Slide(i, z.PushX[i], z.PushY[i]); continue; }

                Vec2 dir = default; bool chasing = false;
                Hero? prey = null; float best = sight * sight;
                foreach (var h in _prey) { if (h.State == HeroState.Down) continue; float d = Vec2.DistanceSq(h.Pos, p); if (d < best) { best = d; prey = h; } }
                if (prey != null)
                {
                    if (best <= ZombieReach * ZombieReach) { Attack(i, cfg, prey.Pos); if (z.AttackTimer[i] == cfg.AttackInterval) HurtHero(prey, cfg.Damage * _zombieDamage * z.Mult[i]); Slide(i, z.PushX[i], z.PushY[i]); continue; }
                    dir = (prey.Pos - p).Normalized; chasing = Grid.At(p + dir) == BuildGrid.Free; // arada sur varsa sürüyle gider
                }
                if (!chasing)
                {
                    if (DistanceToCamp(p) <= ZombieReach)
                    {
                        Attack(i, cfg, CampCenter);
                        if (z.AttackTimer[i] == cfg.AttackInterval) { float d = cfg.Damage * _zombieDamage * z.Mult[i]; CampHp -= d; Events.Add(EventType.CampDamaged, z.Id[i], 0, d, p); }
                        Slide(i, z.PushX[i], z.PushY[i]); continue;
                    }
                    int cx = (int)p.X, cy = (int)p.Y;
                    if (ClearToCamp(p, z.Id[i], out var straight)) dir = straight;
                    else if (Flow.Next(cx, cy, out int nx, out int ny))
                    {
                        int id = Grid.At(nx, ny);
                        if (id > 0)
                        {
                            var s = Grid.Find(id)!; Attack(i, cfg, s.Center);
                            if (z.AttackTimer[i] == cfg.AttackInterval) HurtStructure(s, cfg.Damage * _zombieDamage * z.Mult[i]);
                            Slide(i, z.PushX[i], z.PushY[i]); continue;
                        }
                        // Birkaç kare ileriye bakmak, kare kare zikzakı yumuşatır.
                        for (int k = 0; k < 3 && Flow.Next(nx, ny, out int ax, out int ay) && Grid.At(ax, ay) == BuildGrid.Free; k++) { nx = ax; ny = ay; }
                        dir = (new Vec2(nx + 0.5f, ny + 0.5f) - p).Normalized;
                    }
                    else dir = (CampCenter - p).Normalized;
                }
                z.FacingX[i] = dir.X; z.FacingY[i] = dir.Y; z.Anim[i] += cfg.Speed * dt;
                Slide(i, dir.X * cfg.Speed * dt + z.PushX[i], dir.Y * cfg.Speed * dt + z.PushY[i]);
            }
        }

        /// <summary>
        /// Önü açık zombi, kampın kendine düşen noktasına düz yürür. Böylece sürü kampın köşelerine
        /// dizilmek yerine bütün cepheye yayılır. Arada sur varsa false döner, akış alanı kullanılır.
        /// </summary>
        private bool ClearToCamp(Vec2 p, int id, out Vec2 dir)
        {
            float half = Config.Map.CampHalf * 0.85f, u = id * 0.618034f % 1f * 2f - 1f, v = id * 0.754878f % 1f * 2f - 1f;
            var d = CampCenter + new Vec2(u * half, v * half) - p; float len = d.Length; dir = d.Normalized;
            for (float t = 0.5f; t < len; t += 0.5f)
            {
                int cell = Grid.At(p + dir * t);
                if (cell == BuildGrid.CampCell) return true;
                if (cell != BuildGrid.Free) return false;
            }
            return true;
        }

        private void Attack(int i, ZombieConfig cfg, Vec2 at)
        {
            var d = (at - Zombies.Pos(i)).Normalized; Zombies.FacingX[i] = d.X; Zombies.FacingY[i] = d.Y; Zombies.Attacking[i] = true;
            if (Zombies.AttackTimer[i] <= 0) { Zombies.AttackTimer[i] = cfg.AttackInterval; Events.Add(EventType.ZombieAttack, Zombies.Id[i], 0, cfg.Damage, Zombies.Pos(i), at); }
        }

        /// <summary>Dolu kareye girmeden ilerler; çarparsa eksen eksen kayar.</summary>
        private void Slide(int i, float dx, float dy)
        {
            float x = Zombies.X[i], y = Zombies.Y[i];
            float nx = Math.Max(0.5f, Math.Min(Config.Map.Width - 0.5f, x + dx)), ny = Math.Max(0.5f, Math.Min(Config.Map.Height - 0.5f, y + dy));
            if (Grid.At((int)nx, (int)ny) == BuildGrid.Free) { Zombies.X[i] = nx; Zombies.Y[i] = ny; }
            else if (Grid.At((int)nx, (int)y) == BuildGrid.Free) Zombies.X[i] = nx;
            else if (Grid.At((int)x, (int)ny) == BuildGrid.Free) Zombies.Y[i] = ny;
        }

        private void HurtHero(Hero h, float d)
        {
            h.Hp -= d; if (h.Hp > 0) return;
            h.Hp = 0; h.State = HeroState.Down; h.Cargo = 0; h.Job = default; h.Path.Clear();
            if (h.Tool != null) { h.Tool.Holder = 0; h.Tool = null; }
            Events.Add(EventType.HeroDown, h.Id, 0, 0, h.Pos);
        }

        private void HurtStructure(Structure s, float d)
        {
            s.Hp -= d; Events.Add(EventType.StructureDamaged, s.Id, 0, d, s.Center);
            if (s.Hp > 0) return;
            Grid.Remove(s); RefreshBuildings(); Events.Add(EventType.StructureDestroyed, s.Id, (int)s.Kind, 0, s.Center); Events.Add(EventType.StructuresChanged);
        }

        /// <summary>Ölenleri siler; altın ve XP tam bu anda yazılır.</summary>
        private void Reap()
        {
            bool any = false;
            for (int i = Zombies.Count - 1; i >= 0; i--)
            {
                if (Zombies.Hp[i] > 0) continue;
                var cfg = Config.Zombies[Zombies.Kind[i]]; int gold = cfg.Gold * Zombies.Mult[i]; var p = Zombies.Pos(i);
                Wallet.AddZombieGold(gold); NightKills += Zombies.Mult[i]; TotalKills += Zombies.Mult[i];
                Events.Add(EventType.ZombieDied, Zombies.Id[i], (int)cfg.Kind, 0, p, new Vec2(Zombies.FacingX[i], Zombies.FacingY[i])); Events.Add(EventType.CoinDropped, gold, 0, gold, p);
                if (Level.Add(gold) > 0) Events.Add(EventType.LevelUp, Level.Level);
                Zombies.RemoveAt(i); any = true;
            }
            if (any) CheckQuests();
        }
    }
}

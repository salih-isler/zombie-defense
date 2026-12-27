using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace ZombieDefense.Sim
{
    public enum ResourceKind { Wood, Stone, Iron, Food }
    public enum NodeKind { Tree, Rock, Iron, Gold, Bush, FruitTree }
    public enum ToolKind { None, Axe, Pickaxe }
    public enum ZombieKind { Walker, Runner, Jumper, Spitter, Armored }
    public enum HeroKind { Pistol, Sling, Archer, Stone, Inventor, Shotgun }
    /// <summary>Karaktere verilebilen eşya. None: kendi silahı.</summary>
    public enum ItemKind { None, Rifle }
    public enum HeroUpgrade { Damage, Rate, Hp, Bag }
    /// <summary>Normal ilk sırada: zorluğu yazmayan eski kayıtlar Normal açılır.</summary>
    public enum Difficulty { Normal, Easy, Hard }
    public enum WallTier { Wood, Stone, Iron }
    public enum Direction { East, North, South, West }

    public struct Cost
    {
        public int Wood, Stone, Iron, Gold;
        public Cost(int wood, int stone, int iron, int gold) { Wood = wood; Stone = stone; Iron = iron; Gold = gold; }
        public static Cost operator *(Cost c, int k) => new Cost(c.Wood * k, c.Stone * k, c.Iron * k, c.Gold * k);
        public static Cost operator +(Cost a, Cost b) => new Cost(a.Wood + b.Wood, a.Stone + b.Stone, a.Iron + b.Iron, a.Gold + b.Gold);
        /// <summary>Oranlı bedel, yukarı yuvarlanır (onarım).</summary>
        public Cost ScaledUp(float f) => new Cost(Up(Wood, f), Up(Stone, f), Up(Iron, f), Up(Gold, f));
        /// <summary>Yarısı, aşağı yuvarlanır (iade).</summary>
        public Cost Half() => new Cost(Wood / 2, Stone / 2, Iron / 2, Gold / 2);
        /// <summary>a - b, eksiye düşmez.</summary>
        public static Cost Minus(Cost a, Cost b) => new Cost(Math.Max(0, a.Wood - b.Wood), Math.Max(0, a.Stone - b.Stone), Math.Max(0, a.Iron - b.Iron), Math.Max(0, a.Gold - b.Gold));
        private static int Up(int v, float f) => (int)Math.Ceiling(v * f - 1e-4f);
    }

    public sealed class MapConfig
    {
        public float Width, Height, HouseX, HouseY, HouseHalf, StartVisionRadius, HeroVisionRadius;
        /// <summary>Evin tek kapısının önü (doğu duvarının ortası). Herkes buradan girer ve çıkar.</summary>
        internal Vec2 Door => new Vec2(HouseX + HouseHalf + ResourceMap.HomeReach, HouseY);
        public int TreeCount, RichVeinEvery; public float RichVeinFactor;
    }
    public sealed class DayConfig
    {
        public float DaySeconds, DuskSeconds, NightSeconds, SpawnBaseSeconds, SpawnPerNightSeconds, SpawnMaxSeconds;
    }
    public sealed class WaveConfig
    {
        public float BaseCount, Growth;
        public int[] BloodMoonNights = Array.Empty<int>();
        public float BloodMoonCount, BloodMoonHp;
        /// <summary>Bu geceden sonra zombi canı her gece ToughPerNight kadar artar.</summary>
        public int ToughAfterNight; public float ToughPerNight;
        public float SpawnMin, SpawnMax, EarlySpawnDistance;
        public int EarlySpawnNights;
        public List<AssaultConfig> Assaults = new List<AssaultConfig>();
        public List<DirectionShare> Directions = new List<DirectionShare>();
    }
    /// <summary>Gecenin bir saldırısı: At gecenin hangi anında (0-1), Share zombilerin payı.</summary>
    public sealed class AssaultConfig { public float At, Share; }
    public sealed class DirectionShare { public int FromNight; public float East, North, South, West; }
    public sealed class ZombieConfig
    {
        public ZombieKind Kind; public bool Enabled; public int FirstNight; public float Share;
        public float Hp, Speed; public int Gold; public float Damage, AttackInterval, Armor;
    }
    public abstract class WeaponStats
    {
        public float Damage, Rate, Range; public int Pellets, Magazine; public float ReloadSeconds;
        public float ProjectileSpeed, StunSeconds, SplashRadius;
    }
    /// <summary>Karakter ve kendi silahı.</summary>
    public sealed class HeroConfig : WeaponStats
    {
        public HeroKind Kind; public bool Enabled; /* Name kişinin adı, Role türü */ public string Name = "", Role = "", WeaponName = "";
        public float Hp; public int Bag;
        public int GatherSkill, HuntSkill, ScienceSkill;
    }
    /// <summary>Üretilip karaktere verilen silah.</summary>
    public sealed class ItemConfig : WeaponStats { public ItemKind Kind; public string Name = ""; public Cost Cost; public int PlayerLevel; }
    public sealed class DifficultyConfig { public Difficulty Level; public string Name = "", Info = ""; public float ZombieHp, ZombieDamage; public Cost Start; public int StartFood; }
    public sealed class HeroUpgradeConfig { public float HpStep; public int BagStep; public int[] HpCosts = Array.Empty<int>(), BagCosts = Array.Empty<int>(); }
    public sealed class HeroRules
    {
        public float Speed, TurnaroundSeconds, SkillStep, InjuredFactor, ZombieSightRange, ArmorMinFactor;
        public float NoFireRateFactor; public int FireWood, FoodPerHero; public float HungryHpFactor;
    }
    public sealed class NodeConfig
    {
        public NodeKind Kind; public float Distance, Seconds; /* çantada kapladığı yer */ public float Weight; public int Amount, RegrowDays;
        public ToolKind Tool; public int MinToolTier;
    }
    public sealed class ToolConfig { public float Speed; public Cost Cost; public int PlayerLevel; public bool NeedsResearch; }
    public sealed class WallConfig { public WallTier Tier; public float Hp; public Cost Cost; }
    public sealed class BuildConfig
    {
        public float StartRadius, MaxRadius; public int MaxWalls, WallLevel, TowerLevel; public float PathCostPerHp;
        public int[] TowerGold = Array.Empty<int>(); public Cost TowerCost; public float TowerHp;
    }
    public sealed class HouseLevel { public float Hp; public int Storage; public Cost Cost; public int MinNight; }
    public sealed class HouseRules { public int RepairWood; public float RepairHp, DawnHeal, LostHp; }
    public sealed class PlayerLevelConfig { public int Xp, Heroes, Towers, Traps; }
    public sealed class SurvivorConfig { public HeroKind Hero; public bool Enabled; public int FromDay; public float[][] Spots = Array.Empty<float[]>(); }
    public sealed class UpgradeConfig { public float DamageStep, RateStep; public int[] Costs = Array.Empty<int>(); }

    /// <summary>Bütün denge sayıları. Kaynağı Assets/Data/Resources/balance.json.</summary>
    public sealed class GameConfig
    {
        public MapConfig Map = new MapConfig();
        public DayConfig Day = new DayConfig();
        public WaveConfig Wave = new WaveConfig();
        public List<ZombieConfig> Zombies = new List<ZombieConfig>();
        public List<HeroConfig> Heroes = new List<HeroConfig>();
        public HeroRules HeroRules = new HeroRules();
        public List<NodeConfig> Nodes = new List<NodeConfig>();
        public float ToolCraftSeconds;
        public List<ToolConfig> Tools = new List<ToolConfig>();
        public List<WallConfig> Walls = new List<WallConfig>();
        public BuildConfig Build = new BuildConfig();
        public List<HouseLevel> HouseLevels = new List<HouseLevel>();
        public HouseRules House = new HouseRules();
        public List<PlayerLevelConfig> PlayerLevels = new List<PlayerLevelConfig>();
        public List<SurvivorConfig> Survivors = new List<SurvivorConfig>();
        public UpgradeConfig WeaponUpgrades = new UpgradeConfig();
        public List<ItemConfig> Items = new List<ItemConfig>();
        public HeroUpgradeConfig HeroUpgrades = new HeroUpgradeConfig();

        public List<DifficultyConfig> Difficulties = new List<DifficultyConfig>();
        public DifficultyConfig DifficultyOf(Difficulty d) => Difficulties[(int)d];
        public ItemConfig Item(ItemKind k) => Items[(int)k - 1];
        public ZombieConfig Zombie(ZombieKind k) => Zombies[(int)k];
        public HeroConfig Hero(HeroKind k) => Heroes[(int)k];
        public NodeConfig Node(NodeKind k) => Nodes[(int)k];

        public static GameConfig Parse(string json)
        {
            GameConfig? c;
            try
            {
                c = JsonConvert.DeserializeObject<GameConfig>(json, new JsonSerializerSettings
                {
                    MissingMemberHandling = MissingMemberHandling.Error,       // yazım hatası sessizce geçmesin
                    ObjectCreationHandling = ObjectCreationHandling.Replace
                });
            }
            catch (JsonException e) { throw new ConfigException("balance.json okunamadı: " + e.Message); }
            if (c == null) throw new ConfigException("balance.json boş");
            c.Validate();
            return c;
        }

        private void Validate()
        {
            Check(Map.Width > 0 && Map.Height > 0, "Map: boyut pozitif olmalı");
            Check(Map.HouseX > Map.HouseHalf && Map.HouseX < Map.Width - Map.HouseHalf && Map.HouseY > Map.HouseHalf && Map.HouseY < Map.Height - Map.HouseHalf, "Map: ev haritanın dışında");
            Check(Day.DaySeconds > 0 && Day.DuskSeconds > 0 && Day.NightSeconds > 0 && Day.SpawnBaseSeconds > 0, "Day: süreler pozitif olmalı");
            Check(Wave.BaseCount >= 1 && Wave.Growth >= 1, "Wave: BaseCount ve Growth en az 1 olmalı");
            Check(Wave.Directions.Count > 0 && Wave.Directions[0].FromNight == 1, "Wave.Directions 1. geceden başlamalı");
            float shares = 0, last = 0; foreach (var x in Wave.Assaults) { Check(x.At >= last && x.At < 1 && x.Share > 0, "Wave.Assaults: zamanlar 0-1 arasında ve sıralı olmalı"); last = x.At; shares += x.Share; }
            Check(Math.Abs(shares - 1f) < 0.001f, "Wave.Assaults: payların toplamı 1 olmalı");
            foreach (var d in Wave.Directions)
                Check(Math.Abs(d.East + d.North + d.South + d.West - 1f) < 0.001f, $"Wave.Directions gece {d.FromNight}: toplam 1 olmalı");
            InOrder(Zombies, z => (int)z.Kind, typeof(ZombieKind), "Zombies");
            InOrder(Heroes, h => (int)h.Kind, typeof(HeroKind), "Heroes");
            InOrder(Nodes, n => (int)n.Kind, typeof(NodeKind), "Nodes");
            InOrder(Difficulties, d => (int)d.Level, typeof(Difficulty), "Difficulties"); foreach (var d in Difficulties) Check(d.ZombieHp > 0 && d.ZombieDamage > 0, $"Difficulties.{d.Level}: çarpanlar pozitif olmalı");
            InOrder(Walls, w => (int)w.Tier, typeof(WallTier), "Walls");
            foreach (var z in Zombies) Check(z.Hp > 0 && z.Speed > 0 && z.AttackInterval > 0, $"Zombies.{z.Kind}: can, hız ve aralık pozitif olmalı");
            foreach (var h in Heroes) Check(h.Hp > 0 && h.Rate > 0 && h.Range > 0 && h.Pellets > 0 && h.Bag > 0, $"Heroes.{h.Kind}: can, atış hızı, menzil, saçma ve çanta pozitif olmalı");
            Check(Items.Count == Enum.GetValues(typeof(ItemKind)).Length - 1, "Items: her eşya için bir satır olmalı");
            for (int i = 0; i < Items.Count; i++) Check((int)Items[i].Kind == i + 1 && Items[i].Damage > 0 && Items[i].Rate > 0 && Items[i].Range > 0 && Items[i].Pellets > 0, $"Items[{i}]: sıra veya silah değerleri hatalı");
            foreach (var n in Nodes) Check(n.Seconds > 0 && n.Weight > 0, $"Nodes.{n.Kind}: süre ve ağırlık pozitif olmalı");
            Check(Tools.Count == 4, "Tools: 4 seviye olmalı");
            Check(HouseLevels.Count > 0, "HouseLevels boş");
            Check(PlayerLevels.Count > 0 && PlayerLevels[0].Xp == 0, "PlayerLevels 0 XP ile başlamalı");
            for (int i = 1; i < PlayerLevels.Count; i++)
                Check(PlayerLevels[i].Xp > PlayerLevels[i - 1].Xp, $"PlayerLevels {i + 1}: XP artmalı");
            foreach (var s in Survivors) Check(s.Spots.Length > 0, $"Survivors.{s.Hero}: en az bir yer gerekli");
            Check(HeroRules.Speed > 0 && HeroRules.InjuredFactor > 0, "HeroRules: hızlar pozitif olmalı");
        }

        private static void InOrder<T>(List<T> list, Func<T, int> key, Type e, string name)
        {
            Check(list.Count == Enum.GetValues(e).Length, $"{name}: {Enum.GetValues(e).Length} satır olmalı, {list.Count} var");
            for (int i = 0; i < list.Count; i++) Check(key(list[i]) == i, $"{name}[{i}]: sıra {Enum.GetName(e, i)} olmalı");
        }

        private static void Check(bool ok, string message) { if (!ok) throw new ConfigException("balance.json hatalı: " + message); }
    }

    public sealed class ConfigException : Exception { public ConfigException(string m) : base(m) { } }
}

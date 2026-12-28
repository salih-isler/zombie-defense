using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace ZombieDefense.Sim
{
    public sealed class SavedHero { public int Id; public HeroKind Kind; public float Hp; public bool Injured; public int DamageLevel, RateLevel, HpLevel, BagLevel; public ItemKind Item; /* kamptan önceki kayıtta yoktur */ public Vec2? Post; }
    public sealed class SavedStructure { public int Id; public StructureKind Kind; public WallTier Tier; public bool Gate; public int X, Y; public float Hp; }
    public sealed class SavedTool { public ToolKind Kind; public int Tier; }
    public sealed class SavedNode { public Vec2 Pos; public NodeKind Kind; public int Amount, EmptySince; }

    /// <summary>Kayıt yalnız şafakta alınır; sahada zombi, mermi ve yoldaki kahraman yoktur.</summary>
    public sealed class SaveGame
    {
        /// <summary>2: ev yerine kamp; nöbet yeri, atölye ve depo yapıları. 1. sürüm de açılır.</summary>
        public const int CurrentVersion = 2;
        public int Version = CurrentVersion;
        public int Day, Night, Gold, Gems, NightGold, NightKills, Xp, NextHeroId; public bool Lost; public Difficulty Difficulty; public ulong RngState;
        /* Dosyadaki adları eski kayıtlarla aynı kalır. */ [JsonProperty("HouseLevel")] public int CampLevel; [JsonProperty("HouseHp")] public float CampHp;
        /* -1: bu sayıyı tutmayan eski kayıt */ public int TotalKills = -1, TotalWood;
        public int[] Storage = Array.Empty<int>(), ItemStock = Array.Empty<int>(); public string Fog = "";
        public ToolKind Crafting; public int CraftTier, ResearchedTier; public float CraftLeft;
        public List<SavedHero> Heroes = new List<SavedHero>(); public List<SavedStructure> Structures = new List<SavedStructure>();
        public List<SavedTool> Tools = new List<SavedTool>(); public List<SavedNode> Nodes = new List<SavedNode>(); public List<Survivor> Survivors = new List<Survivor>();

        public static SaveGame Capture(World w)
        {
            if (w.Cycle.Phase != Phase.Dawn) throw new InvalidOperationException("Kayıt yalnız şafakta alınır");
            var s = new SaveGame
            {
                Difficulty = w.Difficulty,
                Day = w.Cycle.Day, Night = w.Cycle.Night, Lost = w.Cycle.LostLastNight, Gold = w.Wallet.Gold, Gems = w.Wallet.Gems, NightGold = w.Wallet.NightGold, NightKills = w.NightKills, TotalKills = w.TotalKills, TotalWood = w.TotalWood, Xp = w.Level.Xp,
                CampLevel = w.CampLevel, CampHp = w.CampHp, RngState = w.Rng.State, NextHeroId = w.NextHeroId, Storage = w.Storage.Copy(), ItemStock = (int[])w.ItemStock.Clone(),
                Crafting = w.Tools.Crafting, CraftTier = w.Tools.CraftTier, CraftLeft = w.Tools.CraftLeft, ResearchedTier = w.Tools.ResearchedTier
            };
            var bits = new byte[(w.Fog.Seen.Length + 7) / 8];
            for (int i = 0; i < w.Fog.Seen.Length; i++) if (w.Fog.Seen[i]) bits[i >> 3] |= (byte)(1 << (i & 7));
            s.Fog = Convert.ToBase64String(bits);
            foreach (var h in w.Heroes) s.Heroes.Add(new SavedHero { Id = h.Id, Kind = h.Kind, Hp = h.Hp, Injured = h.Injured, DamageLevel = h.DamageLevel, RateLevel = h.RateLevel, HpLevel = h.HpLevel, BagLevel = h.BagLevel, Item = h.Item, Post = h.Post });
            foreach (var x in w.Grid.Structures) s.Structures.Add(new SavedStructure { Id = x.Id, Kind = x.Kind, Tier = x.Tier, Gate = x.Gate, X = x.X, Y = x.Y, Hp = x.Hp });
            foreach (var t in w.Tools.Tools) s.Tools.Add(new SavedTool { Kind = t.Kind, Tier = t.Tier });
            foreach (var n in w.Resources.Nodes) s.Nodes.Add(new SavedNode { Pos = n.Pos, Kind = n.Kind, Amount = n.Amount, EmptySince = n.EmptySinceDay });
            foreach (var v in w.Survivors) s.Survivors.Add(new Survivor { Hero = v.Hero, Pos = v.Pos, FromDay = v.FromDay, Found = v.Found, Joined = v.Joined });
            return s;
        }

        public World Restore(GameConfig c, int zombieCapacity = 1000)
        {
            var w = new World(c, 1, zombieCapacity, Difficulty);
            w.Cycle.Phase = Phase.Dawn; w.Cycle.Day = Day; w.Cycle.Night = Night; w.Cycle.LostLastNight = Lost;
            w.Wallet.Load(Gold, Gems, NightGold); w.NightKills = NightKills; w.Level.Xp = Xp; w.Rng.State = RngState;
            w.CampLevel = Math.Max(1, Math.Min(CampLevel, c.CampLevels.Count)); w.Storage.Capacity = c.CampLevels[w.CampLevel - 1].Storage; w.CampHp = Math.Min(CampHp, w.CampMaxHp);
            w.Storage.Restore(Storage); w.Tools.Tools.Clear(); w.Tools.ResearchedTier = ResearchedTier; w.Tools.Load(Crafting, CraftTier, CraftLeft);
            foreach (var t in Tools) w.Tools.Tools.Add(new Tool { Kind = t.Kind, Tier = t.Tier });
            for (int i = 0; i < ItemStock.Length && i < w.ItemStock.Length; i++) w.ItemStock[i] = ItemStock[i]; // eski kayıtta boştur
            w.Heroes.Clear();
            foreach (var h in Heroes)
            {
                var x = w.AddHero(h.Kind, w.CampCenter); if (h.Post.HasValue) x.Post = h.Post.Value;
                x.Id = h.Id; x.HpLevel = h.HpLevel; x.BagLevel = h.BagLevel; x.Item = h.Item; x.MaxHp = w.MaxHpOf(x); x.Hp = Math.Min(h.Hp, x.MaxHp); x.Ammo = w.Weapon(x).Magazine; x.Injured = h.Injured; x.DamageLevel = h.DamageLevel; x.RateLevel = h.RateLevel;
            }
            w.NextHeroId = NextHeroId;
            foreach (var s in Structures)
            {
                float max = w.Builder.MaxHpOf(s.Kind, s.Tier);
                w.Grid.Add(new Structure { Id = s.Id, Kind = s.Kind, Tier = s.Tier, Gate = s.Gate, X = s.X, Y = s.Y, MaxHp = max, Hp = Math.Min(s.Hp, max) });
            }
            w.RefreshBuildings(); foreach (var h in w.Heroes) h.Pos = h.Prev = h.Post; // üstüne yapı gelmiş nöbet yeri kampa alınır
            w.Resources.Nodes.Clear();
            foreach (var n in Nodes) w.Resources.Nodes.Add(new ResourceNode { Id = w.Resources.Nodes.Count, Kind = n.Kind, Pos = n.Pos, Amount = n.Amount, EmptySinceDay = n.EmptySince, Infinite = c.Node(n.Kind).Amount == 0 });
            w.Survivors.Clear(); w.Survivors.AddRange(Survivors);
            var bits = Convert.FromBase64String(Fog);
            for (int i = 0; i < w.Fog.Seen.Length && i >> 3 < bits.Length; i++) w.Fog.Seen[i] = (bits[i >> 3] & (1 << (i & 7))) != 0;
            w.TotalWood = TotalWood; w.TotalKills = Math.Max(0, TotalKills); if (TotalKills < 0) for (int n = 1; n <= w.NightsWon; n++) w.TotalKills += w.Waves.CountFor(n); // atlatılan gecelerin zombileri ölmüştür
            w.CheckQuests(true); w.Fog.Touch(); w.Flow.Update();
            return w;
        }

        public string ToJson() => JsonConvert.SerializeObject(this);
        public static SaveGame FromJson(string json)
        {
            var s = JsonConvert.DeserializeObject<SaveGame>(json, new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
            if (s == null || s.Heroes.Count == 0 || s.Storage.Length != 4) throw new InvalidDataException("Kayıt eksik");
            if (s.Version > CurrentVersion) throw new InvalidDataException("Kayıt daha yeni bir sürümden");
            Convert.FromBase64String(s.Fog); // bozuksa burada anlaşılır, yedeğe dönülür
            return s;
        }
    }

    /// <summary>Geçici dosyaya yazar, sonra yer değiştirir. Önceki kayıt yedek kalır.</summary>
    public sealed class SaveFile
    {
        private readonly string _path; private string Temp => _path + ".tmp"; private string Backup => _path + ".bak";
        public SaveFile(string path) { _path = path; }

        public void Write(SaveGame s)
        {
            using (var f = new FileStream(Temp, FileMode.Create, FileAccess.Write))
            using (var w = new StreamWriter(f)) { w.Write(s.ToJson()); w.Flush(); f.Flush(true); }
            if (File.Exists(_path)) File.Replace(Temp, _path, Backup); else File.Move(Temp, _path);
        }

        /// <summary>Asıl dosya bozuksa yedeği dener; ikisi de yoksa null.</summary>
        public SaveGame? Read()
        {
            var s = TryRead(_path); Unreadable = s == null && File.Exists(_path); if (!Unreadable) return s ?? TryRead(Backup);
            try { File.Copy(_path, Kept, true); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } // sonraki kayıt üstüne yazmadan kopyası saklanır
            return TryRead(Backup);
        }
        public string Kept => _path + ".okunamadi";
        /// <summary>Son okumada asıl dosya vardı ama bozuktu ya da daha yeni bir sürümdendi.</summary>
        public bool Unreadable { get; private set; }

        private static SaveGame? TryRead(string p)
        {
            if (!File.Exists(p)) return null;
            try { return SaveGame.FromJson(File.ReadAllText(p)); }
            catch (Exception e) when (e is IOException || e is JsonException || e is InvalidDataException || e is FormatException) { return null; }
        }

        public void Delete() { foreach (var p in new[] { _path, Temp, Backup }) if (File.Exists(p)) File.Delete(p); }
    }
}

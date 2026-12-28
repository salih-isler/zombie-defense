using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ZombieDefense.Sim;

// Oyunu gerçek kurallarla, komut kapısından oynayan robot.
// Kullanım: Balance [gece=10] [tohum sayısı=20] [biçim=normal|tembel|sursuz|silahli|kampci] [giriş sn] [gece başına sn]
static class Program
{
    sealed class Row { public int Night, Lost, Gold, Level, Walls; public float Camp, Seconds, FirstHit; public bool Reached; }

    static int Main(string[] a)
    {
        int nights = a.Length > 0 ? int.Parse(a[0]) : 10, seeds = a.Length > 1 ? int.Parse(a[1]) : 20; string style = a.Length > 2 ? a[2] : "normal";
        var config = GameConfig.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")));
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (a.Length > 4) { config.Day.SpawnBaseSeconds = float.Parse(a[3]); config.Day.SpawnPerNightSeconds = float.Parse(a[4]); }
        var all = new List<Row>[seeds];
        Parallel.For(0, seeds, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, s => all[s] = Play(config, (ulong)s + 1, nights, style));
        Console.WriteLine($"{style}, {seeds} oyun");
        Console.WriteLine("gece  ulaşan  kayıp/oyun  kamp%  ilk atış  gece sn  altın  seviye  sur");
        for (int n = 1; n <= nights; n++)
        {
            var r = all.SelectMany(x => x).Where(x => x.Night == n && x.Reached).ToList(); if (r.Count == 0) { Console.WriteLine($"{n,4}  0"); continue; }
            Console.WriteLine($"{n,4} {r.Count,7} {r.Average(x => x.Lost),11:0.00} {r.Average(x => x.Camp) * 100,4:0} {r.Average(x => x.FirstHit),9:0.0} {r.Average(x => x.Seconds),8:0} {r.Average(x => x.Gold),6:0} {r.Average(x => x.Level),7:0.0} {r.Average(x => x.Walls),4:0}");
        }
        foreach (var g in Bought.GroupBy(x => x.Key.Item1)) Console.WriteLine($"{g.Key}: ilk alış {g.Min(x => x.Key.Item2)}. gün, ortalama {g.Sum(x => x.Key.Item2 * x.Value) / (double)g.Sum(x => x.Value):0.0}, {g.Sum(x => x.Value)} kez");
        return 0;
    }

    static List<Row> Play(GameConfig c, ulong seed, int nights, string style)
    {
        var w = new World(c, seed); var rows = new List<Row>(); int lost = 0;
        for (int day = 0; day < nights * 4 && w.Cycle.Night <= nights; day++)
        {
            int night = w.Cycle.Night; Prepare(w, style); bool recalled = false;
            while (w.Cycle.Phase != Phase.Night)
            {
                // Akşama 14 sn kala çağır; tembel oyuncu alacakaranlıkta çağırır.
                if (!recalled && (w.Cycle.Phase == Phase.Dusk || (style != "tembel" && w.Cycle.Elapsed > c.Day.DaySeconds - 14))) { w.RecallAll(); recalled = true; }
                if (!recalled) foreach (var h in w.Heroes) if (h.State == HeroState.Home) Work(w, h, style == "silahli" || style == "kampci");
                w.Step(); w.Events.Clear();
            }
            float t = 0, first = -1;
            while (w.Cycle.Phase == Phase.Night && t < 600) { w.Step(); t += World.Tick; for (int i = 0; first < 0 && i < w.Events.Count; i++) if (w.Events[i].Type == EventType.ShotFired) first = t; w.Events.Clear(); }
            if (t >= 600) throw new Exception($"gece {night} bitmedi: tohum {seed}, {w.Zombies.Count} zombi, kalan {w.Waves.Remaining}");
            if (w.Cycle.LostLastNight) lost++;
            else { rows.Add(new Row { Night = night, Lost = lost, Reached = true, Camp = w.CampHp / w.CampMaxHp, Seconds = t, FirstHit = first, Gold = w.Wallet.Gold, Level = w.Level.Level, Walls = w.Grid.Count(StructureKind.Wall) }); lost = 0; }
            var again = SaveGame.FromJson(SaveGame.Capture(w).ToJson()).Restore(c); w = again; // kayıt her sabah gerçekten sınanır
            w.StartDay();
        }
        return rows;
    }

    static void Prepare(World w, string style)
    {
        while (w.UpgradeCamp() == BuildResult.Ok) { }
        int hold = style == "silahli" || style == "kampci" ? Arm(w) : 0;
        // Altını en ucuz silah seviyesine harcar.
        while (true)
        {
            var best = w.Heroes.SelectMany(h => new[] { (h.Id, d: HeroUpgrade.Damage, cost: w.UpgradeCost(h, HeroUpgrade.Damage)), (h.Id, d: HeroUpgrade.Rate, cost: w.UpgradeCost(h, HeroUpgrade.Rate)) }).Where(x => x.cost > 0).OrderBy(x => x.cost).First();
            if (w.Wallet.Gold - best.cost < hold || w.UpgradeHero(best.Id, best.d) != BuildResult.Ok) break;
        }
        while (w.CampHp < w.CampMaxHp && w.Storage[ResourceKind.Wood] > 10 && w.RepairCamp() == BuildResult.Ok) { }
        if (style == "sursuz") return;
        w.Builder.Open(); w.Builder.RepairAll(); if (!w.Has(StructureKind.ToolBench)) w.Builder.Place(BuildItem.Of(StructureKind.ToolBench), 48, 65);
        if (style == "kampci") // depo ve tezgâhları da kurar, karakterleri telin dışına çıkarır
        {
            var spots = new[] { (52, 65), (44, 65), (43, 60), (43, 56), (47, 52), (51, 52) }; int i = 0;
            foreach (var k in new[] { StructureKind.WoodStore, StructureKind.Grindstone, StructureKind.WeaponBench, StructureKind.StoneStore, StructureKind.IronStore, StructureKind.FoodStore }) { if (!w.Has(k)) w.Builder.Place(BuildItem.Of(k), spots[i].Item1, spots[i].Item2); i++; }
            for (int h = 0; h < w.Heroes.Count; h++) w.SetPost(w.Heroes[h].Id, new Vec2(58, 63 + h * 1.5f));
        }
        if (w.Level.Level >= w.Config.Build.WallLevel)
        {
            // Önce doğu, sonra kuzey, güney, batı; batı ortası kapı.
            foreach (var p in Ring()) if (w.Storage[ResourceKind.Wood] >= 9 + w.Config.HeroRules.FireWood) w.Builder.PlaceWalls(WallTier.Wood, new[] { p });
            var gate = w.Grid.Structures.FirstOrDefault(s => s.X == 37 && s.Y == 59); if (gate != null && !gate.Gate) w.Builder.ToggleGate(gate.Id);
        }
        w.Builder.Close();
        if (w.Level.Level >= 2) foreach (var k in new[] { ToolKind.Axe, ToolKind.Pickaxe }) if (w.Tools.Tools.Where(t => t.Kind == k).All(t => t.Tier == 0)) w.Tools.Craft(k, 1, w.Tools.Tools.First(t => t.Kind == k));
    }

    static readonly ItemKind[] Best = { ItemKind.MachineGun, ItemKind.Launcher, ItemKind.Smg, ItemKind.Sniper, ItemKind.Shotgun, ItemKind.Rifle, ItemKind.Crossbow, ItemKind.Revolver };
    /// Açık silahların en iyisini alır; parası yarısını geçtiyse biriktirir, tutulacak altını döner.
    static int Arm(World w)
    {
        int hold = 0;
        foreach (var h in w.Heroes)
        {
            int have = h.Item == ItemKind.None ? Best.Length : Array.IndexOf(Best, h.Item);
            for (int i = 0; i < have; i++)
            {
                var k = Best[i]; if (w.ItemStock[(int)k] == 0) { if (!w.ItemOpen(k)) continue; var c = w.Config.Item(k).Cost; if (w.BuyItem(k) != BuildResult.Ok) { if (w.Wallet.Gold * 2 >= c.Gold && w.Storage.Has(c)) hold = Math.Max(hold, c.Gold); continue; } }
                if (w.GiveItem(h.Id, k) == BuildResult.Ok) { Bought.AddOrUpdate((k, w.Cycle.Night), 1, (_, n) => n + 1); break; }
            }
        }
        return hold;
    }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<(ItemKind, int), int> Bought = new();

    static IEnumerable<(int, int)> Ring()
    {
        for (int y = 47; y <= 71; y += 2) yield return (61, y);
        for (int x = 59; x >= 37; x -= 2) yield return (x, 71);
        for (int x = 59; x >= 37; x -= 2) yield return (x, 47);
        for (int y = 49; y <= 69; y += 2) yield return (37, y);
    }

    static void Work(World w, Hero h, bool armed)
    {
        if (w.HeroSystem.CanWork(h) != AssignResult.Ok) return;
        var s = w.Survivors.FirstOrDefault(x => !x.Found && w.Cycle.Day >= x.FromDay && w.Heroes.Count < w.Level.Limits.Heroes);
        if (s != null && h.Id == 1 && w.Cycle.Elapsed < 60) { w.AssignExplore(h.Id, s.Pos); return; }
        if (w.Storage[ResourceKind.Food] < 2 * w.Heroes.Count && Go(w, h, NodeKind.Bush, NodeKind.FruitTree)) return;
        bool axeFree = !w.Heroes.Any(o => o != h && o.Tool?.Kind == ToolKind.Axe);
        if (axeFree && w.Storage[ResourceKind.Wood] < w.Storage.Capacity * 0.9f && Go(w, h, NodeKind.Tree)) return;
        if (w.Storage[ResourceKind.Stone] < 25 && Go(w, h, NodeKind.Rock)) return;
        if (armed && w.Storage[ResourceKind.Iron] < 80 && Go(w, h, NodeKind.Iron)) return;
        if (Go(w, h, NodeKind.Gold)) return;
        Go(w, h, NodeKind.Bush, NodeKind.FruitTree);
    }

    static bool Go(World w, Hero h, params NodeKind[] kinds)
    {
        foreach (var k in kinds) { var n = w.Resources.NearestAvailable(k, h.Pos); if (n != null && w.AssignGather(h.Id, n.Id) == AssignResult.Ok) return true; }
        return false;
    }
}

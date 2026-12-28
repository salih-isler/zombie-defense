using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;
using ZombieDefense.Sim;

public class ConfigTests
{
    [Fact] public void Valid() => T.Config();
    [Fact] public void TypoIsReported() => Assert.Contains("DaySecondz", Assert.Throws<ConfigException>(() => GameConfig.Parse(T.Json.Replace("DaySeconds", "DaySecondz"))).Message);
    [Fact] public void BadValueIsReported() => Assert.Contains("Walker", Assert.Throws<ConfigException>(() => GameConfig.Parse(T.Json.Replace("\"Hp\": 40", "\"Hp\": 0"))).Message);
    [Fact] public void EmptyIsReported() => Assert.Throws<ConfigException>(() => GameConfig.Parse(""));
}

public class RngTests
{
    [Fact] public void SameSeedSameSequence() { var a = new Rng(5); var b = new Rng(5); for (int i = 0; i < 1000; i++) Assert.Equal(a.NextUInt(), b.NextUInt()); }
    [Fact] public void RangeAndMean()
    {
        var r = new Rng(0); double sum = 0;
        for (int i = 0; i < 100000; i++) { float f = r.NextFloat(); Assert.InRange(f, 0f, 0.99999997f); sum += f; }
        Assert.InRange(sum / 100000, 0.49, 0.51);
    }
}

public class WaveTests
{
    [Theory, InlineData(1, 8), InlineData(5, 35), InlineData(10, 48), InlineData(15, 259), InlineData(20, 350), InlineData(25, 1891), InlineData(30, 2556)]
    public void CountsMatchPlan(int night, int n) => Assert.Equal(n, new WaveSpawner(T.Config(), new Rng(1)).CountFor(night));

    [Fact] public void EveryNightTotalIsExactAndDirectionsFollowShares()
    {
        for (int night = 1; night <= 30; night++)
        {
            var w = new WaveSpawner(T.Config(), new Rng((ulong)night)) { AliveCap = 1000 }; w.Begin(night);
            Assert.Equal(w.CountFor(night), w.Plan.Sum(e => e.Mult));
            Assert.Equal(w.CountFor(night), w.Remaining);
            var s = w.SharesFor(night);
            if (s.West == 0) Assert.DoesNotContain(w.Plan, e => e.Dir == Direction.West);
            if (s.North == 0) Assert.DoesNotContain(w.Plan, e => e.Dir == Direction.North);
            if (night >= 20) Assert.InRange(w.Plan.Count(e => e.Dir == Direction.East) / (float)w.Plan.Count, s.East - 0.1f, s.East + 0.1f);
        }
    }

    [Theory, InlineData(250), InlineData(500), InlineData(1000)]
    public void MergingKeepsTotals(int cap)
    {
        var c = T.Config(); var a = new WaveSpawner(c, new Rng(3)) { AliveCap = 100000 }; var b = new WaveSpawner(c, new Rng(3)) { AliveCap = cap };
        a.Begin(30); b.Begin(30);
        Assert.True(b.Plan.Count <= 3 * cap + 5);
        foreach (ZombieKind k in Enum.GetValues(typeof(ZombieKind))) Assert.Equal(a.Plan.Where(e => e.Kind == k).Sum(e => e.Mult), b.Plan.Where(e => e.Kind == k).Sum(e => e.Mult));
    }

    [Fact] public void RunnersStartNight4()
    {
        var w = new WaveSpawner(T.Config(), new Rng(1)); w.Begin(3); Assert.All(w.Plan, e => Assert.Equal(ZombieKind.Walker, e.Kind));
        w.Begin(4); Assert.Contains(w.Plan, e => e.Kind == ZombieKind.Runner);
    }

    [Fact] public void NewDirectionIsWarnedOneDayAhead()
    {
        var w = new WaveSpawner(T.Config(), new Rng(1));
        Assert.Equal(Direction.North, w.NewDirectionTomorrow(5)); Assert.Equal(Direction.South, w.NewDirectionTomorrow(10)); Assert.Equal(Direction.West, w.NewDirectionTomorrow(15)); Assert.Null(w.NewDirectionTomorrow(6));
    }
}

public class CrowdTests
{
    [Fact] public void GridNearestMatchesBruteForce()
    {
        var r = new Rng(9); var z = new ZombieStore(400); for (int i = 0; i < 400; i++) z.Add(ZombieKind.Walker, new Vec2(r.Range(0f, 160f), r.Range(0f, 120f)), 1, 1, 0);
        var g = new SpatialGrid(160, 120, 400); g.Build(z.X, z.Y, z.Count);
        for (int q = 0; q < 300; q++)
        {
            var p = new Vec2(r.Range(-5f, 165f), r.Range(-5f, 125f)); float rad = r.Range(1f, 25f); float best = rad * rad; int bi = -1;
            for (int i = 0; i < z.Count; i++) { float d = Vec2.DistanceSq(z.Pos(i), p); if (d < best) { best = d; bi = i; } }
            Assert.Equal(bi, g.Nearest(z, p, rad));
        }
    }

    [Fact] public void CrowdSpreadsApart()
    {
        var w = T.World(); var r = new Rng(4);
        for (int i = 0; i < 500; i++) w.Zombies.Add(ZombieKind.Walker, new Vec2(100 + r.Range(0f, 6f), 60 + r.Range(0f, 6f)), 1e9f, 1, 0);
        for (int s = 0; s < 300; s++)
        {
            w.ZGrid.Build(w.Zombies.X, w.Zombies.Y, 500); w.Kernels.Separate(w.Zombies, w.ZGrid);
            for (int i = 0; i < 500; i++) { w.Zombies.X[i] += w.Zombies.PushX[i]; w.Zombies.Y[i] += w.Zombies.PushY[i]; }
        }
        int deep = 0; for (int i = 0; i < 500; i++) for (int j = i + 1; j < 500; j++) if (Vec2.Distance(w.Zombies.Pos(i), w.Zombies.Pos(j)) < 0.45f) deep++;
        Assert.True(deep < 5, $"{deep} çift iç içe");
    }

    [Fact] public void RemoveSwapsLast()
    {
        var z = new ZombieStore(3); z.Add(ZombieKind.Walker, new Vec2(1, 1), 1, 1, 0); z.Add(ZombieKind.Runner, new Vec2(2, 2), 2, 1, 0); z.Add(ZombieKind.Walker, new Vec2(3, 3), 3, 2, 0);
        int id = z.Id[2]; z.RemoveAt(0); Assert.Equal(2, z.Count); Assert.Equal(id, z.Id[0]); Assert.Equal(6, z.Hp[0]); Assert.Equal(2, z.Mult[0]); Assert.Equal(-1, z.IndexOf(999));
    }
}

public class FlowTests
{
    private static List<(int x, int y)> Trace(World w, int x, int y) { var l = new List<(int, int)>(); while (l.Count < 2000 && w.Flow.Next(x, y, out int nx, out int ny)) { x = nx; y = ny; l.Add((x, y)); } return l; }
    private static void Walls(World w, IEnumerable<(int, int)> p, float hp = 120) { foreach (var (x, y) in p) w.Grid.Add(new Structure { X = x, Y = y, Hp = hp, MaxHp = hp }); w.Flow.Update(); }

    [Fact] public void EveryCellReachesCamp() { var w = T.World(); foreach (var (x, y) in new[] { (0, 0), (159, 0), (0, 119), (159, 119), (100, 60) }) Assert.Equal(BuildGrid.CampCell, w.Grid.At(Trace(w, x, y).Last().x, Trace(w, x, y).Last().y)); }

    [Fact] public void OpenFieldHordeSpreadsAlongTheCamp()
    {
        var w = T.World(); w.Heroes.Clear(); float half = w.Config.Map.CampHalf;
        for (int i = 0; i < 40; i++) w.Zombies.Add(ZombieKind.Walker, w.CampCenter + new Vec2(30, -20 + i), 1000, 1, 0);
        for (int i = 0; i < 6000 && w.CampHp > 0; i++) { w.Step(); if (Enumerable.Range(0, w.Zombies.Count).Count(k => w.DistanceToCamp(w.Zombies.Pos(k)) < 1.5f) >= 20) break; }
        var bands = Enumerable.Range(0, w.Zombies.Count).Select(k => w.Zombies.Pos(k)).Where(p => w.DistanceToCamp(p) < 1.5f).Select(p => (int)Math.Floor((p.Y - w.CampCenter.Y + half) / (half * 2) * 4)).Where(b => b >= 0 && b < 4).Distinct().Count();
        Assert.Equal(4, bands); // cephenin dört diliminde de zombi var, köşede yığılma yok
    }

    [Fact] public void HordeUsesTheGap()
    {
        var w = T.World(); Walls(w, T.Ring().Where(p => p != (61, 63))); // doğu kenarında bir parça açık
        var t = Trace(w, 100, 60); Assert.DoesNotContain(t, c => w.Grid.At(c.x, c.y) > 0); Assert.Contains(t, c => c.x == 61 && (c.y == 63 || c.y == 64));
    }

    [Fact] public void SealedRingIsBrokenAtWeakestPiece()
    {
        var w = T.World(); Walls(w, T.Ring(), 750); var weak = w.Grid.Structures.First(s => s.X == 61 && s.Y == 67); weak.Hp = 50; w.Grid.Touch(); w.Flow.Update();
        var hit = Trace(w, 100, 60).Select(c => w.Grid.At(c.x, c.y)).Where(v => v > 0).Distinct().ToList(); Assert.Equal(new[] { weak.Id }, hit);
    }

    [Fact] public void LongMazeIsIgnored()
    {
        // Tek açıklık arkada ve önünde uzun koridor: dolaşmak yerine zayıf ahşabı kırmalı.
        var w = T.World(); Walls(w, T.Ring().Where(p => p != (37, 59)), 20);
        Assert.Contains(Trace(w, 100, 60), c => w.Grid.At(c.x, c.y) > 0);
    }

    [Fact] public void SplitUpdateGivesSameField()
    {
        var a = T.World(); var b = T.World(); foreach (var w in new[] { a, b }) foreach (var (x, y) in T.Ring()) w.Grid.Add(new Structure { X = x, Y = y, Hp = 120, MaxHp = 120 });
        a.Flow.Update(); int steps = 0; while (!b.Flow.UpToDate) { b.Flow.Update(4000); steps++; }
        Assert.True(steps > 1); for (int y = 0; y < 120; y++) for (int x = 0; x < 160; x++) Assert.Equal(a.Flow.CostAt(x, y), b.Flow.CostAt(x, y));
    }
}

public class BuildTests
{
    private static World Rich(int xp = 100) { var w = T.World(); T.Give(w, 5000, 5000, 5000, 5000); w.Level.Add(xp); w.Builder.Open(); return w; }

    [Fact] public void FullRingIs48PiecesAnd144Wood()
    {
        var w = Rich(); Assert.Equal(48, T.Ring().Length); Assert.Equal(BuildResult.Ok, w.Builder.PlaceWalls(WallTier.Wood, T.Ring())); Assert.Equal(5000 - 144, w.Storage[ResourceKind.Wood]);
    }
    [Fact] public void DragMakesCorner()
    {
        var w = Rich(); var l = new List<(int x, int y)>(); w.Builder.PlanWalls(new[] { new Vec2(62, 60), new Vec2(62, 72), new Vec2(50, 72) }, l);
        Assert.Equal(13, l.Count); Assert.Equal(13, l.Distinct().Count()); Assert.Equal(BuildResult.Ok, w.Builder.PlaceWalls(WallTier.Wood, l));
    }
    [Fact] public void Rules()
    {
        var w = Rich();
        Assert.Equal(BuildResult.Blocked, w.Builder.PlaceTower(50, 60)); Assert.Equal(BuildResult.OutOfRange, w.Builder.PlaceTower(90, 60));
        Assert.Equal(BuildResult.Ok, w.Builder.PlaceTower(58, 60)); Assert.Equal(BuildResult.TooCloseToTower, w.Builder.PlaceTower(60, 60)); Assert.Equal(BuildResult.Ok, w.Builder.PlaceTower(61, 60));
        Assert.Equal(BuildResult.LimitReached, w.Builder.PlaceTower(58, 66)); Assert.Equal(5000 - 15 - 27, w.Wallet.Gold);
        var poor = T.World(); poor.Level.Add(100); Assert.Equal(BuildResult.NotEnough, poor.Builder.PlaceTower(58, 60)); Assert.Empty(poor.Grid.Structures);
        Assert.Equal(BuildResult.Locked, T.World().Builder.PlaceWalls(WallTier.Wood, new[] { (58, 60) }));
    }
    [Fact] public void MaxWalls()
    {
        var w = Rich(5000); var l = new List<(int, int)>(); for (int x = 24; x < 76 && l.Count < 151; x += 2) for (int y = 68; y < 84 && l.Count < 151; y += 2) if (Vec2.Distance(new Vec2(x + 1, y + 1), w.CampCenter) < 30) l.Add((x, y));
        Assert.Equal(151, l.Count); Assert.Equal(BuildResult.LimitReached, w.Builder.PlaceWalls(WallTier.Wood, l)); l.RemoveAt(0); Assert.Equal(BuildResult.Ok, w.Builder.PlaceWalls(WallTier.Wood, l));
    }
    [Fact] public void UndoRestoresEverything()
    {
        var w = Rich(); w.Builder.PlaceWalls(WallTier.Wood, new[] { (58, 60), (58, 62) }); var s = w.Grid.Structures[0]; int id = s.Id; s.Hp = 60;
        w.Builder.Repair(id); w.Builder.Upgrade(id); w.Builder.ToggleGate(id); w.Builder.Move(id, 58, 70); w.Builder.Demolish(id); w.Builder.PlaceTower(58, 66);
        for (int i = 0; i < 6; i++) Assert.True(w.Builder.Undo());
        var r = w.Grid.Find(id)!; Assert.Equal((58, 60, 60f, WallTier.Wood, false), (r.X, r.Y, r.Hp, r.Tier, r.Gate)); Assert.Equal(5000 - 6, w.Storage[ResourceKind.Wood]);
        Assert.True(w.Builder.Undo()); Assert.False(w.Builder.Undo()); Assert.Empty(w.Grid.Structures); Assert.Equal(5000, w.Storage[ResourceKind.Wood]); Assert.Equal(5000, w.Wallet.Gold);
    }
    [Fact] public void DemolishReturnsHalf() { var w = Rich(); w.Builder.PlaceWalls(WallTier.Stone, new[] { (58, 60) }); w.Builder.Demolish(w.Grid.Structures[0].Id); Assert.Equal(4998, w.Storage[ResourceKind.Stone]); }
    [Fact] public void SealedCampWarnsUntilGate()
    {
        var w = Rich(); w.Builder.PlaceWalls(WallTier.Wood, T.Ring()); Assert.True(w.Builder.CampSealed()); w.Builder.ToggleGate(w.Grid.Structures.First(s => s.X == 61 && s.Y == 59).Id); Assert.False(w.Builder.CampSealed());
    }
    [Fact] public void BuildModeStopsTime() { var w = Rich(); T.Run(w, 5); Assert.Equal(0, w.Cycle.Elapsed); w.Builder.Close(); T.Run(w, 5); Assert.InRange(w.Cycle.Elapsed, 4.9f, 5.1f); }
    [Fact] public void RepairAndUpgradeAll()
    {
        var w = Rich(); w.Builder.PlaceWalls(WallTier.Wood, T.Ring()); foreach (var s in w.Grid.Structures) s.Hp = 60;
        Assert.Equal(48, w.Builder.RepairAll()); Assert.Equal(48, w.Builder.UpgradeAll(WallTier.Wood)); Assert.All(w.Grid.Structures, s => Assert.Equal(300, s.Hp));
    }
}

public class GatherTests
{
    [Fact] public void OneAxeOnePerson()
    {
        var w = T.World(); w.AddHero(HeroKind.Sling, new Vec2(55, 60)); int t = T.Node(w, NodeKind.Tree).Id;
        Assert.Equal(AssignResult.Ok, w.AssignGather(1, t)); Assert.Equal(AssignResult.NoTool, w.AssignGather(2, t));
        T.Run(w, 1); w.Recall(1); T.Run(w, 10); Assert.Equal(AssignResult.Ok, w.AssignGather(2, t));
    }
    [Fact] public void IronNeedsStonePickaxe() { var w = T.World(); Assert.Equal(AssignResult.NoTool, w.AssignGather(1, T.Node(w, NodeKind.Iron).Id)); w.Tools.Tools.Add(new Tool { Kind = ToolKind.Pickaxe, Tier = 1 }); Assert.Equal(AssignResult.Ok, w.AssignGather(1, T.Node(w, NodeKind.Iron).Id)); }
    [Fact] public void BestToolIsTaken() { var w = T.World(); w.Tools.Tools.Add(new Tool { Kind = ToolKind.Axe, Tier = 2 }); w.AssignGather(1, T.Node(w, NodeKind.Tree).Id); Assert.Equal(2, w.Heroes[0].Tool!.Tier); }
    [Fact] public void Crafting()
    {
        var w = T.World(); Assert.Equal(CraftResult.NoBench, w.Tools.Craft(ToolKind.Axe, 0)); T.Bench(w); Assert.Equal(CraftResult.NotEnough, w.Tools.Craft(ToolKind.Axe, 0)); T.Give(w, 100, 100, 100); Assert.Equal(CraftResult.Locked, w.Tools.Craft(ToolKind.Axe, 1)); w.Level.Add(8);
        var old = w.Tools.Tools.First(t => t.Kind == ToolKind.Axe); Assert.Equal(CraftResult.Ok, w.Tools.Craft(ToolKind.Axe, 1, old)); Assert.Equal((93, 93), (w.Storage[ResourceKind.Wood], w.Storage[ResourceKind.Stone]));
        Assert.Equal(CraftResult.Busy, w.Tools.Craft(ToolKind.Axe, 0)); T.Run(w, 10.2f); Assert.Equal(1, w.Tools.Tools.Single(t => t.Kind == ToolKind.Axe).Tier); Assert.Equal(CraftResult.Locked, w.Tools.Craft(ToolKind.Axe, 2));
    }
    [Fact] public void StorageLimitStopsJob() { var w = T.World(); w.Storage.Add(ResourceKind.Wood, 115); w.AssignGather(1, T.Node(w, NodeKind.Tree).Id); T.Run(w, 300); Assert.Equal(120, w.Storage[ResourceKind.Wood]); Assert.Equal(HeroState.Home, w.Heroes[0].State); }
    [Fact] public void EmptyTreeMovesOnAndRegrows()
    {
        var w = T.World(); w.Storage.Capacity = 9999; var t = T.Node(w, NodeKind.Tree); t.Amount = 3; w.AssignGather(1, t.Id); T.Run(w, 590); Assert.True(t.Empty); Assert.True(w.Storage[ResourceKind.Wood] >= 20);
        w.Resources.NewDay(2); Assert.True(t.Empty); w.Resources.NewDay(3); Assert.Equal(20, t.Amount);
    }
    [Fact] public void MinesRunOutAndRefillNextMorning()
    {
        var w = T.World(); w.Storage.Capacity = 9999; var g = T.Node(w, NodeKind.Gold); g.Amount = 7; w.AssignGather(1, g.Id); T.Run(w, 500, () => w.Heroes[0].State == HeroState.Home && w.Wallet.Gold == 7);
        Assert.True(g.Empty); Assert.Equal(7, w.Wallet.Gold); Assert.Equal(HeroState.Home, w.Heroes[0].State); Assert.Equal(AssignResult.Invalid, w.AssignGather(1, g.Id));
        w.Resources.NewDay(2); Assert.Equal(30, g.Amount); Assert.Equal(AssignResult.Ok, w.AssignGather(1, g.Id));
    }
    [Fact] public void RichVein() { var w = T.World(); Assert.Equal(1f, w.GoldVeinFactor()); w.Cycle.Night = 6; Assert.Equal(2.2f, w.GoldVeinFactor(), 3); w.Cycle.Night = 11; Assert.Equal(4.84f, w.GoldVeinFactor(), 2); }
    [Fact] public void GateLetsHeroOutWallDoesNot()
    {
        var w = T.World(); T.Give(w, 1000); w.Level.Add(100); w.Builder.Open(); w.Builder.PlaceWalls(WallTier.Wood, T.Ring()); w.Builder.Close();
        int g = T.Node(w, NodeKind.Gold).Id; Assert.Equal(AssignResult.NoPath, w.AssignGather(1, g)); Assert.Null(w.Heroes[0].Tool);
        w.Builder.ToggleGate(w.Grid.Structures.First(s => s.X == 37 && s.Y == 59).Id); Assert.Equal(AssignResult.Ok, w.AssignGather(1, g));
        bool through = false; T.Run(w, 60, () => { int v = w.Grid.At(w.Heroes[0].Pos); if (v > 0) { Assert.True(w.Grid.Find(v)!.Gate); through = true; } return w.Heroes[0].State == HeroState.Gathering; });
        Assert.True(through); Assert.Equal(HeroState.Gathering, w.Heroes[0].State);
    }
}

public class DayNightTests
{
    [Fact] public void PhaseLengths()
    {
        var w = T.World(); T.Run(w, 339.9f); Assert.Equal(Phase.Day, w.Cycle.Phase); T.Run(w, 0.3f); Assert.Equal(Phase.Dusk, w.Cycle.Phase); T.Run(w, 20.1f); Assert.Equal(Phase.Night, w.Cycle.Phase);
        T.To(w, Phase.Dawn); Assert.False(w.Cycle.LostLastNight); Assert.Equal(8, w.Wallet.Gold); Assert.Equal(8, w.Level.Xp); Assert.Equal(2, w.Level.Level); w.StartDay(); Assert.Equal((2, 2), (w.Cycle.Day, w.Cycle.Night));
    }
    [Fact] public void ClockRunsAFullDayInTenMinutes()
    {
        var w = T.World(); Assert.Equal(6 * 60, w.ClockMinutes); T.Run(w, 150); Assert.InRange(w.ClockMinutes, 719, 721); T.To(w, Phase.Night); Assert.InRange(w.ClockMinutes, 20 * 60 + 23, 20 * 60 + 25); T.Run(w, 150); Assert.InRange(w.ClockMinutes, 143, 145);
        w.Zombies.Clear(); w.Waves.Stop(); float t = 150; while (w.Cycle.Phase == Phase.Night) { w.Step(); t += World.Tick; } Assert.InRange(t, 239, 241); Assert.Equal(6 * 60, w.ClockMinutes);
    }
    [Fact] public void MorningWaitsForLastZombieAndCanBeSkippedTo()
    {
        var w = T.World(); w.SkipToDusk(); T.To(w, Phase.Night); w.SkipToDawn(); T.Run(w, 0.1f); Assert.Equal(Phase.Night, w.Cycle.Phase); w.Waves.Stop(); w.CampHp = 1e9f; w.Zombies.Clear(); w.Zombies.Add(ZombieKind.Walker, new Vec2(60, 60), 1e6f, 1, 0);
        T.Run(w, 260); Assert.Equal(Phase.Night, w.Cycle.Phase); Assert.Equal(5 * 60 + 59, w.ClockMinutes); w.Zombies.Clear(); T.Run(w, 0.1f); Assert.Equal(Phase.Dawn, w.Cycle.Phase);
        var b = T.World(); b.SkipToDusk(); T.To(b, Phase.Night); b.Waves.Stop(); b.SkipToDawn(); T.Run(b, 0.1f); Assert.Equal(Phase.Dawn, b.Cycle.Phase);
    }
    [Fact] public void DifficultyChangesZombiesAndStart()
    {
        float Hp(Difficulty d, out World w) { w = new World(T.Config(), 3, 1000, d); w.SkipToDusk(); T.To(w, Phase.Night); var x = w; T.Run(w, 60, () => x.Zombies.Count > 0); return w.Zombies.Hp[0]; }
        Assert.Equal(40, Hp(Difficulty.Normal, out _), 2); Assert.Equal(30, Hp(Difficulty.Easy, out _), 2); Assert.Equal(52, Hp(Difficulty.Hard, out var hard), 2);
        var easy = new World(T.Config(), 3, 1000, Difficulty.Easy); Assert.Equal((40, 20, 10), (easy.Storage[ResourceKind.Wood], easy.Storage[ResourceKind.Stone], easy.Storage[ResourceKind.Food]));
        hard.Waves.Stop(); hard.Zombies.Clear(); hard.Heroes[0].State = HeroState.Down; hard.Zombies.Add(ZombieKind.Walker, new Vec2(54.9f, 60), 1e6f, 1, 0); T.Run(hard, 5, () => hard.CampHp < 500); Assert.Equal(493.5f, hard.CampHp, 2);
        hard.CampHp = 0; T.To(hard, Phase.Dawn); Assert.Equal(Difficulty.Hard, SaveGame.FromJson(SaveGame.Capture(hard).ToJson()).Restore(T.Config()).Difficulty);
    }
    [Fact] public void ZombiesGetTougherAfterNightFive()
    {
        var c = T.Config(); var w = new WaveSpawner(c, new Rng(1)); Assert.Equal(1f, w.HpFactor(1)); Assert.Equal(c.Wave.BloodMoonHp, w.HpFactor(5)); Assert.Equal(1f + c.Wave.ToughPerNight, w.HpFactor(6), 3); for (int n = 6; n < 14; n++) Assert.True(w.HpFactor(n + 1) > w.HpFactor(n));
    }
    [Fact] public void NightHasThreeAssaults()
    {
        var w = new WaveSpawner(T.Config(), new Rng(1)); w.Begin(10); int n = w.Plan.Count; int[] c = { w.Plan.Count(e => e.Time < 80), w.Plan.Count(e => e.Time >= 80 && e.Time < 150), w.Plan.Count(e => e.Time >= 150) };
        Assert.InRange(c[0] / (float)n, 0.18f, 0.22f); Assert.InRange(c[1] / (float)n, 0.28f, 0.32f); Assert.InRange(c[2] / (float)n, 0.48f, 0.52f); for (int i = 1; i < n; i++) Assert.True(w.Plan[i].Time >= w.Plan[i - 1].Time);
    }
    [Fact] public void LostNightKeepsHalfGoldAndXpAndRepeats()
    {
        var w = T.World(); w.SkipToDusk(); T.To(w, Phase.Night); T.Run(w, 230, () => w.NightKills >= 5); int xp = w.Level.Xp, g = w.Wallet.Gold; w.CampHp = 0; T.To(w, Phase.Dawn);
        Assert.True(w.Cycle.LostLastNight); Assert.Equal(g - g / 2, w.Wallet.Gold); Assert.Equal(xp, w.Level.Xp); Assert.Equal(250, w.CampHp); Assert.Equal(0, w.Zombies.Count);
        w.StartDay(); Assert.Equal((2, 1), (w.Cycle.Day, w.Cycle.Night)); Assert.Equal(AssignResult.Ok, w.AssignGather(1, T.Node(w, NodeKind.Tree).Id));
    }
    [Fact] public void CaughtOutsideIsInjuredAndNeverLocked()
    {
        var w = T.World(); w.AssignGather(1, T.Node(w, NodeKind.Gold).Id); var h = w.Heroes[0]; T.Run(w, 120, () => h.State == HeroState.Gathering && h.Cargo > 0); w.SkipToDusk(); T.Run(w, 1); Assert.Equal(HeroState.Returning, h.State); w.Cycle.Elapsed = w.Config.Day.DuskSeconds; T.To(w, Phase.Night); Assert.True(h.OnJob); h.Injured = true; // yolda geceye kaldı, yarı hızda kaçamaz
        for (int i = 0; i < 30; i++) w.Zombies.Add(ZombieKind.Runner, h.Pos + new Vec2(3, i * 0.1f), 1e6f, 1, 0);
        T.Run(w, 60, () => h.State == HeroState.Down); Assert.Equal(HeroState.Down, h.State); Assert.Equal(0, h.Cargo); Assert.All(w.Tools.Tools, t => Assert.Equal(0, t.Holder));
        w.CampHp = 0; T.To(w, Phase.Dawn); w.StartDay(); Assert.True(h.Injured); Assert.Equal(AssignResult.Ok, w.AssignGather(1, T.Node(w, NodeKind.Tree).Id)); // tek kahraman yarı hızda
        w.Recall(1); T.Run(w, 5); w.AddHero(HeroKind.Sling, new Vec2(55, 60)); Assert.Equal(AssignResult.Injured, w.AssignGather(1, T.Node(w, NodeKind.Tree).Id));
        w.SkipToDusk(); T.To(w, Phase.Night); w.Zombies.Clear(); w.Waves.Stop(); T.To(w, Phase.Dawn); Assert.False(h.Injured);
    }
    [Fact] public void FireAndDinner()
    {
        var w = T.World(); w.Heroes[0].Hp = 10; T.Give(w, 6, food: 2); w.SkipToDusk(); T.Run(w, 1); Assert.Equal(HeroState.ByFire, w.Heroes[0].State); T.To(w, Phase.Night); Assert.True(w.FireBurning); Assert.Equal(100, w.Heroes[0].Hp); Assert.Equal(2.5f, w.FireRate(w.Heroes[0]), 3); Assert.Equal(0, w.Storage[ResourceKind.Wood]);
        var c = T.World(); c.Heroes[0].Hp = 10; c.SkipToDusk(); T.To(c, Phase.Night); Assert.False(c.FireBurning); Assert.Equal(50, c.Heroes[0].Hp); Assert.Equal(2.125f, c.FireRate(c.Heroes[0]), 3);
    }
    [Fact] public void SurvivorJoinsOrWaits()
    {
        var w = T.World(); var s = w.Survivors.Single(); w.AssignExplore(1, s.Pos); T.Run(w, 40, () => s.Found); Assert.True(s.Found); Assert.False(s.Joined); Assert.Single(w.Heroes); Assert.True(w.Fog.IsSeen(s.Pos));
        w.Level.Add(8); w.SkipToDusk(); T.To(w, Phase.Night); w.Zombies.Clear(); w.Waves.Stop(); T.To(w, Phase.Dawn); w.StartDay(); Assert.Equal(2, w.Heroes.Count); Assert.Equal(HeroKind.Sling, w.Heroes[1].Kind);
        var x = T.World(); x.Level.Add(8); x.AssignExplore(1, x.Survivors[0].Pos); T.Run(x, 60, () => x.Heroes.Count == 2 && x.Heroes.All(h => h.State == HeroState.Home)); Assert.Equal(2, x.Heroes.Count); Assert.All(x.Heroes, h => Assert.True(x.DistanceToCamp(h.Pos) < 1));
    }
    [Fact] public void ZombiesBreakWallThenCamp()
    {
        var w = T.World(); T.Give(w, 1000); w.Level.Add(100); w.Builder.Open(); w.Builder.PlaceWalls(WallTier.Wood, T.Ring()); w.Builder.Close(); w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop();
        w.Heroes[0].State = HeroState.Home; for (int i = 0; i < 20; i++) w.Zombies.Add(ZombieKind.Walker, new Vec2(75, 55 + i * 0.5f), 1e6f, 1, 0);
        T.Run(w, 120, () => w.CampHp < 500); Assert.True(w.CampHp < 500); Assert.True(w.Grid.Structures.Count < 48);
        for (int i = 0; i < w.Zombies.Count; i++) Assert.Equal(BuildGrid.Free, w.Grid.At(w.Zombies.Pos(i)));
    }
    [Fact] public void FenceIsCrossedOnlyAtTheGate()
    {
        var w = T.World(); var h = w.Heroes[0]; var west = w.Resources.Nodes.Where(n => n.Kind == NodeKind.Bush || n.Kind == NodeKind.FruitTree).OrderBy(n => n.Pos.X).First(); Assert.True(w.InCamp(h.Pos)); int crossed = 0; bool inside = true;
        bool Watch() { bool now = w.InCamp(h.Pos); if (now != inside) { crossed++; Assert.InRange(h.Pos.Y, 59, 61); Assert.InRange(h.Pos.X, 53, 55); inside = now; } Assert.True(w.Paths.Walkable((int)h.Pos.X, (int)h.Pos.Y)); return false; }
        Assert.Equal(AssignResult.Ok, w.AssignGather(1, west.Id)); T.Run(w, 60, () => Watch() || h.State == HeroState.Gathering); Assert.Equal((HeroState.Gathering, 1), (h.State, crossed));
        w.Recall(1); T.Run(w, 60, () => Watch() || h.State == HeroState.Unloading); Assert.Equal(HeroState.Unloading, h.State); Assert.True(Vec2.Distance(h.Pos, w.Door) < 0.1f);
        T.Run(w, 10, Watch); Assert.Equal((HeroState.Home, 2), (h.State, crossed)); Assert.True(Vec2.Distance(h.Pos, h.Post) < 0.1f);
        Assert.Equal(BuildResult.Blocked, PlacementRules.CheckSpot(w.Grid, w.Config, StructureKind.Wall, 54, 59, 30));
    }

    [Fact] public void HeroesComeHomeByThemselvesAtDusk()
    {
        var w = T.World(); Assert.Equal(AssignResult.Ok, w.AssignGather(1, T.Node(w, NodeKind.Gold).Id)); T.Run(w, 20); Assert.True(w.Heroes[0].OnJob);
        w.SkipToDusk(); T.To(w, Phase.Night); Assert.Equal(HeroState.OnGuard, w.Heroes[0].State);
    }

}

public class PostTests
{
    private static World Night() { var w = T.World(); w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Zombies.Clear(); return w; }

    [Fact] public void EveryoneStartsInsideAtOwnPost()
    {
        var w = T.World(); for (int i = 1; i < 6; i++) w.AddHero((HeroKind)i, w.Door); Assert.All(w.Heroes, h => { Assert.True(w.InCamp(h.Post)); Assert.True(w.CanStand(h.Post)); });
        for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++) Assert.True(Vec2.Distance(w.Heroes[i].Post, w.Heroes[j].Post) >= 0.8f);
        T.Run(w, 10); Assert.All(w.Heroes, h => Assert.True(Vec2.Distance(h.Pos, h.Post) < 0.1f));
    }
    [Theory, InlineData(47.5f, 59.5f, true), InlineData(52f, 57f, true), InlineData(64f, 60f, false), InlineData(38f, 66f, false)]
    public void GuardsWhereThePlayerPoints(float x, float y, bool inside)
    {
        var w = T.World(); var h = w.Heroes[0]; Assert.Equal(AssignResult.Ok, w.SetPost(1, new Vec2(x, y))); Assert.Equal(inside, w.InCamp(h.Post)); Assert.True(Vec2.Distance(h.Post, new Vec2(x, y)) < 0.1f);
        w.SkipToDusk(); T.Run(w, 15); Assert.Equal(HeroState.ByFire, h.State); Assert.True(Vec2.Distance(h.Pos, w.FirePosition) < 1.7f); T.To(w, Phase.Night); T.Run(w, 12); Assert.Equal(HeroState.OnGuard, h.State); Assert.True(Vec2.Distance(h.Pos, h.Post) < 0.1f); Assert.Equal(!inside, w.Exposed(h));
    }
    [Fact] public void CanBeMovedDuringTheNight()
    {
        var w = Night(); var h = w.Heroes[0]; Assert.Equal(AssignResult.Ok, w.SetPost(1, new Vec2(60, 66))); T.Run(w, 8); Assert.True(Vec2.Distance(h.Pos, new Vec2(60, 66)) < 0.1f); Assert.Equal(HeroState.OnGuard, h.State);
    }
    [Fact] public void WorkerKeepsWorkingAndGoesThereInTheEvening()
    {
        var w = T.World(); var h = w.Heroes[0]; w.AssignGather(1, T.Node(w, NodeKind.Tree).Id); T.Run(w, 2); Assert.Equal(AssignResult.Ok, w.SetPost(1, new Vec2(52, 57))); Assert.Equal(HeroState.GoToNode, h.State);
        w.SkipToDusk(); T.To(w, Phase.Night); T.Run(w, 10); Assert.True(Vec2.Distance(h.Pos, new Vec2(52, 57)) < 0.1f);
    }
    [Fact] public void BadSpotsAreRefused()
    {
        var w = T.World(); var old = w.Heroes[0].Post; Assert.Equal(AssignResult.Invalid, w.SetPost(1, new Vec2(47, 62.5f))); /* çadır */ Assert.Equal(AssignResult.Invalid, w.SetPost(1, w.FirePosition)); Assert.Equal(AssignResult.Invalid, w.SetPost(1, new Vec2(150, 110))); /* sis */
        T.Bench(w, StructureKind.WoodStore, 60, 64); Assert.Equal(AssignResult.Invalid, w.SetPost(1, new Vec2(61, 65))); Assert.Equal(old, w.Heroes[0].Post); Assert.Equal(AssignResult.NotNow, w.SetPost(9, new Vec2(52, 57)));
        foreach (var (x, y) in T.Ring()) w.Grid.Add(new Structure { X = x, Y = y, Hp = 120, MaxHp = 120 }); Assert.Equal(AssignResult.NoPath, w.SetPost(1, new Vec2(70, 60))); Assert.Equal(AssignResult.Ok, w.SetPost(1, new Vec2(58, 66)));
    }
    [Fact] public void TwoHeroesDoNotShareASpot()
    {
        var w = T.World(); var b = w.AddHero(HeroKind.Sling, w.Door); w.SetPost(1, new Vec2(52, 57)); Assert.Equal(AssignResult.Ok, w.SetPost(b.Id, new Vec2(52, 57))); Assert.InRange(Vec2.Distance(w.Heroes[0].Post, b.Post), 0.79f, 1.2f); Assert.True(w.InCamp(b.Post));
        w.SetPost(1, new Vec2(53.95f, 57)); Assert.InRange(w.Heroes[0].Post.X, 53, 53.6f); w.SetPost(1, new Vec2(54.05f, 57)); Assert.InRange(w.Heroes[0].Post.X, 54.4f, 55); // telin üstünde durulmaz
    }
    [Fact] public void FenceProtectsOutsideDoesNot()
    {
        foreach (bool inside in new[] { true, false })
        {
            var w = Night(); var h = w.Heroes[0]; var at = new Vec2(inside ? 53.3f : 56f, 62f); if (inside) at = new Vec2(53.3f, 58.2f); w.SetPost(1, at); T.Run(w, 6); for (int i = 0; i < 5; i++) w.Zombies.Add(ZombieKind.Walker, at + new Vec2(3, i * 0.6f - 1), 1e6f, 1, 0);
            float camp = w.CampHp; T.Run(w, 10); if (inside) { Assert.Equal(h.MaxHp, h.Hp); Assert.True(w.CampHp < camp); } else Assert.True(h.Hp < h.MaxHp);
        }
    }
    [Fact] public void FallenGuardWakesUpInCamp()
    {
        var w = Night(); var h = w.Heroes[0]; w.SetPost(1, new Vec2(62, 60)); T.Run(w, 6); for (int i = 0; i < 20; i++) w.Zombies.Add(ZombieKind.Runner, h.Pos + new Vec2(3, i * 0.1f), 1e6f, 1, 0); T.Run(w, 60, () => h.State == HeroState.Down); Assert.Equal(HeroState.Down, h.State); Assert.False(w.Exposed(h));
        w.CampHp = 0; T.To(w, Phase.Dawn); Assert.True(w.InCamp(h.Pos)); Assert.True(h.Injured); Assert.Equal(HeroState.Home, h.State); Assert.False(w.InCamp(h.Post)); // yeri değişmez
    }
    [Fact] public void PostIsSavedAndOldSavesGetOne()
    {
        var w = T.World(); w.SetPost(1, new Vec2(63, 61)); w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); T.To(w, Phase.Dawn); string json = SaveGame.Capture(w).ToJson(); var a = SaveGame.FromJson(json).Restore(T.Config()); Assert.Equal(new Vec2(63, 61), a.Heroes[0].Post); Assert.Equal(a.Heroes[0].Post, a.Heroes[0].Pos);
        // Evli sürümün kaydı: nöbet yeri yok, çatı yeri var; evin canı ve seviyesi kampa geçer.
        var o = Newtonsoft.Json.Linq.JObject.Parse(json); o["Version"] = 1; o["HouseLevel"] = 2; o["HouseHp"] = 640; var h = (Newtonsoft.Json.Linq.JObject)o["Heroes"]![0]!; h.Remove("Post"); h["RoofSlot"] = 3;
        var b = SaveGame.FromJson(o.ToString()).Restore(T.Config()); Assert.True(b.InCamp(b.Heroes[0].Post)); Assert.Equal((2, 640f, 250), (b.CampLevel, b.CampHp, b.Storage.Capacity));
    }
}

public class BuildingTests
{
    private static World Rich(int xp = 100) { var w = T.World(); T.Give(w, 2000, 2000, 2000, 2000); w.Level.Add(xp); w.Builder.Open(); return w; }
    private static BuildItem Of(StructureKind k) => BuildItem.Of(k);

    [Fact] public void WorkshopAndStoresAreOpenEarly()
    {
        var w = T.World(); T.Give(w, 200, 200); w.Builder.Open(); Assert.Equal(BuildResult.Ok, w.Builder.Place(Of(StructureKind.ToolBench), 58, 60)); Assert.Equal(BuildResult.LimitReached, w.Builder.Place(Of(StructureKind.ToolBench), 60, 64)); Assert.Equal(190, w.Storage[ResourceKind.Wood]);
        Assert.Equal(BuildResult.Locked, w.Builder.Place(Of(StructureKind.WeaponBench), 60, 64)); Assert.Equal(BuildResult.Locked, w.Builder.Place(BuildItem.Wall(WallTier.Wood), 60, 64)); Assert.Equal(BuildResult.Ok, w.Builder.Place(Of(StructureKind.FoodStore), 60, 64));
        var poor = T.World(); poor.Builder.Open(); Assert.Equal(BuildResult.NotEnough, poor.Builder.Check(Of(StructureKind.ToolBench), 58, 60));
    }
    [Fact] public void StoresAddRoomForTheirOwnResource()
    {
        var w = T.World(); w.Storage.Add(ResourceKind.Wood, 500); Assert.Equal(120, w.Storage[ResourceKind.Wood]); w.Builder.Open(); Assert.Equal(BuildResult.Ok, w.Builder.Place(Of(StructureKind.WoodStore), 58, 64)); Assert.Equal((270, 120), (w.Storage.Limit(ResourceKind.Wood), w.Storage.Limit(ResourceKind.Stone)));
        w.Storage.Add(ResourceKind.Wood, 500); Assert.Equal(270, w.Storage[ResourceKind.Wood]); w.Builder.Demolish(w.Grid.Structures[0].Id); Assert.Equal((120, 270), (w.Storage.Limit(ResourceKind.Wood), w.Storage[ResourceKind.Wood])); Assert.Equal(0, w.Storage.Add(ResourceKind.Wood, 5));
        w.Builder.Undo(); Assert.Equal(270, w.Storage.Limit(ResourceKind.Wood)); w.Builder.Undo(); Assert.Equal((120, 95 + 25), (w.Storage.Limit(ResourceKind.Wood), w.Storage[ResourceKind.Wood]));
    }
    [Fact] public void BenchesHelpEveryone()
    {
        var w = Rich(); float d = w.ShotDamage(w.Heroes[0]); Assert.Equal(BuildResult.Ok, w.Builder.Place(Of(StructureKind.WeaponBench), 58, 60)); Assert.Equal(BuildResult.Ok, w.Builder.Place(Of(StructureKind.Grindstone), 58, 64)); Assert.Equal(d * 1.1f, w.ShotDamage(w.Heroes[0]), 3); Assert.Equal(1.1f, w.GatherFactor, 3);
        w.Builder.Undo(); w.Builder.Undo(); Assert.Equal((1f, 1f), (w.GatherFactor, w.DamageFactor));
    }
    [Fact] public void ZombiesCanWreckAStore()
    {
        var w = Rich(); w.Builder.Place(Of(StructureKind.StoneStore), 58, 60); w.Builder.Close(); int room = w.Storage.Limit(ResourceKind.Stone); foreach (var (x, y) in new[] { (56, 57), (56, 61), (56, 63), (58, 57), (58, 62), (60, 57), (60, 62) }) w.Grid.Add(new Structure { X = x, Y = y, Hp = 9e5f, MaxHp = 9e5f });
        w.Grid.Structures[0].Hp = 1; w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Heroes[0].State = HeroState.Down; for (int i = 0; i < 6; i++) w.Zombies.Add(ZombieKind.Walker, new Vec2(63, 60 + i * 0.3f), 1e6f, 1, 0); T.Run(w, 30, () => !w.Has(StructureKind.StoneStore));
        Assert.False(w.Has(StructureKind.StoneStore)); Assert.Equal(room - 150, w.Storage.Limit(ResourceKind.Stone));
    }
    [Fact] public void GateIsPlacedOrMadeFromAWall()
    {
        var w = Rich(); Assert.Equal(BuildResult.Ok, w.Builder.Place(BuildItem.GateItem, 60, 64)); Assert.True(w.Grid.Structures[0].Gate); w.Builder.Place(BuildItem.Wall(WallTier.Stone), 60, 66); int wood = w.Storage[ResourceKind.Wood];
        Assert.Equal((60, 66), w.Builder.Snap(BuildItem.GateItem, new Vec2(61.6f, 67.4f))); Assert.Equal(BuildResult.Ok, w.Builder.Place(BuildItem.GateItem, 60, 66)); Assert.Equal(2, w.Grid.Structures.Count); Assert.True(w.Grid.Structures[1].Gate); Assert.Equal(WallTier.Stone, w.Grid.Structures[1].Tier); Assert.Equal(wood, w.Storage[ResourceKind.Wood]);
    }
    [Fact] public void DroppedWallSnapsToItsNeighbour()
    {
        var w = Rich(); w.Builder.Place(BuildItem.Wall(WallTier.Wood), 60, 64); Assert.Equal((62, 64), w.Builder.Snap(BuildItem.Wall(WallTier.Wood), new Vec2(63.8f, 65.3f))); Assert.Equal((60, 66), w.Builder.Snap(BuildItem.Wall(WallTier.Wood), new Vec2(61.2f, 67.9f)));
        Assert.Equal((38, 68), w.Builder.Snap(BuildItem.Wall(WallTier.Wood), new Vec2(39.2f, 69.1f))); // uzakta serbest
    }
    [Fact] public void BuildingsStayOffResourcesFireAndCamp()
    {
        var w = Rich(5000); var n = T.Node(w, NodeKind.Tree).Pos; var k = Of(StructureKind.WoodStore); Assert.Equal(BuildResult.Blocked, w.Builder.Check(k, (int)n.X - 1, (int)n.Y - 1)); Assert.Equal(BuildResult.Blocked, w.Builder.Check(k, 56, 56)); Assert.Equal(BuildResult.Blocked, w.Builder.Check(k, 50, 60)); Assert.Equal(BuildResult.OutOfRange, w.Builder.Check(k, 100, 60));
    }
    [Fact] public void BuildingOnAPostSendsTheGuardBackToCamp() { var w = Rich(); w.SetPost(1, new Vec2(59, 61)); w.Builder.Place(Of(StructureKind.WoodStore), 58, 60); Assert.True(w.InCamp(w.Heroes[0].Post)); w.Builder.Close(); T.Run(w, 10); Assert.True(w.InCamp(w.Heroes[0].Pos)); }
    [Fact] public void BuildingsAreSaved()
    {
        var w = Rich(); w.Builder.Place(Of(StructureKind.IronStore), 58, 64); w.Builder.Place(Of(StructureKind.WeaponBench), 58, 60); w.Builder.Close(); w.Storage.Capacity = 120; w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); T.To(w, Phase.Dawn); var b = SaveGame.FromJson(SaveGame.Capture(w).ToJson()).Restore(T.Config());
        Assert.Equal((270, 120), (b.Storage.Limit(ResourceKind.Iron), b.Storage.Limit(ResourceKind.Wood))); Assert.Equal(1.1f, b.DamageFactor, 3); Assert.Equal(150, b.Grid.Structures.First(s => s.Kind == StructureKind.IronStore).MaxHp);
    }
}

public class CombatTests
{
    [Fact] public void ShotgunBeatsArmor() { Assert.Equal(64, Damage.AfterArmor(70, 6, 0.25f, false)); Assert.Equal(1.25f, Damage.AfterArmor(5, 6, 0.25f, false)); Assert.Equal(5, Damage.AfterArmor(5, 6, 0.25f, true)); }
    [Fact] public void PistolReloads()
    {
        var w = T.World(); T.Give(w, 100); w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Zombies.Clear(); w.Zombies.Add(ZombieKind.Walker, new Vec2(56, 60), 1e6f, 1, 0); int shots = 0;
        for (int i = 0; i < 30 * 63; i++) { w.Events.Clear(); w.Step(); for (int e = 0; e < w.Events.Count; e++) if (w.Events[e].Type == EventType.ShotFired) shots++; }
        Assert.InRange(shots, 115, 130); // 12 atış 4,8 sn + 1,5 sn şarjör
    }
    [Fact] public void PriorityTargetFirst()
    {
        var w = T.World(); w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Zombies.Clear(); w.Zombies.Add(ZombieKind.Walker, new Vec2(56, 60), 1e6f, 1, 0); int far = w.Zombies.Add(ZombieKind.Walker, new Vec2(64, 60), 1e6f, 1, 0);
        w.SetPriority(1, w.Zombies.Id[far]); T.Run(w, 0.5f); Assert.True(w.Zombies.Hp[far] < 1e6f); Assert.Equal(1e6f, w.Zombies.Hp[0]);
    }
    [Fact] public void SlingHitsAndStuns()
    {
        var w = T.World(); var h = w.AddHero(HeroKind.Sling, new Vec2(55, 60)); w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Zombies.Clear(); w.Heroes[0].State = HeroState.Down; w.Zombies.Add(ZombieKind.Walker, new Vec2(65, 60), 1000, 1, 0);
        bool stunned = false; T.Run(w, 5, () => { stunned |= w.Zombies.Stun[0] > 0; return false; }); Assert.True(stunned); Assert.True(w.Zombies.Hp[0] <= 1000 - 8 * 5, $"can {w.Zombies.Hp[0]}");
    }
}

public class HeroPanelTests
{
    [Fact] public void BagFillsPerHeroAndEmptiesAtHome()
    {
        var w = T.World(); var h = w.Heroes[0]; Assert.Equal((10, 8, 5), (w.BagCapacity(h, NodeKind.Tree), w.BagCapacity(h, NodeKind.Iron), w.BagCapacity(h, NodeKind.Gold))); Assert.Equal(0, w.BagFill(h));
        w.AssignGather(1, T.Node(w, NodeKind.Tree).Id); T.Run(w, 60, () => h.Cargo == 1); Assert.Equal(0.1f, w.BagFill(h), 3); T.Run(w, 300, () => h.State == HeroState.Returning); Assert.Equal(1f, w.BagFill(h));
        T.Run(w, 60, () => h.Cargo == 0); Assert.Equal(0, w.BagFill(h)); Assert.Equal(10, w.Storage[ResourceKind.Wood]);
    }
    [Fact] public void BagUpgradeCarriesMore()
    {
        var w = T.World(); T.Give(w, gold: 10); Assert.Equal(BuildResult.Ok, w.UpgradeHero(1, HeroUpgrade.Bag)); Assert.Equal(0, w.Wallet.Gold); Assert.Equal(BuildResult.NotEnough, w.UpgradeHero(1, HeroUpgrade.Bag));
        w.AssignGather(1, T.Node(w, NodeKind.Tree).Id); T.Run(w, 400, () => w.Storage[ResourceKind.Wood] > 0); Assert.Equal(12, w.Storage[ResourceKind.Wood]);
    }
    [Fact] public void HpUpgradeStopsAtTop()
    {
        var w = T.World(); var h = w.Heroes[0]; h.Hp = 40; T.Give(w, gold: 100000); Assert.Equal(BuildResult.Ok, w.UpgradeHero(1, HeroUpgrade.Hp)); Assert.Equal(108, h.MaxHp, 2); Assert.Equal(48, h.Hp, 2);
        for (int i = 0; i < 9; i++) w.UpgradeHero(1, HeroUpgrade.Hp); Assert.Equal(180, h.MaxHp, 2); Assert.Equal(BuildResult.LimitReached, w.UpgradeHero(1, HeroUpgrade.Hp)); w.SkipToDusk(); T.Run(w, 1); Assert.Equal(BuildResult.NotNow, w.UpgradeHero(1, HeroUpgrade.Bag));
    }
    [Fact] public void RifleIsBoughtGivenAndTakenBack()
    {
        var w = T.World(); var h = w.Heroes[0]; T.Give(w, 100, 0, 100, 100); Assert.Equal(BuildResult.Locked, w.BuyItem(ItemKind.Rifle)); w.Cycle.Night = 5; Assert.Equal(BuildResult.NotEnough, w.GiveItem(1, ItemKind.Rifle));
        Assert.Equal(BuildResult.Ok, w.BuyItem(ItemKind.Rifle)); Assert.Equal((100, 75, 60), (w.Storage[ResourceKind.Wood], w.Storage[ResourceKind.Iron], w.Wallet.Gold)); h.DamageLevel = 2;
        w.AssignGather(1, T.Node(w, NodeKind.Tree).Id); Assert.Equal(BuildResult.NotNow, w.GiveItem(1, ItemKind.Rifle)); w.Recall(1); T.Run(w, 10, () => h.State == HeroState.Home);
        Assert.Equal(BuildResult.Ok, w.GiveItem(1, ItemKind.Rifle)); Assert.Equal(0, w.ItemStock[1]); Assert.Equal(24, w.Weapon(h).Range); Assert.Equal(34 * 1.3f, w.ShotDamage(h), 2); Assert.Equal(8, h.Ammo);
        Assert.Equal(BuildResult.Ok, w.GiveItem(1, ItemKind.None)); Assert.Equal(1, w.ItemStock[1]); Assert.Equal(12 * 1.3f, w.ShotDamage(h), 2);
    }
    [Fact] public void RifleShootsFarther()
    {
        foreach (var item in new[] { ItemKind.None, ItemKind.Rifle })
        {
            var w = T.World(); w.ItemStock[1] = 1; if (item != ItemKind.None) w.GiveItem(1, item); w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Zombies.Clear(); w.Zombies.Add(ZombieKind.Walker, w.Heroes[0].Pos + new Vec2(21, 0), 1e6f, 1, 0); T.Run(w, 0.5f);
            Assert.Equal(item == ItemKind.Rifle, w.Zombies.Hp[0] < 1e6f);
        }
    }
    [Fact] public void SavedAndOldSavesStillLoad()
    {
        var w = T.World(); T.Give(w, gold: 1000); w.UpgradeHero(1, HeroUpgrade.Hp); w.UpgradeHero(1, HeroUpgrade.Bag); w.ItemStock[1] = 2; w.GiveItem(1, ItemKind.Rifle); w.SkipToDusk(); T.To(w, Phase.Dawn); string json = SaveGame.Capture(w).ToJson();
        var b = SaveGame.FromJson(json).Restore(T.Config()); var h = b.Heroes[0]; Assert.Equal((ItemKind.Rifle, 1, 12), (h.Item, b.ItemStock[1], b.BagSize(h))); Assert.Equal(108, h.MaxHp, 2);
        var o = Newtonsoft.Json.Linq.JObject.Parse(json); o.Remove("ItemStock"); foreach (var x in o["Heroes"]!) foreach (var k in new[] { "HpLevel", "BagLevel", "Item" }) ((Newtonsoft.Json.Linq.JObject)x).Remove(k);
        var c = SaveGame.FromJson(o.ToString()).Restore(T.Config()); Assert.Equal((ItemKind.None, 0, 10), (c.Heroes[0].Item, c.ItemStock[1], c.BagSize(c.Heroes[0])));
    }

    // ---- Mağaza ve görevler ----

    [Fact] public void OnlyQuestlessWeaponsStartOpen()
    {
        var w = T.World(); T.Give(w, 1000, 1000, 1000, 5000); foreach (var c in w.Config.Items) Assert.Equal(c.Quest == QuestKind.None ? BuildResult.Ok : BuildResult.Locked, w.BuyItem(c.Kind));
        Assert.Contains(w.Config.Items, c => c.Quest == QuestKind.None); w.SkipToDusk(); T.Run(w, 1); Assert.Equal(BuildResult.NotNow, w.BuyItem(ItemKind.Revolver));
    }
    [Fact] public void KillsUnlockOnceAndTellIt()
    {
        var w = T.World(); int goal = w.Config.Item(ItemKind.Shotgun).Goal; w.TotalKills = goal - 1; w.SkipToDusk(); T.To(w, Phase.Night); Assert.False(w.ItemOpen(ItemKind.Shotgun)); w.Events.Clear(); int told = 0;
        for (int i = 0; i < 30 * 200 && w.NightKills < 4; i++) { w.Step(); for (int e = 0; e < w.Events.Count; e++) if (w.Events[e].Type == EventType.ItemUnlocked && w.Events[e].A == (int)ItemKind.Shotgun) told++; w.Events.Clear(); }
        Assert.Equal(1, told); Assert.True(w.ItemOpen(ItemKind.Shotgun)); Assert.Equal(goal, w.QuestProgress(ItemKind.Shotgun)); Assert.Equal(goal - 1 + w.NightKills, w.TotalKills);
    }
    [Fact] public void NightsCountOnlyWhenSurvived()
    {
        var w = T.World(); int goal = w.Config.Item(ItemKind.Rifle).Goal; w.Cycle.Night = goal; Assert.Equal(goal - 1, w.QuestProgress(ItemKind.Rifle));
        w.SkipToDusk(); T.To(w, Phase.Night); w.CampHp = 0; T.To(w, Phase.Dawn); Assert.False(w.ItemOpen(ItemKind.Rifle)); w.StartDay(); Assert.False(w.ItemOpen(ItemKind.Rifle));
        w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Zombies.Clear(); T.To(w, Phase.Dawn); Assert.True(w.ItemOpen(ItemKind.Rifle)); w.StartDay(); Assert.True(w.ItemOpen(ItemKind.Rifle));
    }
    [Fact] public void BloodMoonUnlocksAfterItsNight() { var w = T.World(); int moon = w.Config.Wave.BloodMoonNights[0]; w.Cycle.Night = moon; Assert.False(w.ItemOpen(ItemKind.Launcher)); w.Cycle.Night = moon + 1; Assert.True(w.ItemOpen(ItemKind.Launcher)); }
    [Fact] public void DeliveredWoodCounts()
    {
        var w = T.World(); w.AssignGather(1, T.Node(w, NodeKind.Tree).Id); T.Run(w, 120, () => w.Storage[ResourceKind.Wood] > 0); Assert.True(w.TotalWood > 0); Assert.Equal(w.Storage[ResourceKind.Wood], w.TotalWood); Assert.Equal(w.TotalWood, w.QuestProgress(ItemKind.Crossbow));
    }
    [Theory, InlineData(ItemKind.Shotgun, true), InlineData(ItemKind.Launcher, true), InlineData(ItemKind.Rifle, false), InlineData(ItemKind.MachineGun, false)]
    public void AreaWeaponsHitTheGroup(ItemKind k, bool all)
    {
        var w = T.World(); w.ItemStock[(int)k] = 1; Assert.Equal(BuildResult.Ok, w.GiveItem(1, k)); w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Zombies.Clear(); T.Run(w, 8); /* yerine yürür */ var at = w.Heroes[0].Pos + new Vec2(8, 0);
        for (int i = 0; i < 3; i++) w.Zombies.Add(ZombieKind.Walker, at + new Vec2(i * 0.35f, i * 0.6f), 1e6f, 1, 0); w.Zombies.Add(ZombieKind.Walker, at + new Vec2(0, 14), 1e6f, 1, 0); T.Run(w, 0.7f);
        int hurt = 0; for (int i = 0; i < 3; i++) if (w.Zombies.Hp[i] < 1e6f) hurt++; Assert.Equal(all ? 3 : 1, hurt); Assert.Equal(1e6f, w.Zombies.Hp[3]);
    }
    [Fact] public void QuestCountsAreSavedAndOldSavesAreEstimated()
    {
        var w = T.World(); w.Cycle.Night = 4; w.TotalKills = 77; w.TotalWood = 140; w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Zombies.Clear(); T.To(w, Phase.Dawn); int kills = w.TotalKills; string json = SaveGame.Capture(w).ToJson();
        var b = SaveGame.FromJson(json).Restore(T.Config()); Assert.Equal((kills, 140, 4), (b.TotalKills, b.TotalWood, b.NightsWon)); Assert.True(b.ItemOpen(ItemKind.Rifle)); Assert.Equal(0, b.Events.Count);
        var o = Newtonsoft.Json.Linq.JObject.Parse(json); o.Remove("TotalKills"); o.Remove("TotalWood"); var c = SaveGame.FromJson(o.ToString()).Restore(T.Config());
        Assert.Equal((Enumerable.Range(1, 4).Sum(n => c.Waves.CountFor(n)), 0), (c.TotalKills, c.TotalWood));
    }
}

public class SaveTests
{
    private static World AtDawn() { var w = T.World(11); T.Give(w, 500, 50, 0, 40, 9); w.Level.Add(100); w.Builder.PlaceWalls(WallTier.Wood, T.Ring()); w.Builder.ToggleGate(w.Grid.Structures[0].Id); w.Heroes[0].DamageLevel = 3; w.AssignGather(1, T.Node(w, NodeKind.Tree).Id); w.Storage.Capacity = 120; T.To(w, Phase.Dawn); return w; }

    [Fact] public void RoundTripContinuesIdentically()
    {
        var a = AtDawn(); string json = SaveGame.Capture(a).ToJson(); var b = SaveGame.FromJson(json).Restore(T.Config()); Assert.Equal(json, SaveGame.Capture(b).ToJson());
        a = SaveGame.FromJson(json).Restore(T.Config());
        foreach (var w in new[] { a, b }) { w.StartDay(); w.AssignGather(1, 0); T.To(w, Phase.Dawn); }
        Assert.Equal(SaveGame.Capture(a).ToJson(), SaveGame.Capture(b).ToJson());
    }
    [Fact] public void CorruptFileFallsBackToBackup()
    {
        string dir = Path.Combine(Path.GetTempPath(), "zd-" + Guid.NewGuid()); Directory.CreateDirectory(dir);
        try
        {
            var f = new SaveFile(Path.Combine(dir, "save.json")); Assert.Null(f.Read()); var w = AtDawn(); var s = SaveGame.Capture(w); s.Gold = 1; f.Write(s); s.Gold = 2; f.Write(s); Assert.Equal(2, f.Read()!.Gold);
            File.WriteAllText(Path.Combine(dir, "save.json"), "{\"Gold\": 5"); Assert.Equal(1, f.Read()!.Gold);
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact] public void UnreadableSavesAreKept()
    {
        string dir = Path.Combine(Path.GetTempPath(), "zd-" + Guid.NewGuid()), path = Path.Combine(dir, "save.json"); Directory.CreateDirectory(dir);
        try
        {
            var f = new SaveFile(path); var s = SaveGame.Capture(AtDawn()); s.Gold = 1; f.Write(s); s.Gold = 2; f.Write(s); f.Read(); Assert.False(f.Unreadable);
            s.Version = SaveGame.CurrentVersion + 1; string newer = s.ToJson(); s.Version = SaveGame.CurrentVersion; s.Fog = "*"; string badFog = s.ToJson();
            foreach (var bad in new[] { newer, "", badFog, "{" }) { File.WriteAllText(path, bad); Assert.Equal(1, f.Read()!.Gold); Assert.True(f.Unreadable); Assert.Equal(bad, File.ReadAllText(f.Kept)); }
            File.Delete(path + ".bak"); Assert.Null(f.Read()); f.Delete(); Assert.True(File.Exists(f.Kept)); // yeni oyun saklanan kopyayı silmez
            s.Fog = ""; s.Gold = 3; f.Write(s); File.WriteAllText(path + ".tmp", "{\"Gold"); Assert.Equal(3, f.Read()!.Gold); f.Write(s); Assert.False(f.Unreadable); // yarıda kesilen yazma
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact] public void OnlyAtDawn() => Assert.Throws<InvalidOperationException>(() => SaveGame.Capture(T.World()));
}

public class PerformanceTests
{
    [Fact] public void StepDoesNotAllocateWith500Zombies()
    {
        var w = T.World(); w.SkipToDusk(); T.To(w, Phase.Night); w.Waves.Stop(); w.Zombies.Clear(); w.CampHp = 1e9f; var r = new Rng(2);
        for (int i = 0; i < 500; i++) w.Zombies.Add(ZombieKind.Walker, new Vec2(r.Range(70f, 100f), r.Range(40f, 80f)), 1e6f, 1, 0);
        for (int i = 0; i < 300; i++) { w.Step(); w.Events.Clear(); }
        long before = GC.GetAllocatedBytesForCurrentThread(); var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 300; i++) { w.Step(); w.Events.Clear(); }
        double ms = sw.Elapsed.TotalMilliseconds / 300; long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(bytes < 1000, $"{bytes} bayt ayrıldı"); Assert.True(ms < 10, $"adım {ms:0.00} ms");
    }
}

// OYUN_PLANI §2.5: bir kahramanın bir günde topladığı. Her kaynak ayrı sınıfta, xUnit sınıfları paralel koşar.
public class WoodYield { [Theory, InlineData(0, 43), InlineData(1, 52), InlineData(2, 61), InlineData(3, 69)] public void Daily(int tier, int expected) => Yield.Check(NodeKind.Tree, tier, expected); }
public class StoneYield { [Theory, InlineData(0, 24), InlineData(1, 30), InlineData(2, 35), InlineData(3, 40)] public void Daily(int tier, int expected) => Yield.Check(NodeKind.Rock, tier, expected); }
public class IronYield { [Theory, InlineData(1, 25), InlineData(2, 29), InlineData(3, 33)] public void Daily(int tier, int expected) => Yield.Check(NodeKind.Iron, tier, expected); }
public class GoldYield { [Theory, InlineData(0, 11), InlineData(1, 13), InlineData(2, 15), InlineData(3, 17)] public void Daily(int tier, int expected) => Yield.Check(NodeKind.Gold, tier, expected); }

static class Yield
{
    public static void Check(NodeKind kind, int tier, int expected)
    {
        var c = T.Config(); c.Day.DaySeconds = 100000; var w = new World(c, 1); w.Storage.Capacity = 1000000;
        var n = T.Node(w, kind); n.Infinite = true; w.Tools.Tools.Add(new Tool { Kind = c.Node(kind).Tool, Tier = tier });
        Assert.Equal(AssignResult.Ok, w.AssignGather(1, n.Id)); T.Run(w, 10 * T.Config().Day.DaySeconds);
        float got = (kind == NodeKind.Gold ? w.Wallet.Gold : w.Storage[ResourceMap.ToResource(kind)!.Value]) / 10f;
        Assert.InRange(got, expected * 0.88f, expected * 1.12f);
    }
}

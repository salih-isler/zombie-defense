using System;
using System.IO;
using System.Linq;
using ZombieDefense.Sim;

static class T
{
    public static readonly string Json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json"));
    public static GameConfig Config() => GameConfig.Parse(Json);
    public static World World(ulong seed = 7) => new World(Config(), seed);

    public static void Run(World w, float seconds, Func<bool>? until = null)
    {
        int n = (int)Math.Round(seconds / ZombieDefense.Sim.World.Tick);
        for (int i = 0; i < n; i++) { w.Step(); if (until != null && until()) return; }
    }
    public static void To(World w, Phase p, float max = 1500)
    {
        Run(w, max, () => w.Cycle.Phase == p);
        if (w.Cycle.Phase != p) throw new Exception($"{p} evresine gelinmedi, {w.Cycle.Phase} evresinde");
    }
    public static void Give(World w, int wood = 0, int stone = 0, int iron = 0, int gold = 0, int food = 0)
    {
        w.Storage.Capacity = 100000;
        w.Storage.Add(ResourceKind.Wood, wood); w.Storage.Add(ResourceKind.Stone, stone); w.Storage.Add(ResourceKind.Iron, iron); w.Storage.Add(ResourceKind.Food, food); w.Wallet.AddGold(gold);
    }
    public static void Bench(World w, StructureKind k = StructureKind.ToolBench, int x = 58, int y = 60) => w.Grid.Add(new Structure { Kind = k, X = x, Y = y, Hp = 200, MaxHp = 200 });
    public static ResourceNode Node(World w, NodeKind k) => w.Resources.Nodes.Where(n => n.Kind == k).OrderBy(n => w.DistanceToCamp(n.Pos)).First();
    public static (int, int)[] Ring()
    {
        // Merkezleri 38..62 arasında 24 x 24 metrelik halka.
        var l = new System.Collections.Generic.List<(int, int)>();
        for (int i = 37; i <= 61; i += 2) for (int j = 37; j <= 61; j += 2) if (i == 37 || i == 61 || j == 37 || j == 61) l.Add((i, j + 10));
        return l.ToArray();
    }
}

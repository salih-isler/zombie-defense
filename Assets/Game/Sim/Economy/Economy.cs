using System;
using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    /// <summary>Altın ve elmas yalnız buradan değişir.</summary>
    public sealed class Wallet
    {
        public int Gold { get; private set; }
        public int Gems { get; private set; }
        /// <summary>Bu gece zombilerden düşen altın; kayıpta yarısı geri alınır.</summary>
        public int NightGold { get; private set; }

        public void BeginNight() => NightGold = 0;
        public void AddGold(int n) { if (n > 0) Gold += n; }
        public void AddZombieGold(int n) { if (n > 0) { Gold += n; NightGold += n; } }
        public void AddGems(int n) { if (n > 0) Gems += n; }
        public bool SpendGold(int n) { if (n < 0 || Gold < n) return false; Gold -= n; return true; }
        public bool SpendGems(int n) { if (n < 0 || Gems < n) return false; Gems -= n; return true; }
        /// <summary>Kaybedilen gece: kazanılanın yarısı kalır (oyuncu lehine yuvarlanır).</summary>
        public void LoseHalfOfNight() { int cut = NightGold / 2; Gold = Math.Max(0, Gold - cut); NightGold -= cut; }
        internal void RestoreGold(int gold) => Gold = gold;
        internal void Load(int gold, int gems, int nightGold) { Gold = gold; Gems = gems; NightGold = nightGold; }
    }

    /// <summary>XP yalnız zombi öldürünce gelir.</summary>
    public sealed class PlayerLevel
    {
        private readonly List<PlayerLevelConfig> _levels;
        public PlayerLevel(GameConfig c) { _levels = c.PlayerLevels; }
        public int Xp { get; internal set; }
        public int Level { get { int l = 1; while (l < _levels.Count && Xp >= _levels[l].Xp) l++; return l; } }
        public PlayerLevelConfig Limits => _levels[Level - 1];
        /// <summary>Sonraki seviyenin toplam XP'si; en üstteyse 0.</summary>
        public int NextXp => Level < _levels.Count ? _levels[Level].Xp : 0;
        /// <summary>Atlanan seviye sayısını döner.</summary>
        public int Add(int xp) { int before = Level; Xp += Math.Max(0, xp); return Level - before; }
    }

    /// <summary>Kampın deposu. Altın ve elmas sınıra girmez, burada durmaz.</summary>
    public sealed class Storage
    {
        private readonly int[] _have = new int[4];
        /// <summary>Kampın kendi yeri, her kaynak için aynı. Kurulan depolar Extra'ya eklenir.</summary>
        public int Capacity; internal readonly int[] Extra = new int[4];
        public int Limit(ResourceKind k) => Capacity + Extra[(int)k];
        public int this[ResourceKind k] => _have[(int)k];
        public bool IsFull(ResourceKind k) => _have[(int)k] >= Limit(k);

        /// <summary>Sığan miktarı döner; fazlası kaybolur. Deposu yıkılan malzeme eksilmez, yalnız yenisi sığmaz.</summary>
        public int Add(ResourceKind k, int n) { int fit = Math.Max(0, Math.Min(n, Limit(k) - _have[(int)k])); _have[(int)k] += fit; return fit; }
        public bool Take(ResourceKind k, int n) { if (n < 0 || _have[(int)k] < n) return false; _have[(int)k] -= n; return true; }
        public bool Has(Cost c) => this[ResourceKind.Wood] >= c.Wood && this[ResourceKind.Stone] >= c.Stone && this[ResourceKind.Iron] >= c.Iron;
        internal void Take(Cost c) { _have[0] -= c.Wood; _have[1] -= c.Stone; _have[2] -= c.Iron; }
        public int[] Copy() => (int[])_have.Clone();
        internal void Restore(int[] v) => Array.Copy(v, _have, _have.Length);
    }

    public sealed class Tool
    {
        public ToolKind Kind; public int Tier;
        /// <summary>Kimde: kahraman kimliği, 0 ise depoda.</summary>
        public int Holder;
    }

    public enum CraftResult { Ok, NotEnough, Locked, Busy, Invalid, NoBench }

    /// <summary>Bir alet aynı anda bir kişinindir.</summary>
    public sealed class ToolRack
    {
        private readonly World _w;
        public readonly List<Tool> Tools = new List<Tool>();
        public ToolKind Crafting { get; private set; }
        public int CraftTier { get; private set; }
        public float CraftLeft { get; private set; }
        /// <summary>Tezgâhta araştırılan alet seviyesi (Aşama 5). 1: taşa kadar.</summary>
        public int ResearchedTier = 1;

        public ToolRack(World w) { _w = w; }

        public Tool? BestFree(ToolKind kind, int minTier)
        {
            Tool? best = null;
            foreach (var t in Tools) if (t.Kind == kind && t.Holder == 0 && t.Tier >= minTier && (best == null || t.Tier > best.Tier)) best = t;
            return best;
        }

        public Cost CostOf(int tier, Tool? upgrade)
        {
            var c = _w.Config.Tools[tier].Cost;
            return upgrade == null ? c : Cost.Minus(c, _w.Config.Tools[upgrade.Tier].Cost.Half());
        }

        /// <summary>upgrade verilirse o alet yenisine dönüşür ve malzemesinin yarısı düşülür.</summary>
        public CraftResult Craft(ToolKind kind, int tier, Tool? upgrade = null)
        {
            if (kind == ToolKind.None || tier < 0 || tier >= _w.Config.Tools.Count) return CraftResult.Invalid;
            if (upgrade != null && (!Tools.Contains(upgrade) || upgrade.Kind != kind || upgrade.Tier >= tier || upgrade.Holder != 0)) return CraftResult.Invalid;
            if (!_w.Has(StructureKind.ToolBench)) return CraftResult.NoBench;
            if (Crafting != ToolKind.None) return CraftResult.Busy;
            var c = _w.Config.Tools[tier];
            if (_w.Level.Level < c.PlayerLevel || (c.NeedsResearch && tier > ResearchedTier)) return CraftResult.Locked;
            if (!_w.TryPay(CostOf(tier, upgrade))) return CraftResult.NotEnough;
            if (upgrade != null) Tools.Remove(upgrade);
            Crafting = kind; CraftTier = tier; CraftLeft = _w.Config.ToolCraftSeconds;
            return CraftResult.Ok;
        }

        public void Step(float dt)
        {
            if (Crafting == ToolKind.None) return;
            CraftLeft -= dt; if (CraftLeft > 0) return;
            Tools.Add(new Tool { Kind = Crafting, Tier = CraftTier });
            _w.Events.Add(EventType.ToolCrafted, (int)Crafting, CraftTier);
            Crafting = ToolKind.None; CraftLeft = 0;
        }

        internal void Load(ToolKind crafting, int tier, float left) { Crafting = crafting; CraftTier = tier; CraftLeft = left; }
    }
}

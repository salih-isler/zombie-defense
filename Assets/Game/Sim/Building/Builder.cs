using System;
using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    /// <summary>İnşa panelindeki bir satır: sur türü, sur kapısı, atölye ya da depo yapısı.</summary>
    public readonly struct BuildItem : IEquatable<BuildItem>
    {
        public readonly StructureKind Kind; public readonly WallTier Tier; public readonly bool Gate;
        private BuildItem(StructureKind kind, WallTier tier, bool gate) { Kind = kind; Tier = tier; Gate = gate; }
        public static BuildItem Wall(WallTier t) => new BuildItem(StructureKind.Wall, t, false);
        public static readonly BuildItem GateItem = new BuildItem(StructureKind.Wall, WallTier.Wood, true);
        public static BuildItem Of(StructureKind k) => new BuildItem(k, WallTier.Wood, false);
        /// <summary>Parmakla yol çizerek dizilebilir.</summary>
        public bool Line => Kind == StructureKind.Wall && !Gate;
        public bool Equals(BuildItem o) => Kind == o.Kind && Tier == o.Tier && Gate == o.Gate;
        public override bool Equals(object? o) => o is BuildItem b && Equals(b);
        public override int GetHashCode() => (int)Kind * 16 + (int)Tier * 2 + (Gate ? 1 : 0);
    }

    /// <summary>İnşa modunun bütün hamleleri. Her hamle öncesi durum saklanır; geri al o ana döner.</summary>
    public sealed class Builder
    {
        private sealed class Snapshot { public List<Structure> Structures = new List<Structure>(); public int[] Storage = Array.Empty<int>(); public int Gold; }

        private readonly World _w;
        private readonly Stack<Snapshot> _undo = new Stack<Snapshot>();
        /// <summary>Aşama 0 deneme sahnesi: bedel, seviye ve evre aranmaz.</summary>
        public bool Sandbox;

        public Builder(World w) { _w = w; }
        public bool IsOpen { get; private set; }
        public int UndoCount => _undo.Count;
        public float Radius => PlacementRules.Radius(_w.Config, _w.Level.Level);
        public bool CanBuildNow => Sandbox || _w.Cycle.Phase == Phase.Day || _w.Cycle.Phase == Phase.Dawn;

        public bool Open() { if (!CanBuildNow) return false; IsOpen = true; _undo.Clear(); return true; }
        /// <summary>Kapanınca zaman yeniden akar; eski hamleler artık geri alınamaz.</summary>
        public void Close() { IsOpen = false; _undo.Clear(); }

        public Cost WallCost(WallTier tier, int pieces) => _w.Config.Walls[(int)tier].Cost * pieces;
        public Cost TowerCost()
        {
            int n = _w.Grid.Count(StructureKind.Tower); var g = _w.Config.Build.TowerGold;
            return _w.Config.Build.TowerCost + new Cost(0, 0, 0, g[Math.Min(n, g.Length - 1)]);
        }

        // ---- Paneldeki yapılar ----

        public Cost CostOf(BuildItem i) => i.Kind == StructureKind.Wall ? WallCost(i.Tier, 1) : _w.Config.Building(i.Kind).Cost;
        public int LevelOf(BuildItem i) => i.Kind == StructureKind.Wall ? _w.Config.Build.WallLevel : _w.Config.Building(i.Kind).Level;
        public int LimitOf(BuildItem i) => i.Kind == StructureKind.Wall ? _w.Config.Build.MaxWalls : _w.Config.Building(i.Kind).Limit;
        public bool Unlocked(BuildItem i) => Sandbox || _w.Level.Level >= LevelOf(i);

        /// <summary>Sol alt karesi x, y olan yere şimdi kurulabilir mi? Hiçbir şeyi değiştirmez.</summary>
        public BuildResult Check(BuildItem i, int x, int y)
        {
            if (!CanBuildNow) return BuildResult.NotNow;
            if (!Unlocked(i)) return BuildResult.Locked;
            if (i.Gate && GateSpot(x, y) != null) return BuildResult.Ok; // kurulu surun üstüne bırakılınca o parça kapı olur
            if (_w.Grid.Count(i.Kind) >= LimitOf(i)) return BuildResult.LimitReached;
            var r = Spot(i.Kind, x, y); if (r != BuildResult.Ok) return r;
            return Sandbox || _w.CanPay(CostOf(i)) ? BuildResult.Ok : BuildResult.NotEnough;
        }

        public BuildResult Place(BuildItem i, int x, int y)
        {
            var r = Check(i, x, y); if (r != BuildResult.Ok) return r;
            if (i.Gate && GateSpot(x, y) is Structure wall) return ToggleGate(wall.Id);
            var before = Take(); if (!Pay(CostOf(i))) return BuildResult.NotEnough;
            float hp = MaxHpOf(i.Kind, i.Tier);
            _w.Grid.Add(new Structure { Kind = i.Kind, Tier = i.Tier, Gate = i.Gate, X = x, Y = y, Hp = hp, MaxHp = hp });
            return Done(before);
        }

        /// <summary>Kapı bırakılan yerin ortasındaki sur parçası; zaten kapıysa null.</summary>
        public Structure? GateSpot(int x, int y)
        {
            for (int cy = y + 1; cy >= y; cy--) for (int cx = x + 1; cx >= x; cx--) { int id = _w.Grid.At(cx, cy); if (id <= 0) continue; var s = _w.Grid.Find(id)!; if (s.Kind == StructureKind.Wall && !s.Gate) return s; }
            return null;
        }

        /// <summary>
        /// Bırakılan yeri düzeltir: sur parçası yanındaki sura boşluksuz oturur, diğer yapı en yakın uygun kareye kayar.
        /// Bir kare çevrede uygun yer yoksa yer değişmez.
        /// </summary>
        public (int x, int y) Snap(BuildItem i, Vec2 p, int ignoreId = 0)
        {
            int x = (int)Math.Round(p.X) - 1, y = (int)Math.Round(p.Y) - 1; if (i.Gate && GateSpot(x, y) is Structure wall) return (wall.X, wall.Y);
            float best = float.MaxValue; int bx = x, by = y;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = x + dx, cy = y + dy; if (Spot(i.Kind, cx, cy, ignoreId) != BuildResult.Ok) continue;
                    float d = Vec2.Distance(new Vec2(cx + 1, cy + 1), p); if (i.Kind == StructureKind.Wall && !Touches(cx, cy, ignoreId)) d += 1.2f;
                    if (d < best) { best = d; bx = cx; by = cy; }
                }
            return (bx, by);
        }
        private bool Touches(int x, int y, int ignoreId)
        {
            foreach (var s in _w.Grid.Structures) if (s.Kind == StructureKind.Wall && s.Id != ignoreId && Math.Abs(s.X - x) + Math.Abs(s.Y - y) == Structure.Size && (s.X == x || s.Y == y)) return true;
            return false;
        }

        /// <summary>Yer uygunluğu. Atölye ve depo ayrıca kaynağın üstüne kurulmaz.</summary>
        private BuildResult Spot(StructureKind k, int x, int y, int ignoreId = 0)
        {
            var r = PlacementRules.CheckSpot(_w.Grid, _w.Config, k, x, y, Radius, ignoreId); if (r != BuildResult.Ok || !GameConfig.IsBuilding(k)) return r;
            foreach (var n in _w.Resources.Nodes) if (Vec2.Distance(n.Pos, new Vec2(x + 1, y + 1)) < 2f) return BuildResult.Blocked;
            return BuildResult.Ok;
        }
        public BuildResult CheckMove(int id, int x, int y) { var s = _w.Grid.Find(id); return s == null ? BuildResult.Invalid : !CanBuildNow ? BuildResult.NotNow : Spot(s.Kind, x, y, id); }

        public float MaxHpOf(StructureKind k, WallTier t) => k == StructureKind.Wall ? _w.Config.Walls[(int)t].Hp : k == StructureKind.Tower ? _w.Config.Build.TowerHp : _w.Config.Building(k).Hp;

        /// <summary>
        /// Parmağın sürüklendiği köşe noktalarından 2 metrelik parça dizisi çıkarır.
        /// Her doğru önce yatay, sonra dikey yürünür; köşe parçası ortaktır. Dolu yerler atlanır.
        /// </summary>
        public void PlanWalls(IReadOnlyList<Vec2> path, List<(int x, int y)> result)
        {
            result.Clear();
            if (path.Count == 0) return;
            int x = (int)Math.Floor(path[0].X) - 1, y = (int)Math.Floor(path[0].Y) - 1;
            AddPiece(x, y, result);
            for (int i = 1; i < path.Count; i++)
            {
                int stepsX = (int)Math.Round((path[i].X - (x + 1)) / Structure.Size), stepsY = (int)Math.Round((path[i].Y - (y + 1)) / Structure.Size);
                for (int s = Math.Abs(stepsX); s > 0; s--) { x += Math.Sign(stepsX) * Structure.Size; AddPiece(x, y, result); }
                for (int s = Math.Abs(stepsY); s > 0; s--) { y += Math.Sign(stepsY) * Structure.Size; AddPiece(x, y, result); }
            }
        }

        private void AddPiece(int x, int y, List<(int x, int y)> result)
        {
            foreach (var p in result) if (Math.Abs(p.x - x) < Structure.Size && Math.Abs(p.y - y) < Structure.Size) return;
            if (PlacementRules.CheckSpot(_w.Grid, _w.Config, StructureKind.Wall, x, y, Radius) == BuildResult.Ok) result.Add((x, y));
        }

        public BuildResult PlaceWalls(WallTier tier, IReadOnlyList<(int x, int y)> pieces)
        {
            if (!CanBuildNow) return BuildResult.NotNow;
            if (!Sandbox && _w.Level.Level < _w.Config.Build.WallLevel) return BuildResult.Locked;
            if (pieces.Count == 0) return BuildResult.Invalid;
            if (_w.Grid.Count(StructureKind.Wall) + pieces.Count > _w.Config.Build.MaxWalls) return BuildResult.LimitReached;
            foreach (var p in pieces)
            {
                var r = PlacementRules.CheckSpot(_w.Grid, _w.Config, StructureKind.Wall, p.x, p.y, Radius);
                if (r != BuildResult.Ok) return r;
            }
            for (int i = 0; i < pieces.Count; i++)
                for (int j = i + 1; j < pieces.Count; j++)
                    if (Math.Abs(pieces[i].x - pieces[j].x) < Structure.Size && Math.Abs(pieces[i].y - pieces[j].y) < Structure.Size) return BuildResult.Blocked;
            var before = Take();
            if (!Pay(WallCost(tier, pieces.Count))) return BuildResult.NotEnough;
            float hp = _w.Config.Walls[(int)tier].Hp;
            foreach (var p in pieces) _w.Grid.Add(new Structure { Kind = StructureKind.Wall, Tier = tier, X = p.x, Y = p.y, Hp = hp, MaxHp = hp });
            return Done(before);
        }

        public BuildResult PlaceTower(int x, int y)
        {
            if (!CanBuildNow) return BuildResult.NotNow;
            if (!Sandbox && _w.Level.Level < _w.Config.Build.TowerLevel) return BuildResult.Locked;
            if (!Sandbox && _w.Grid.Count(StructureKind.Tower) >= _w.Level.Limits.Towers) return BuildResult.LimitReached;
            var r = PlacementRules.CheckSpot(_w.Grid, _w.Config, StructureKind.Tower, x, y, Radius);
            if (r != BuildResult.Ok) return r;
            var before = Take();
            if (!Pay(TowerCost())) return BuildResult.NotEnough;
            float hp = _w.Config.Build.TowerHp;
            _w.Grid.Add(new Structure { Kind = StructureKind.Tower, X = x, Y = y, Hp = hp, MaxHp = hp });
            return Done(before);
        }

        public BuildResult Move(int id, int x, int y)
        {
            var r = CheckMove(id, x, y);
            if (r != BuildResult.Ok) return r;
            var before = Take();
            _w.Grid.Move(_w.Grid.Find(id)!, x, y);
            return Done(before);
        }

        public BuildResult Demolish(int id)
        {
            var s = _w.Grid.Find(id);
            if (s == null) return BuildResult.Invalid;
            if (!CanBuildNow) return BuildResult.NotNow;
            var before = Take();
            if (!Sandbox) _w.Refund(BaseCost(s).Half());
            _w.Grid.Remove(s);
            return Done(before);
        }

        public BuildResult ToggleGate(int id)
        {
            var s = _w.Grid.Find(id);
            if (s == null || s.Kind != StructureKind.Wall) return BuildResult.Invalid;
            if (!CanBuildNow) return BuildResult.NotNow;
            var before = Take();
            s.Gate = !s.Gate; _w.Grid.Touch();
            return Done(before);
        }

        public Cost UpgradeCost(Structure s) =>
            s.Kind != StructureKind.Wall || s.Tier == WallTier.Iron ? default : _w.Config.Walls[(int)s.Tier + 1].Cost;

        public BuildResult Upgrade(int id)
        {
            var s = _w.Grid.Find(id);
            if (s == null || s.Kind != StructureKind.Wall || s.Tier == WallTier.Iron) return BuildResult.Invalid;
            if (!CanBuildNow) return BuildResult.NotNow;
            var before = Take();
            if (!Pay(UpgradeCost(s))) return BuildResult.NotEnough;
            s.Tier++; s.MaxHp = s.Hp = _w.Config.Walls[(int)s.Tier].Hp; _w.Grid.Touch();
            return Done(before);
        }

        public Cost RepairCost(Structure s) => s.Hp >= s.MaxHp ? default : BaseCost(s).ScaledUp(1f - s.Hp / s.MaxHp);

        public BuildResult Repair(int id)
        {
            var s = _w.Grid.Find(id);
            if (s == null || s.Hp >= s.MaxHp) return BuildResult.Invalid;
            if (!CanBuildNow) return BuildResult.NotNow;
            var before = Take();
            if (!Pay(RepairCost(s))) return BuildResult.NotEnough;
            s.Hp = s.MaxHp; _w.Grid.Touch();
            return Done(before);
        }

        /// <summary>Parası yettiği kadarını onarır; onarılan sayısını döner.</summary>
        public int RepairAll() => ForAll(s => s.Hp < s.MaxHp, s => { if (!Pay(RepairCost(s))) return false; s.Hp = s.MaxHp; return true; });

        /// <summary>Verilen seviyedeki bütün surları parası yettiği kadar yükseltir.</summary>
        public int UpgradeAll(WallTier from) => from == WallTier.Iron ? 0 : ForAll(s => s.Kind == StructureKind.Wall && s.Tier == from, s =>
        {
            if (!Pay(UpgradeCost(s))) return false;
            s.Tier++; s.MaxHp = s.Hp = _w.Config.Walls[(int)s.Tier].Hp; return true;
        });

        private int ForAll(Func<Structure, bool> pick, Func<Structure, bool> act)
        {
            if (!CanBuildNow) return 0;
            var before = Take(); int n = 0;
            foreach (var s in _w.Grid.Structures) if (pick(s)) { if (!act(s)) break; n++; }
            if (n > 0) { _w.Grid.Touch(); Done(before); }
            return n;
        }

        public bool Undo()
        {
            if (_undo.Count == 0) return false;
            var s = _undo.Pop();
            _w.Grid.Clear();
            foreach (var x in s.Structures) _w.Grid.Add(x);
            _w.Storage.Restore(s.Storage); _w.Wallet.RestoreGold(s.Gold);
            _w.RefreshBuildings(); _w.Events.Add(EventType.StructuresChanged);
            return true;
        }

        /// <summary>Kamp surla çevriliyse ve kapı yoksa true: kahramanlar çıkamaz, arayüz uyarır.</summary>
        public bool CampSealed() => !_w.Paths.CanReachOutside();

        private Cost BaseCost(Structure s) => s.Kind == StructureKind.Wall ? _w.Config.Walls[(int)s.Tier].Cost : s.Kind == StructureKind.Tower ? _w.Config.Build.TowerCost : _w.Config.Building(s.Kind).Cost;
        private bool Pay(Cost c) => Sandbox || _w.TryPay(c);
        private Snapshot Take()
        {
            var s = new Snapshot { Storage = _w.Storage.Copy(), Gold = _w.Wallet.Gold };
            foreach (var x in _w.Grid.Structures) s.Structures.Add(x.Clone());
            return s;
        }
        private BuildResult Done(Snapshot before)
        {
            if (IsOpen) _undo.Push(before);
            _w.RefreshBuildings(); _w.Events.Add(EventType.StructuresChanged);
            return BuildResult.Ok;
        }
    }
}

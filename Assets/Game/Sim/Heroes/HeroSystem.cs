using System;

namespace ZombieDefense.Sim
{
    /// <summary>Kahraman durum makinesi: çalışma, dönüş, ateş başı, nöbet.</summary>
    public sealed class HeroSystem
    {
        private readonly World _w; private readonly GameConfig _c;
        public HeroSystem(World w) { _w = w; _c = w.Config; }

        private bool HalfSpeed(Hero h) => h.Injured;
        private float WorkFactor(Hero h) => HalfSpeed(h) ? _c.HeroRules.InjuredFactor : 1f;

        // ---- Komutlar ----

        public AssignResult CanWork(Hero h)
        {
            if (_w.Cycle.Phase != Phase.Day || h.State == HeroState.Down) return AssignResult.NotNow;
            if (h.Injured && _w.Heroes.Count > 1) return AssignResult.Injured;
            return AssignResult.Ok;
        }

        public AssignResult Assign(Hero h, Job job)
        {
            var can = CanWork(h); if (can != AssignResult.Ok) return can;
            if (job.Kind == JobKind.Gather)
            {
                var node = _w.FindNode(job.NodeId);
                if (node == null) return AssignResult.Invalid;
                job.Node = node.Kind;
                if (node.Empty) { node = _w.Resources.NearestAvailable(job.Node, node.Pos); if (node == null) return AssignResult.Invalid; job.NodeId = node.Id; }
                var res = ResourceMap.ToResource(node.Kind);
                if (res.HasValue && _w.Storage.IsFull(res.Value)) return AssignResult.StorageFull;
                if (!TakeTool(h, _c.Node(node.Kind))) { _w.Events.Add(EventType.NoToolAvailable, h.Id, (int)node.Kind); return AssignResult.NoTool; }
                // Başka kaynağa geçiyorsa elindekini önce kampa bırakır.
                bool carryHome = h.Cargo > 0 && h.CargoKind != node.Kind && ResourceMap.ToResource(h.CargoKind) != ResourceMap.ToResource(node.Kind);
                if (carryHome) { h.Job = job; return StartReturn(h) ? AssignResult.Ok : AssignResult.NoPath; }
                if (!SetPath(h, node.Pos)) return Fail(h);
                h.State = HeroState.GoToNode;
            }
            else if (job.Kind == JobKind.Explore)
            {
                var p = job.Point;
                if (p.X < 0 || p.Y < 0 || p.X > _c.Map.Width || p.Y > _c.Map.Height) return AssignResult.Invalid;
                ReturnTool(h);
                if (!SetPath(h, p)) return Fail(h);
                h.State = HeroState.Exploring;
            }
            else return AssignResult.Invalid;
            h.Job = job;
            return AssignResult.Ok;
        }

        private AssignResult Fail(Hero h)
        {
            if (!h.OnJob) { ReturnTool(h); h.Job = default; }
            _w.Events.Add(EventType.NoPath, h.Id);
            return AssignResult.NoPath;
        }

        public void Recall(Hero h)
        {
            h.Job = default;
            if (h.OnJob) StartReturn(h);
        }

        /// <summary>Bekleyen ya da nöbet tutan hemen yeni yerine yürür; işteki, işi bitince gider.</summary>
        internal void PostChanged(Hero h) { if (h.State == HeroState.Home || h.State == HeroState.OnGuard) Stand(h, h.State); }

        private bool TakeTool(Hero h, NodeConfig n)
        {
            if (n.Tool == ToolKind.None) { ReturnTool(h); return true; }
            var best = _w.Tools.BestFree(n.Tool, n.MinToolTier);
            // Dışarıdaki kahraman elindekiyle devam eder; depoya uzaktan uzanamaz.
            if (h.Tool != null && h.Tool.Kind == n.Tool && h.Tool.Tier >= n.MinToolTier && (h.OnJob || best == null || best.Tier <= h.Tool.Tier)) return true;
            if (best == null) return false;
            ReturnTool(h); best.Holder = h.Id; h.Tool = best; return true;
        }

        private void ReturnTool(Hero h) { if (h.Tool != null) { h.Tool.Holder = 0; h.Tool = null; } }

        // ---- Hareket ----

        private bool SetPath(Hero h, Vec2 to)
        {
            if (!_w.Paths.Find(h.Pos, to, h.Path)) return false;
            h.PathIndex = 0; h.PathVersion = _w.Grid.Version; return true;
        }

        private bool StartReturn(Hero h)
        {
            h.State = HeroState.Returning; h.RetryPath = 0;
            bool ok = SetPath(h, _w.Door);
            if (!ok) { h.Path.Clear(); h.PathIndex = 0; h.RetryPath = 1f; _w.Events.Add(EventType.NoPath, h.Id); }
            return ok;
        }

        /// <summary>true: hedefe (reach kadar yakına) ulaştı.</summary>
        private bool Walk(Hero h, Vec2 target, float reach, float dt)
        {
            if (Vec2.Distance(h.Pos, target) <= reach) return true;
            if (h.PathVersion != _w.Grid.Version || h.PathIndex >= h.Path.Count)
            {
                h.RetryPath -= dt; if (h.RetryPath > 0) return false;
                if (!SetPath(h, target)) { h.RetryPath = 1f; return false; }
                h.RetryPath = 0;
            }
            float step = _c.HeroRules.Speed * WorkFactor(h) * dt;
            while (step > 0 && h.PathIndex < h.Path.Count)
            {
                var d = h.Path[h.PathIndex] - h.Pos; float len = d.Length;
                if (len <= step) { h.Pos = h.Path[h.PathIndex++]; step -= len; }
                else { h.Facing = d * (1f / len); h.Pos += h.Facing * step; step = 0; }
            }
            return Vec2.Distance(h.Pos, target) <= reach;
        }

        // ---- Adım ----

        public void Step(float dt)
        {
            for (int i = 0; i < _w.Heroes.Count; i++)
            {
                var h = _w.Heroes[i]; h.Prev = h.Pos;
                if (h.State == HeroState.Down) continue;
                if (Vec2.DistanceSq(h.LastReveal, h.Pos) >= 1f && !_c.Map.InCamp(h.Pos)) { h.LastReveal = h.Pos; _w.Fog.Reveal(h.Pos, _c.Map.HeroVisionRadius); }
                if (h.OnJob || h.State == HeroState.OnGuard) Shoot(h, dt);
                switch (h.State)
                {
                    case HeroState.GoToNode: GoToNode(h, dt); break;
                    case HeroState.Gathering: Gather(h, dt); break;
                    case HeroState.Exploring:
                        _w.CheckSurvivors(h);
                        if (h.State == HeroState.Exploring && Walk(h, h.Job.Point, 0.3f, dt)) { h.Job = default; StartReturn(h); }
                        break;
                    case HeroState.Returning:
                        _w.CheckSurvivors(h);
                        if (Walk(h, _w.Door, 0.05f, dt)) { h.State = HeroState.Unloading; h.Timer = _c.HeroRules.TurnaroundSeconds; }
                        break;
                    case HeroState.Unloading:
                        h.Timer -= dt; if (h.Timer <= 0) FinishUnload(h);
                        break;
                    case HeroState.Home: case HeroState.OnGuard: Walk(h, h.Post, 0.05f, dt); break;
                    case HeroState.ByFire: if (Walk(h, _w.FireSeat(h), 0.05f, dt)) h.Facing = (_w.FirePosition - h.Pos).Normalized; break;
                }
            }
        }

        private void GoToNode(Hero h, float dt)
        {
            var n = _w.FindNode(h.Job.NodeId);
            if (n == null || n.Empty) { NextNodeOrHome(h); return; }
            if (Walk(h, n.Pos, ResourceMap.NodeReach, dt)) { h.State = HeroState.Gathering; h.Timer = 0; h.Facing = (n.Pos - h.Pos).Normalized; }
        }

        private void Gather(Hero h, float dt)
        {
            var n = _w.FindNode(h.Job.NodeId);
            if (n == null || n.Empty) { NextNodeOrHome(h); return; }
            var cfg = _c.Node(n.Kind); int room = _w.BagCapacity(h, n.Kind);
            float speed = WorkFactor(h) * (1f + _c.HeroRules.SkillStep * (_c.Hero(h.Kind).GatherSkill - 3)) * _w.GatherFactor * (h.Tool != null ? _c.Tools[h.Tool.Tier].Speed : 1f);
            h.Timer += dt * speed;
            while (h.Timer >= cfg.Seconds && h.Cargo < room && !n.Empty)
            {
                h.Timer -= cfg.Seconds; h.CargoKind = n.Kind; h.Cargo++;
                if (!n.Infinite) { n.Amount--; if (n.Empty) _w.Events.Add(EventType.NodeDepleted, n.Id, (int)n.Kind, 0, n.Pos); }
                _w.Events.Add(EventType.ResourceGathered, h.Id, n.Id, 1, n.Pos);
            }
            if (h.Cargo >= room) StartReturn(h);
            else if (n.Empty) NextNodeOrHome(h);
        }

        private void NextNodeOrHome(Hero h)
        {
            var n = _w.Resources.NearestAvailable(h.Job.Node, h.Pos);
            if (n != null && SetPath(h, n.Pos)) { h.Job.NodeId = n.Id; h.State = HeroState.GoToNode; return; }
            h.Job = default; StartReturn(h);
        }

        private void FinishUnload(Hero h)
        {
            bool full = false;
            if (h.Cargo > 0)
            {
                var res = ResourceMap.ToResource(h.CargoKind); int got;
                if (res.HasValue) { got = _w.Storage.Add(res.Value, h.Cargo); full = _w.Storage.IsFull(res.Value); if (full) _w.Events.Add(EventType.StorageFull, (int)res.Value); }
                else { got = (int)Math.Round(h.Cargo * _w.GoldVeinFactor()); _w.Wallet.AddGold(got); }
                if (res == ResourceKind.Wood) { _w.TotalWood += h.Cargo; _w.CheckQuests(); }
                _w.Events.Add(EventType.ResourceDelivered, h.Id, (int)h.CargoKind, got, h.Pos);
                h.Cargo = 0;
            }
            h.State = HeroState.Home;
            var job = h.Job;
            if (job.Kind == JobKind.Gather && _w.Cycle.Phase == Phase.Day)
            {
                // Dolan depo yalnız o kaynağın işini durdurur.
                if (!full || h.CargoKind != job.Node) if (Assign(h, job) == AssignResult.Ok) return;
            }
            GoHome(h);
        }

        /// <summary>İşi biten kahraman: gündüz nöbet yerinde bekler, akşam ateş başına, gece nöbete geçer.</summary>
        public void GoHome(Hero h)
        {
            h.Job = default; ReturnTool(h);
            if (_w.Cycle.Phase == Phase.Night) Guard(h); else Stand(h, _w.Cycle.Phase == Phase.Dusk ? HeroState.ByFire : HeroState.Home);
        }

        /// <summary>Durumu değiştirir; yeni hedefe bulunduğu yerden yürür.</summary>
        internal void Stand(Hero h, HeroState s) { h.State = s; h.Path.Clear(); h.PathIndex = 0; h.RetryPath = 0; }
        public void Guard(Hero h) { Stand(h, HeroState.OnGuard); h.Ammo = _w.Weapon(h).Magazine; h.ReloadLeft = 0; }

        // ---- Ateş ----

        private void Shoot(Hero h, float dt)
        {
            var c = _w.Weapon(h);
            if (h.ShotTimer > 0) h.ShotTimer -= dt;
            if (h.ReloadLeft > 0) { h.ReloadLeft -= dt; if (h.ReloadLeft <= 0) h.Ammo = c.Magazine; else return; }
            if (h.ShotTimer > 0 || _w.Zombies.Count == 0) return;
            int t = -1;
            if (h.PriorityTarget != 0)
            {
                t = _w.Zombies.IndexOf(h.PriorityTarget);
                if (t < 0) h.PriorityTarget = 0;
                else if (_w.Zombies.Hp[t] <= 0 || Vec2.Distance(_w.Zombies.Pos(t), h.Pos) > c.Range) t = -1;
            }
            if (t < 0) t = _w.ZGrid.Nearest(_w.Zombies, h.Pos, c.Range);
            if (t < 0) return;
            var target = _w.Zombies.Pos(t);
            if (!h.Moving) h.Facing = (target - h.Pos).Normalized;
            h.ShotTimer += 1f / _w.FireRate(h);
            float dmg = _w.ShotDamage(h) * c.Pellets;
            _w.Events.Add(EventType.ShotFired, h.Id, _w.Zombies.Id[t], dmg, h.Pos, target);
            if (c.ProjectileSpeed > 0)
            {
                if (!_w.Zombies.Attacking[t] && _w.Zombies.Stun[t] <= 0)
                {
                    float time = Vec2.Distance(h.Pos, target) / c.ProjectileSpeed, v = _c.Zombies[_w.Zombies.Kind[t]].Speed;
                    target += new Vec2(_w.Zombies.FacingX[t], _w.Zombies.FacingY[t]) * (v * time); // önüne nişan
                }
                _w.Projectiles.Add(h.Kind, h.Item, h.Pos, target, c.ProjectileSpeed, dmg, c.StunSeconds, c.SplashRadius);
            }
            else if (c.SplashRadius > 0) _w.HitArea(target, c.SplashRadius, dmg, c.StunSeconds, h.Pos); // saçma, hedefin yanındakileri de vurur
            else _w.HitZombie(t, dmg, c.StunSeconds, h.Pos);
            if (c.Magazine > 0 && --h.Ammo <= 0) h.ReloadLeft = c.ReloadSeconds;
        }
    }
}

using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    public enum HeroState { Home, GoToNode, Gathering, Returning, Unloading, Exploring, ByFire, OnRoof, Down }
    public enum JobKind { None, Gather, Explore }

    public struct Job { public JobKind Kind; public NodeKind Node; public int NodeId; public Vec2 Point; }
    public enum AssignResult { Ok, NotNow, Injured, NoTool, NoPath, StorageFull, Invalid }

    public sealed class Hero
    {
        public int Id; public HeroKind Kind;
        public Vec2 Pos, Prev, Facing = new Vec2(1, 0);
        public float Hp, MaxHp;
        public HeroState State = HeroState.Home;
        public Job Job, LastJob;
        public NodeKind CargoKind; public int Cargo;
        public Tool? Tool;
        public float Timer, ShotTimer, ReloadLeft, RetryPath;
        public int Ammo;
        /// <summary>Bugün yaralı: çalışamaz (tek kahramansa yarı hızda çalışır).</summary>
        public bool Injured;
        public int DamageLevel, RateLevel, HpLevel, BagLevel;
        /// <summary>Verilen silah; None ise kendi silahını kullanır.</summary>
        public ItemKind Item;
        public int RoofSlot = -1;
        public int PriorityTarget;
        internal readonly List<Vec2> Path = new List<Vec2>(64);
        internal Vec2 LastReveal;
        internal int PathIndex, PathVersion = -1;

        /// <summary>Evin korumasında değil: zombiler saldırabilir, kendisi savunur.</summary>
        public bool Outside => State == HeroState.GoToNode || State == HeroState.Gathering || State == HeroState.Returning || State == HeroState.Exploring;
        public bool Moving => State == HeroState.GoToNode || State == HeroState.Returning || State == HeroState.Exploring;
    }
}

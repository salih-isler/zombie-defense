using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    /// <summary>Home: işi yok, nöbet yerinde bekler. OnGuard: gece aynı yerde ateş eder.</summary>
    public enum HeroState { Home, GoToNode, Gathering, Returning, Unloading, Exploring, ByFire, OnGuard, Down }
    public enum JobKind { None, Gather, Explore }

    public struct Job { public JobKind Kind; public NodeKind Node; public int NodeId; public Vec2 Point; }
    public enum AssignResult { Ok, NotNow, Injured, NoTool, NoPath, StorageFull, Invalid }

    public sealed class Hero
    {
        public int Id; public HeroKind Kind;
        public Vec2 Pos, Prev, Facing = new Vec2(1, 0);
        public float Hp, MaxHp;
        public HeroState State = HeroState.Home;
        public Job Job;
        public NodeKind CargoKind; public int Cargo;
        public Tool? Tool;
        public float Timer, ShotTimer, ReloadLeft, RetryPath;
        public int Ammo;
        /// <summary>Bugün yaralı: çalışamaz (tek kahramansa yarı hızda çalışır).</summary>
        public bool Injured;
        public int DamageLevel, RateLevel, HpLevel, BagLevel;
        /// <summary>Verilen silah; None ise kendi silahını kullanır.</summary>
        public ItemKind Item;
        /// <summary>Oyuncunun seçtiği nöbet yeri: kampın içinde ya da dışarıda.</summary>
        public Vec2 Post;
        public int PriorityTarget;
        internal readonly List<Vec2> Path = new List<Vec2>(64);
        internal Vec2 LastReveal;
        internal int PathIndex, PathVersion = -1;

        /// <summary>Toplamada, keşifte ya da dönüş yolunda.</summary>
        public bool OnJob => State == HeroState.GoToNode || State == HeroState.Gathering || State == HeroState.Returning || State == HeroState.Exploring;
        public bool Moving => State == HeroState.GoToNode || State == HeroState.Returning || State == HeroState.Exploring;
    }
}

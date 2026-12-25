namespace ZombieDefense.Sim
{
    /// <summary>Zombi bir nesne değil, bu dizilerde bir satırdır. Silinen satırın yerine sonuncu gelir.</summary>
    public sealed class ZombieStore
    {
        public readonly int Capacity;
        public int Count;
        public readonly float[] X, Y, PrevX, PrevY, FacingX, FacingY, PushX, PushY, Hp, MaxHp, AttackTimer, Stun, Anim, Flash;
        public readonly byte[] Kind;
        /// <summary>Birleşme katı (D2): 2 ise iki zombinin canı, vuruşu, altını ve XP'si.</summary>
        public readonly int[] Mult;
        public readonly bool[] Attacking;
        /// <summary>Kalıcı kimlik; öncelikli hedef ve görüntü bunu izler.</summary>
        public readonly int[] Id;
        private int _nextId = 1;

        public ZombieStore(int capacity)
        {
            Capacity = capacity;
            X = new float[capacity]; Y = new float[capacity]; PrevX = new float[capacity]; PrevY = new float[capacity];
            FacingX = new float[capacity]; FacingY = new float[capacity]; PushX = new float[capacity]; PushY = new float[capacity];
            Hp = new float[capacity]; MaxHp = new float[capacity]; AttackTimer = new float[capacity]; Stun = new float[capacity];
            Anim = new float[capacity]; Flash = new float[capacity]; Kind = new byte[capacity]; Mult = new int[capacity]; Attacking = new bool[capacity]; Id = new int[capacity];
        }

        public bool Full => Count >= Capacity;

        public int Add(ZombieKind kind, Vec2 p, float hp, int mult, float animOffset)
        {
            int i = Count++;
            X[i] = PrevX[i] = p.X; Y[i] = PrevY[i] = p.Y; FacingX[i] = -1; FacingY[i] = 0; PushX[i] = PushY[i] = 0;
            Hp[i] = MaxHp[i] = hp * mult; AttackTimer[i] = 0; Stun[i] = 0; Anim[i] = animOffset; Flash[i] = 0;
            Kind[i] = (byte)kind; Mult[i] = mult; Attacking[i] = false; Id[i] = _nextId++;
            return i;
        }

        public void RemoveAt(int i)
        {
            int l = --Count; if (i == l) return;
            X[i] = X[l]; Y[i] = Y[l]; PrevX[i] = PrevX[l]; PrevY[i] = PrevY[l]; FacingX[i] = FacingX[l]; FacingY[i] = FacingY[l];
            PushX[i] = PushX[l]; PushY[i] = PushY[l]; Hp[i] = Hp[l]; MaxHp[i] = MaxHp[l]; AttackTimer[i] = AttackTimer[l]; Stun[i] = Stun[l];
            Anim[i] = Anim[l]; Flash[i] = Flash[l]; Kind[i] = Kind[l]; Mult[i] = Mult[l]; Attacking[i] = Attacking[l]; Id[i] = Id[l];
        }

        public int IndexOf(int id) { for (int i = 0; i < Count; i++) if (Id[i] == id) return i; return -1; }
        public Vec2 Pos(int i) => new Vec2(X[i], Y[i]);
        public void Clear() => Count = 0;
    }
}

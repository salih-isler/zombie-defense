using System;
using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    public enum StructureKind { Wall, Tower }

    /// <summary>Kurulmuş yapı. Sur ve kule 2 x 2 karedir; X, Y sol alt karedir.</summary>
    public sealed class Structure
    {
        public const int Size = 2;
        public int Id;
        public StructureKind Kind;
        public WallTier Tier;
        public bool Gate;
        public int X, Y;
        public float Hp, MaxHp;
        public Vec2 Center => new Vec2(X + Size * 0.5f, Y + Size * 0.5f);
        public Structure Clone() => (Structure)MemberwiseClone();
    }

    /// <summary>1 metrelik kareler: hangi karede hangi yapı var.</summary>
    public sealed class BuildGrid
    {
        public const int Free = 0, HouseCell = -1;
        public readonly int Width, Height;
        /// <summary>0 boş, -1 ev, pozitif: yapı kimliği.</summary>
        public readonly int[] Cells;
        private readonly Dictionary<int, Structure> _byId = new Dictionary<int, Structure>();
        private readonly List<Structure> _list = new List<Structure>();
        /// <summary>Her değişiklikte artar; akış alanı buna bakarak yenilenir.</summary>
        public int Version { get; private set; }
        public int NextId = 1;

        public BuildGrid(MapConfig map)
        {
            Width = (int)map.Width; Height = (int)map.Height;
            Cells = new int[Width * Height];
            for (int y = (int)(map.HouseY - map.HouseHalf); y < (int)(map.HouseY + map.HouseHalf); y++)
                for (int x = (int)(map.HouseX - map.HouseHalf); x < (int)(map.HouseX + map.HouseHalf); x++)
                    Cells[y * Width + x] = HouseCell;
        }

        public IReadOnlyList<Structure> Structures => _list;
        public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public int At(int x, int y) => Inside(x, y) ? Cells[y * Width + x] : HouseCell;
        public int At(Vec2 p) => At((int)Math.Floor(p.X), (int)Math.Floor(p.Y));
        public Structure? Find(int id) => _byId.TryGetValue(id, out var s) ? s : null;
        public int Count(StructureKind kind) { int n = 0; foreach (var s in _list) if (s.Kind == kind) n++; return n; }

        public void Add(Structure s)
        {
            if (s.Id == 0) s.Id = NextId++;
            else if (s.Id >= NextId) NextId = s.Id + 1;
            _byId.Add(s.Id, s); _list.Add(s); Fill(s, s.Id); Version++;
        }

        public void Remove(Structure s) { _byId.Remove(s.Id); _list.Remove(s); Fill(s, Free); Version++; }

        public void Move(Structure s, int x, int y) { Fill(s, Free); s.X = x; s.Y = y; Fill(s, s.Id); Version++; }

        /// <summary>Can veya kapı değişince yol maliyeti de değişir.</summary>
        public void Touch() => Version++;

        public void Clear() { for (int i = _list.Count - 1; i >= 0; i--) Remove(_list[i]); }

        private void Fill(Structure s, int value)
        {
            for (int y = s.Y; y < s.Y + Structure.Size; y++)
                for (int x = s.X; x < s.X + Structure.Size; x++) Cells[y * Width + x] = value;
        }
    }
}

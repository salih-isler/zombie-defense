namespace ZombieDefense.Sim
{
    /// <summary>2 metrelik hücrelere sayarak sıralama. Her adımda baştan kurulur, bellek ayırmaz.</summary>
    public sealed class SpatialGrid
    {
        public const float Cell = 2f;
        public readonly int Cols, Rows;
        /// <summary>Hücre c'nin üyeleri: Items[Start[c]] .. Items[Start[c+1]-1]</summary>
        public readonly int[] Start, Items;
        private readonly int[] _cellOf;

        public SpatialGrid(float width, float height, int capacity)
        {
            Cols = (int)(width / Cell) + 1; Rows = (int)(height / Cell) + 1;
            Start = new int[Cols * Rows + 1]; Items = new int[capacity]; _cellOf = new int[capacity];
        }

        public int Col(float x) { int c = (int)(x / Cell); return c < 0 ? 0 : c >= Cols ? Cols - 1 : c; }
        public int Row(float y) { int r = (int)(y / Cell); return r < 0 ? 0 : r >= Rows ? Rows - 1 : r; }

        public void Build(float[] x, float[] y, int count)
        {
            System.Array.Clear(Start, 0, Start.Length);
            for (int i = 0; i < count; i++) { int c = Row(y[i]) * Cols + Col(x[i]); _cellOf[i] = c; Start[c + 1]++; }
            for (int c = 1; c < Start.Length; c++) Start[c] += Start[c - 1];
            // Sondan başa yerleştirme; bitince Start[c] yeniden hücre başını gösterir.
            for (int i = 0; i < count; i++) Items[Start[_cellOf[i]]++] = i;
            for (int c = Start.Length - 1; c > 0; c--) Start[c] = Start[c - 1];
            Start[0] = 0;
        }

        /// <summary>Yarıçap içindeki en yakın zombi; yoksa -1.</summary>
        public int Nearest(ZombieStore z, Vec2 p, float radius)
        {
            int best = -1; float bestSq = radius * radius;
            int c0 = Col(p.X - radius), c1 = Col(p.X + radius), r0 = Row(p.Y - radius), r1 = Row(p.Y + radius);
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                    for (int k = Start[r * Cols + c], e = Start[r * Cols + c + 1]; k < e; k++)
                    {
                        int i = Items[k]; if (i >= z.Count || z.Hp[i] <= 0) continue;
                        float dx = z.X[i] - p.X, dy = z.Y[i] - p.Y, d = dx * dx + dy * dy;
                        if (d < bestSq || (d == bestSq && best < 0)) { bestSq = d; best = i; }
                    }
            return best;
        }
    }
}

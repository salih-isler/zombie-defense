namespace ZombieDefense.Sim
{
    /// <summary>Ağır döngünün takılabilir ucu: burada düz C#, Unity'de Burst (Game.SimJobs).</summary>
    public interface ICrowdKernels
    {
        void Separate(ZombieStore z, SpatialGrid g);
    }

    public sealed class ManagedCrowdKernels : ICrowdKernels
    {
        public unsafe void Separate(ZombieStore z, SpatialGrid g)
        {
            fixed (float* x = z.X, y = z.Y, px = z.PushX, py = z.PushY)
            fixed (int* start = g.Start, items = g.Items)
                CrowdKernels.Separate(x, y, px, py, z.Count, start, items, g.Cols, g.Rows, 0, z.Count);
        }
    }

    public static unsafe class CrowdKernels
    {
        public const float Radius = 0.35f;

        /// <summary>
        /// from..to arasındaki zombilerin itişme miktarını (metre) yazar. Yalnız okuduğu diziler ortaktır,
        /// bu yüzden aralıklar paralel çalışabilir.
        /// </summary>
        public static void Separate(float* x, float* y, float* px, float* py, int count, int* start, int* items, int cols, int rows, int from, int to)
        {
            const float min = Radius * 2f;
            for (int i = from; i < to; i++)
            {
                float sx = 0, sy = 0, xi = x[i], yi = y[i];
                int c = (int)(xi / SpatialGrid.Cell), r = (int)(yi / SpatialGrid.Cell);
                for (int rr = r > 0 ? r - 1 : 0; rr <= r + 1 && rr < rows; rr++)
                    for (int cc = c > 0 ? c - 1 : 0; cc <= c + 1 && cc < cols; cc++)
                    {
                        int cell = rr * cols + cc;
                        for (int k = start[cell]; k < start[cell + 1]; k++)
                        {
                            int j = items[k]; if (j == i) continue;
                            float dx = xi - x[j], dy = yi - y[j], d2 = dx * dx + dy * dy;
                            if (d2 >= min * min) continue;
                            if (d2 < 1e-6f) { sx += i < j ? 0.05f : -0.05f; sy += (i & 1) == 0 ? 0.03f : -0.03f; continue; } // tam üst üste
                            float d = (float)System.Math.Sqrt(d2), k2 = (min - d) * 0.5f / d;
                            sx += dx * k2; sy += dy * k2;
                        }
                    }
                // Çok kalabalıkta patlamasın diye adım başına sınır.
                float len2 = sx * sx + sy * sy; const float max = 0.12f;
                if (len2 > max * max) { float s = max / (float)System.Math.Sqrt(len2); sx *= s; sy *= s; }
                px[i] = sx; py[i] = sy;
            }
        }
    }
}

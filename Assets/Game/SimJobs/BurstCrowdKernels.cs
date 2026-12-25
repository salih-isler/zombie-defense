using Unity.Burst;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using ZombieDefense.Sim;

namespace ZombieDefense.SimJobs
{
    /// <summary>İtişme döngüsünü Burst ile çok çekirdekte çalıştırır. Kural kodu aynıdır.</summary>
    public sealed unsafe class BurstCrowdKernels : ICrowdKernels
    {
        [BurstCompile]
        private struct SeparateJob : IJobParallelForBatch
        {
            [NativeDisableUnsafePtrRestriction] public float* X, Y, PushX, PushY;
            [NativeDisableUnsafePtrRestriction] public int* Start, Items;
            public int Count, Cols, Rows;
            public void Execute(int from, int count) => CrowdKernels.Separate(X, Y, PushX, PushY, Count, Start, Items, Cols, Rows, from, from + count);
        }

        public void Separate(ZombieStore z, SpatialGrid g)
        {
            if (z.Count == 0) return;
            // İş bu blok içinde bitirilir; diziler o süre boyunca yerinde sabitlenir.
            fixed (float* x = z.X, y = z.Y, px = z.PushX, py = z.PushY)
            fixed (int* start = g.Start, items = g.Items)
                new SeparateJob { X = x, Y = y, PushX = px, PushY = py, Start = start, Items = items, Count = z.Count, Cols = g.Cols, Rows = g.Rows }
                    .ScheduleBatch(z.Count, 64).Complete();
        }
    }
}

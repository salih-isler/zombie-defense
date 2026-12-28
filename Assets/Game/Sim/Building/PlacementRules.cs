using System;

namespace ZombieDefense.Sim
{
    public enum BuildResult { Ok, Locked, OutOfRange, Blocked, TooCloseToTower, LimitReached, NotEnough, NotNow, Invalid }

    public static class PlacementRules
    {
        public static float Radius(GameConfig c, int playerLevel)
        {
            int max = c.PlayerLevels.Count, from = c.Build.WallLevel;
            float t = max <= from ? 1f : (playerLevel - from) / (float)(max - from);
            return c.Build.StartRadius + (c.Build.MaxRadius - c.Build.StartRadius) * Math.Max(0f, Math.Min(1f, t));
        }

        /// <summary>Yalnız yer uygunluğu; bedel ve seviye ayrı denetlenir. ignoreId taşınan yapının kendisidir.</summary>
        public static BuildResult CheckSpot(BuildGrid grid, GameConfig c, StructureKind kind, int x, int y, float radius, int ignoreId = 0)
        {
            if (!grid.Inside(x, y) || !grid.Inside(x + Structure.Size - 1, y + Structure.Size - 1)) return BuildResult.OutOfRange;
            var center = new Vec2(x + 1, y + 1);
            if (Vec2.Distance(center, new Vec2(c.Map.CampX, c.Map.CampY)) > radius) return BuildResult.OutOfRange;
            for (int cy = y; cy < y + Structure.Size; cy++)
                for (int cx = x; cx < x + Structure.Size; cx++)
                {
                    int v = grid.At(cx, cy);
                    if (v != BuildGrid.Free && v != ignoreId) return BuildResult.Blocked;
                    if (Math.Abs(cx + 0.5f - c.Map.Door.X) < 1f && Math.Abs(cy + 0.5f - c.Map.Door.Y) < 1f) return BuildResult.Blocked; // kapının önü boş kalır
                    if (Vec2.Distance(new Vec2(cx + 0.5f, cy + 0.5f), c.Map.Fire) < 1.9f) return BuildResult.Blocked; // ateş başında oturulur
                }
            if (kind == StructureKind.Tower)
                foreach (var s in grid.Structures)
                    if (s.Kind == StructureKind.Tower && s.Id != ignoreId && Math.Abs(s.X - x) < Structure.Size + 1 && Math.Abs(s.Y - y) < Structure.Size + 1)
                        return BuildResult.TooCloseToTower;
            return BuildResult.Ok;
        }
    }
}

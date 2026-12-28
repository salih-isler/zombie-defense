using System;
using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    /// <summary>
    /// Kahraman yolu (A*). Sur kapıları kahramana açıktır; sur, yapı ve çadır kapalıdır. Kampın telinden yalnız kapıdan geçilir.
    /// Diziler baştan ayrılır; arama sırasında yalnız çağıranın listesi büyüyebilir.
    /// </summary>
    public sealed class PathFinder
    {
        private readonly BuildGrid _g; private readonly MapConfig _m;
        private readonly int[] _stamp, _from, _cost, _heap; private readonly int[] _key;
        private int _run, _size;
        private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, Dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public PathFinder(BuildGrid g, MapConfig m)
        {
            _g = g; _m = m; int n = g.Cells.Length;
            _stamp = new int[n]; _from = new int[n]; _cost = new int[n]; _heap = new int[n * 8 + 8]; _key = new int[n * 8 + 8];
        }

        public bool Walkable(int x, int y)
        {
            if (!_g.Inside(x, y)) return false;
            int v = _g.Cells[y * _g.Width + x];
            if (v == BuildGrid.Free) return true;
            if (v == BuildGrid.CampCell) return !_m.InTent(x, y);
            var s = _g.Find(v); return s != null && s.Gate;
        }

        private bool Camp(int x, int y) => _g.At(x, y) == BuildGrid.CampCell;
        /// <summary>İki komşu kare arasında kampın teli var mı? Kapı doğu kenarında iki karedir.</summary>
        private bool Fence(int ax, int ay, int bx, int by)
        {
            bool a = Camp(ax, ay); if (a == Camp(bx, by)) return false;
            return ay != by || !_m.GateRow(ay) || (a ? bx - ax : ax - bx) != 1;
        }

        public bool LineClear(Vec2 a, Vec2 b)
        {
            float d = Vec2.Distance(a, b); int steps = Math.Max(1, (int)Math.Ceiling(d / 0.25f)), px = (int)Math.Floor(a.X), py = (int)Math.Floor(a.Y);
            for (int i = 1; i <= steps; i++)
            {
                var p = a + (b - a) * (i / (float)steps); int x = (int)Math.Floor(p.X), y = (int)Math.Floor(p.Y);
                if (!Walkable(x, y) || Fence(px, py, x, y)) return false;
                px = x; py = y;
            }
            return true;
        }

        public bool Find(Vec2 from, Vec2 to, List<Vec2> path)
        {
            path.Clear();
            if (LineClear(from, to)) { path.Add(to); return true; }
            int w = _g.Width, h = _g.Height;
            int sx = Clamp((int)Math.Floor(from.X), w), sy = Clamp((int)Math.Floor(from.Y), h), gx = Clamp((int)Math.Floor(to.X), w), gy = Clamp((int)Math.Floor(to.Y), h);
            if (!Walkable(gx, gy)) return false;
            int goal = Search(sx, sy, gx, gy);
            if (goal < 0) return false;
            for (int c = goal; c != sy * w + sx; c = _from[c]) path.Add(new Vec2(c % w + 0.5f, c / w + 0.5f));
            path.Reverse();
            if (path.Count > 0) path[path.Count - 1] = to; else path.Add(to);
            Smooth(from, path);
            return true;
        }

        /// <summary>Kampın kapısından haritanın köşesine kahraman yolu var mı?</summary>
        public bool CanReachOutside()
        {
            var tmp = new List<Vec2>();
            return Find(new Vec2(1.5f, 1.5f), _m.Door, tmp);
        }

        private void Smooth(Vec2 from, List<Vec2> path)
        {
            var at = from; int i = 0, write = 0;
            while (i < path.Count)
            {
                int far = i;
                for (int j = path.Count - 1; j > i; j--) if (LineClear(at, path[j])) { far = j; break; }
                at = path[far]; path[write++] = at; i = far + 1;
            }
            path.RemoveRange(write, path.Count - write);
        }

        private int Search(int sx, int sy, int gx, int gy)
        {
            int w = _g.Width; _run++; _size = 0;
            int start = sy * w + sx, goal = gy * w + gx;
            _stamp[start] = _run; _cost[start] = 0; Push(start, H(sx, sy, gx, gy));
            while (_size > 0)
            {
                int key = _key[0], c = Pop();
                int cx = c % w, cy = c / w;
                if (c == goal) return c;
                if (key > _cost[c] + H(cx, cy, gx, gy)) continue;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + Dx[k], ny = cy + Dy[k];
                    if (!Walkable(nx, ny)) continue;
                    if (k < 4) { if (Fence(cx, cy, nx, ny)) continue; }
                    else if (!Walkable(nx, cy) || !Walkable(cx, ny) || Camp(cx, cy) != Camp(nx, ny) || Camp(cx, cy) != Camp(nx, cy) || Camp(cx, cy) != Camp(cx, ny)) continue; // köşeden sızma yok
                    int n = ny * w + nx, cost = _cost[c] + (k < 4 ? 10 : 14);
                    if (_stamp[n] == _run && _cost[n] <= cost) continue;
                    _stamp[n] = _run; _cost[n] = cost; _from[n] = c; Push(n, cost + H(nx, ny, gx, gy));
                }
            }
            return -1;
        }

        private static int H(int x, int y, int gx, int gy) { int dx = Math.Abs(x - gx), dy = Math.Abs(y - gy); return 10 * Math.Max(dx, dy) + 4 * Math.Min(dx, dy); }
        private static int Clamp(int v, int n) => v < 0 ? 0 : v >= n ? n - 1 : v;

        private void Push(int cell, int key)
        {
            int i = _size++;
            while (i > 0) { int p = (i - 1) >> 1; if (_key[p] <= key) break; _key[i] = _key[p]; _heap[i] = _heap[p]; i = p; }
            _key[i] = key; _heap[i] = cell;
        }
        private int Pop()
        {
            int top = _heap[0], cell = _heap[--_size], key = _key[_size], i = 0;
            while (true)
            {
                int l = 2 * i + 1; if (l >= _size) break;
                if (l + 1 < _size && _key[l + 1] < _key[l]) l++;
                if (_key[l] >= key) break;
                _key[i] = _key[l]; _heap[i] = _heap[l]; i = l;
            }
            _key[i] = key; _heap[i] = cell; return top;
        }
    }
}

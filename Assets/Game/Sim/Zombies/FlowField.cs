using System;

namespace ZombieDefense.Sim
{
    /// <summary>
    /// Kamptan dışarı yayılan maliyet alanı (Dijkstra). Sur geçilmez değil, canı kadar pahalıdır:
    /// sürü açıklığı arar, yol çok uzarsa en zayıf parçayı kırar.
    /// Hesap karelere bölünebilir; bitene kadar eski alan kullanılır.
    /// </summary>
    public sealed class FlowField
    {
        private const int Straight = 10, Diagonal = 14;
        private readonly BuildGrid _g; private readonly float _costPerHp;
        private int[] _cost, _work;
        private readonly int[] _heapCell, _heapKey; private int _size;
        private int _builtVersion = -1, _workVersion = -1; private bool _running;
        private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, Dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public FlowField(BuildGrid g, float costPerHp)
        {
            _g = g; _costPerHp = costPerHp; int n = g.Cells.Length;
            _cost = new int[n]; _work = new int[n]; _heapCell = new int[n * 8 + 8]; _heapKey = new int[n * 8 + 8];
        }

        public bool UpToDate => _builtVersion == _g.Version;
        public int CostAt(int x, int y) => _g.Inside(x, y) ? _cost[y * _g.Width + x] : int.MaxValue;

        /// <summary>En çok maxCells kare işler. Alan güncelse hiçbir şey yapmaz.</summary>
        public void Update(int maxCells = int.MaxValue)
        {
            if (!_running) { if (UpToDate) return; Begin(); }
            int w = _g.Width;
            while (_size > 0 && maxCells-- > 0)
            {
                int key = _heapKey[0], c = Pop();
                if (key > _work[c]) continue;
                int cx = c % w, cy = c / w;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + Dx[k], ny = cy + Dy[k];
                    if (!_g.Inside(nx, ny)) continue;
                    if (k >= 4 && (_g.At(nx, cy) != 0 || _g.At(cx, ny) != 0)) continue; // yapı köşesinden çapraz geçiş yok
                    int n = ny * w + nx, id = _g.Cells[n];
                    if (id == BuildGrid.CampCell) continue;
                    int cost = key + (k < 4 ? Straight : Diagonal) + Extra(id);
                    if (cost >= _work[n]) continue;
                    _work[n] = cost; Push(n, cost);
                }
            }
            if (_size > 0) return;
            (_cost, _work) = (_work, _cost);
            _running = false; _builtVersion = _workVersion;
        }

        private int Extra(int id)
        {
            if (id <= 0) return 0;
            var s = _g.Find(id);
            // Parça iki kare kalındır; bedel ikiye bölünür.
            return s == null ? 0 : (int)(s.Hp * _costPerHp * Straight / Structure.Size);
        }

        private void Begin()
        {
            _running = true; _workVersion = _g.Version; _size = 0;
            for (int i = 0; i < _work.Length; i++)
            {
                if (_g.Cells[i] == BuildGrid.CampCell) { _work[i] = 0; Push(i, 0); } else _work[i] = int.MaxValue;
            }
        }

        /// <summary>Bu kareden gidilecek komşu kare. Kampın içindeyse false.</summary>
        public bool Next(int x, int y, out int nx, out int ny)
        {
            nx = x; ny = y; int best = CostAt(x, y);
            if (best == 0) return false;
            for (int k = 0; k < 8; k++)
            {
                int cx = x + Dx[k], cy = y + Dy[k], c = CostAt(cx, cy);
                if (c >= best) continue;
                if (k >= 4 && (_g.At(cx, y) != 0 || _g.At(x, cy) != 0)) continue;
                best = c; nx = cx; ny = cy;
            }
            return nx != x || ny != y;
        }

        private void Push(int cell, int key)
        {
            int i = _size++;
            while (i > 0) { int p = (i - 1) >> 1; if (_heapKey[p] <= key) break; _heapKey[i] = _heapKey[p]; _heapCell[i] = _heapCell[p]; i = p; }
            _heapKey[i] = key; _heapCell[i] = cell;
        }
        private int Pop()
        {
            int top = _heapCell[0], cell = _heapCell[--_size], key = _heapKey[_size], i = 0;
            while (true)
            {
                int l = 2 * i + 1; if (l >= _size) break;
                if (l + 1 < _size && _heapKey[l + 1] < _heapKey[l]) l++;
                if (_heapKey[l] >= key) break;
                _heapKey[i] = _heapKey[l]; _heapCell[i] = _heapCell[l]; i = l;
            }
            _heapKey[i] = key; _heapCell[i] = cell; return top;
        }
    }
}

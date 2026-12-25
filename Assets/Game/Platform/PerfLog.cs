using System;
using System.IO;
using UnityEngine;

namespace ZombieDefense.Platform
{
    /// <summary>Kare sürelerini toplar: ekrandaki FPS göstergesi ve 15 dakikalık ölçüm dosyası bunu kullanır.</summary>
    public sealed class PerfLog : MonoBehaviour
    {
        private readonly float[] _frames = new float[600]; private readonly float[] _sorted = new float[600];
        private int _next, _count; private float _refresh, _minute; private StreamWriter _file; private int _minuteIndex;
        public float Average { get; private set; }
        /// <summary>En yavaş %1'lik karelerin FPS'i.</summary>
        public float Low { get; private set; }

        public string StartRecording(string note)
        {
            StopRecording(); string path = Path.Combine(Application.persistentDataPath, $"olcum-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
            _file = new StreamWriter(path); _file.WriteLine($"# {SystemInfo.deviceModel}; {SystemInfo.graphicsDeviceName}; {note}"); _file.WriteLine("dakika,ortalama_fps,en_kotu_yuzde1_fps"); _file.Flush();
            _minute = 0; _minuteIndex = 0; return path;
        }
        public void StopRecording() { _file?.Dispose(); _file = null; }
        private void OnDestroy() => StopRecording();

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; if (dt > 0.5f) return;
            _frames[_next] = dt; _next = (_next + 1) % _frames.Length; if (_count < _frames.Length) _count++;
            _refresh -= dt; if (_refresh <= 0) { _refresh = 0.5f; Measure(); }
            if (_file == null) return;
            _minute += dt; if (_minute < 60f) return;
            _minute = 0; _file.WriteLine(FormattableString.Invariant($"{++_minuteIndex},{Average:0.0},{Low:0.0}")); _file.Flush();
        }

        private void Measure()
        {
            float sum = 0; for (int i = 0; i < _count; i++) { _sorted[i] = _frames[i]; sum += _frames[i]; }
            Array.Sort(_sorted, 0, _count); Average = _count / sum;
            int n = Mathf.Max(1, _count / 100); float worst = 0; for (int i = _count - n; i < _count; i++) worst += _sorted[i]; Low = n / worst;
        }
    }
}

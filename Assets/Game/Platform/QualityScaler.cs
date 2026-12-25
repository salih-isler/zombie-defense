using UnityEngine;

namespace ZombieDefense.Platform
{
    /// <summary>
    /// Kare süresini izler; uzun süre hedefin gerisinde kalınırsa sırayla çözünürlüğü, efektleri ve zombi sınırını düşürür.
    /// Isınma da kendini kare süresinde gösterdiği için ayrı bir algılayıcıya bağlı değildir.
    /// </summary>
    public sealed class QualityScaler : MonoBehaviour
    {
        private static readonly float[] Scales = { 1f, 0.85f, 0.72f, 0.6f };
        private float _slow, _fast;
        public int Step { get; private set; }
        public int TargetFps { get; private set; } = 60;
        public int ZombieCap { get; private set; } = 500;
        public float EffectScale => Step >= 2 ? 0.4f : 1f;
        public float RenderScale => Scales[Step];
        public event System.Action Changed;

        private void Awake()
        {
            int ram = SystemInfo.systemMemorySize;
            if (ram <= 4200) { TargetFps = 30; ZombieCap = 250; Step = 1; }
            else if (ram > 9000 && SystemInfo.processorCount >= 8) ZombieCap = 1000;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = TargetFps; Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Update()
        {
            float target = 1f / TargetFps, dt = Time.unscaledDeltaTime;
            if (dt > 0.5f) return; // uygulama geri döndü
            if (dt > target * 1.2f) { _slow += dt; _fast = 0; } else { _slow = Mathf.Max(0, _slow - dt * 0.5f); _fast += dt; }
            if (_slow > 4f && Step < Scales.Length - 1) { Step++; _slow = 0; Apply(); }
            else if (_fast > 90f && Step > 0 && TargetFps == 60) { Step--; _fast = 0; Apply(); } // yavaş yavaş geri açılır
        }

        private void Apply()
        {
            if (Step == Scales.Length - 1) ZombieCap = Mathf.Min(ZombieCap, 250);
            Changed?.Invoke();
        }
    }
}

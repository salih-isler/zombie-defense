using UnityEngine;

namespace ZombieDefense.View
{
    /// <summary>Eğik sabit açılı kamera. Kaydırma ataletlidir, harita sınırında yumuşakça durur.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Camera; public float Pitch = 52f, MinDistance = 18f, MaxDistance = 58f;
        public Vector2 MapSize = new Vector2(160, 120);
        private Vector3 _focus = new Vector3(50, 0, 60), _velocity; private float _distance = 36f, _zoom = 36f, _pitch, _shake; private bool _dragging;
        public bool TopView; public bool ShakeEnabled = true;

        private void Awake() { if (Camera == null) Camera = GetComponentInChildren<Camera>(); _pitch = Pitch; }
        public void Focus(Vector3 p, bool instant = false) { _focus = Clamp(p); _velocity = Vector3.zero; if (instant) Apply(); }

        public bool Ground(Vector2 screen, out Vector3 world)
        {
            var ray = Camera.ScreenPointToRay(screen); world = default; if (ray.direction.y > -0.01f) return false;
            world = ray.origin + ray.direction * (-ray.origin.y / ray.direction.y); return true;
        }

        /// <summary>Parmağın altındaki zemin noktası parmağı izler.</summary>
        public void Drag(Vector2 from, Vector2 to)
        {
            if (!Ground(from, out var a) || !Ground(to, out var b)) return;
            var d = a - b; _focus = Clamp(_focus + d); _velocity = Vector3.Lerp(_velocity, d / Mathf.Max(0.001f, Time.unscaledDeltaTime), 0.4f); _dragging = true; Apply();
        }
        /// <summary>Parmak ekrana değince kayma durur.</summary>
        public void Stop() => _velocity = Vector3.zero;
        public Vector3 FocusPoint => _focus; public float ZoomDistance => _zoom;
        public void Zoom(float factor) => _zoom = Mathf.Clamp(_zoom * factor, MinDistance, MaxDistance);
        /// <summary>0-1 arası şiddet. Karesi alınır: küçük vuruşlar belli belirsiz, büyükler güçlüdür. Üst üste gelenler birikmez.</summary>
        public void Shake(float amount) { if (ShakeEnabled) _shake = Mathf.Max(_shake, Mathf.Clamp01(amount)); }
        public float ShakeLeft => _shake;

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (!_dragging) { _focus = Clamp(_focus + _velocity * dt); _velocity *= Mathf.Exp(-6f * dt); }
            _dragging = false;
            _distance = Mathf.Lerp(_distance, _zoom, 1f - Mathf.Exp(-12f * dt)); _pitch = Mathf.Lerp(_pitch, TopView ? 68f : Pitch, 1f - Mathf.Exp(-6f * dt)); _shake = ShakeEnabled ? Mathf.MoveTowards(_shake, 0, 1.2f * dt) : 0; Apply();
        }
        private Vector3 Clamp(Vector3 p) => new Vector3(Mathf.Clamp(p.x, 8, MapSize.x - 8), 0, Mathf.Clamp(p.z, 6, MapSize.y - 8));
        private void Apply()
        {
            var rot = Quaternion.Euler(_pitch, 0, 0); float t = Time.unscaledTime * 22f, k = _shake * _shake * 0.9f; var jitter = k > 0 ? new Vector3(Mathf.PerlinNoise(t, 0.5f) - 0.5f, Mathf.PerlinNoise(t, 7.5f) - 0.5f, Mathf.PerlinNoise(t, 15.5f) - 0.5f) * k : Vector3.zero;
            Camera.transform.SetPositionAndRotation(_focus - rot * Vector3.forward * _distance + jitter, rot);
        }
    }
}

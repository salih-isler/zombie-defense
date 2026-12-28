using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ZombieDefense.App
{
    /// <summary>Dokunuşu dokunma, sürükleme ve iki parmakla kaydırıp yakınlaştırmaya ayırır. Editörde fare çalışır.</summary>
    public sealed class TouchInput : MonoBehaviour
    {
        public Func<Vector2, bool> Blocked = _ => false;
        public event Action<Vector2> Tap, DragStart, DragEnd; public event Action Down, DragCancel; public event Action<Vector2, Vector2> Drag, Pan; public event Action<float> Pinch;
        private bool _down, _dragging, _ignored, _pinchBlocked; private Vector2 _start, _last, _middle; private float _pinch;
        private float Threshold => Mathf.Max(12f, Screen.dpi * 0.09f); // yaklaşık 2,3 mm

        private void OnEnable() => EnhancedTouchSupport.Enable();
        private void OnDisable() => EnhancedTouchSupport.Disable();

        private void Update()
        {
            var touches = Touch.activeTouches;
            if (touches.Count >= 2)
            {
                Vector2 p0 = touches[0].screenPosition, p1 = touches[1].screenPosition, mid = (p0 + p1) * 0.5f; float d = Vector2.Distance(p0, p1);
                if (_pinch <= 0) _pinchBlocked = Blocked(p0) || Blocked(p1); else if (!_pinchBlocked) { Pan?.Invoke(_middle, mid); if (d > 1) Pinch?.Invoke(_pinch / d); }
                _pinch = Mathf.Max(d, 1f); _middle = mid;
                if (_dragging) DragCancel?.Invoke(); _down = _dragging = false; _ignored = true; return; // parmaklar kalkana dek dokunma sayılmaz
            }
            _pinch = 0;
            if (touches.Count == 1) { var t = touches[0]; Pointer(t.screenPosition, t.phase == TouchPhase.Began, t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled); return; }
            var m = Mouse.current; if (m == null || Touchscreen.current != null && Application.isMobilePlatform) { _down = _ignored = false; return; }
            float wheel = m.scroll.ReadValue().y; if (Mathf.Abs(wheel) > 0.01f && !Blocked(m.position.ReadValue())) Pinch?.Invoke(wheel > 0 ? 0.9f : 1.1f);
            if (m.leftButton.isPressed || m.leftButton.wasReleasedThisFrame) Pointer(m.position.ReadValue(), m.leftButton.wasPressedThisFrame, m.leftButton.wasReleasedThisFrame); else _ignored = false;
        }

        private void Pointer(Vector2 p, bool began, bool ended)
        {
            if (began) { _down = true; _dragging = false; _ignored = Blocked(p); _start = _last = p; if (!_ignored) Down?.Invoke(); }
            if (_ignored || !_down) { if (ended) _down = _ignored = false; return; }
            if (!_dragging && Vector2.Distance(p, _start) > Threshold) { _dragging = true; DragStart?.Invoke(_start); _last = _start; }
            if (_dragging) Drag?.Invoke(_last, p); _last = p;
            if (!ended) return; if (_dragging) DragEnd?.Invoke(p); else Tap?.Invoke(p); _down = _dragging = false;
        }
    }
}

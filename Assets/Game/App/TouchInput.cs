using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ZombieDefense.App
{
    /// <summary>Dokunuşu dokunma, sürükleme ve iki parmak yakınlaştırmaya ayırır. Editörde fare çalışır.</summary>
    public sealed class TouchInput : MonoBehaviour
    {
        public Func<Vector2, bool> Blocked = _ => false;
        public event Action<Vector2> Tap, DragStart, DragEnd; public event Action<Vector2, Vector2> Drag; public event Action<float> Pinch;
        private bool _down, _dragging, _ignored; private Vector2 _start, _last; private float _pinch;
        private float Threshold => Mathf.Max(12f, Screen.dpi * 0.09f); // yaklaşık 2,3 mm

        private void OnEnable() => EnhancedTouchSupport.Enable();
        private void OnDisable() => EnhancedTouchSupport.Disable();

        private void Update()
        {
            var touches = Touch.activeTouches;
            if (touches.Count >= 2)
            {
                float d = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition); if (_pinch > 0 && d > 1) Pinch?.Invoke(_pinch / d); _pinch = d;
                if (_dragging) DragEnd?.Invoke(_last); _down = _dragging = false; _ignored = true; return; // parmaklar kalkana dek dokunma sayılmaz
            }
            _pinch = 0;
            if (touches.Count == 1) { var t = touches[0]; Pointer(t.screenPosition, t.phase == TouchPhase.Began, t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled); return; }
            var m = Mouse.current; if (m == null || Touchscreen.current != null && Application.isMobilePlatform) { _down = _ignored = false; return; }
            float wheel = m.scroll.ReadValue().y; if (Mathf.Abs(wheel) > 0.01f && !Blocked(m.position.ReadValue())) Pinch?.Invoke(wheel > 0 ? 0.9f : 1.1f);
            if (m.leftButton.isPressed || m.leftButton.wasReleasedThisFrame) Pointer(m.position.ReadValue(), m.leftButton.wasPressedThisFrame, m.leftButton.wasReleasedThisFrame); else _ignored = false;
        }

        private void Pointer(Vector2 p, bool began, bool ended)
        {
            if (began) { _down = true; _dragging = false; _ignored = Blocked(p); _start = _last = p; }
            if (_ignored || !_down) { if (ended) _down = _ignored = false; return; }
            if (!_dragging && Vector2.Distance(p, _start) > Threshold) { _dragging = true; DragStart?.Invoke(_start); _last = _start; }
            if (_dragging && p != _last) Drag?.Invoke(_last, p); _last = p;
            if (!ended) return; if (_dragging) DragEnd?.Invoke(p); else Tap?.Invoke(p); _down = _dragging = false;
        }
    }
}

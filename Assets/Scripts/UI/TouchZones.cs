using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Rantau.UI
{
    /// <summary>Joystick mengambang di kiri bawah. Tarik jauh melewati tepi cincin untuk sprint.</summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const float Radius = 110, SprintAt = 1.6f;

        public RectTransform Ring, Knob;
        public Action<Vector2, bool> Moved;
        int? finger;
        Vector2 home;

        void Start() => home = Ring.anchoredPosition;

        public void OnPointerDown(PointerEventData e)
        {
            if (finger.HasValue) return;
            finger = e.pointerId;
            Ring.localPosition = ToLocal(e);
            Drag(e);
        }

        public void OnDrag(PointerEventData e) { if (e.pointerId == finger) Drag(e); }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == finger) Release(); }
        void OnDisable() => Release();

        void Drag(PointerEventData e)
        {
            var pull = ToLocal(e) - (Vector2)Ring.localPosition;
            var offset = Vector2.ClampMagnitude(pull, Radius);
            Knob.anchoredPosition = offset;
            Moved?.Invoke(offset / Radius, pull.magnitude > Radius * SprintAt);
        }

        void Release()
        {
            if (!finger.HasValue) return;
            finger = null;
            Ring.anchoredPosition = home;
            Knob.anchoredPosition = Vector2.zero;
            Moved?.Invoke(Vector2.zero, false);
        }

        Vector2 ToLocal(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p);
            return p;
        }
    }

    /// <summary>Paruh kanan layar: geser untuk memutar kamera.</summary>
    public sealed class CameraLookZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<Vector2> Dragged;
        int? finger;

        public void OnPointerDown(PointerEventData e) { if (!finger.HasValue) finger = e.pointerId; }
        public void OnDrag(PointerEventData e) { if (e.pointerId == finger) Dragged?.Invoke(e.delta); }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == finger) finger = null; }
        void OnDisable() => finger = null;
    }
}

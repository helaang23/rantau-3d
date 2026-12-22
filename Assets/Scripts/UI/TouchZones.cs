using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Rantau.UI
{
    /// <summary>Joystick mengambang: muncul di titik sentuh pada paruh kiri layar.</summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const float Radius = 110;

        public RectTransform Ring, Knob;
        public Action<Vector2> Moved;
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
            var offset = Vector2.ClampMagnitude(ToLocal(e) - (Vector2)Ring.localPosition, Radius);
            Knob.anchoredPosition = offset;
            Moved?.Invoke(offset / Radius);
        }

        void Release()
        {
            if (!finger.HasValue) return;
            finger = null;
            Ring.anchoredPosition = home;
            Knob.anchoredPosition = Vector2.zero;
            Moved?.Invoke(Vector2.zero);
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

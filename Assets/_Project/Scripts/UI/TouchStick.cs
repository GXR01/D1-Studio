using UnityEngine;
using UnityEngine.EventSystems;
using Game.Core;

namespace Game.UI
{
    public sealed class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public Vector2 Value { get; private set; }
        int? pointer;
        public void OnPointerDown(PointerEventData e)
        {
            if (pointer.HasValue) return;
            pointer = e.pointerId;
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            var pad = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pad, e.position, e.pressEventCamera, out var point)) return;
            float radius = (pad.rect.width - knob.rect.width) * .5f;
            Value = Stick.Direction(point, radius);
            knob.anchoredPosition = Value * radius;
        }
        public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) ResetStick(); }
        void OnDisable() => ResetStick();
        void OnApplicationFocus(bool focus) { if (!focus) ResetStick(); }
        void ResetStick()
        {
            Value = Vector2.zero;
            pointer = null;
            if (knob) knob.anchoredPosition = Vector2.zero;
        }
    }
}

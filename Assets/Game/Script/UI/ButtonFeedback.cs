using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private Button button;
        private Vector3 rest;
        private float value = 1f, velocity;
        private bool pressed, highlighted, pointerInside;

        private void Awake() { button = GetComponent<Button>(); rest = transform.localScale; }
        private void OnEnable() { value = 1f; velocity = 0f; pressed = highlighted = pointerInside = false; }
        private void Update()
        {
            bool available = button != null && button.IsInteractable();
            if (!available) { pressed = false; highlighted = false; }
            // A distinct press and under-damped release, integrated in small steps at low FPS.
            float target = available && pressed ? .89f : available && highlighted ? 1.018f : 1f;
            float remaining = Mathf.Min(Time.unscaledDeltaTime, .1f);
            while (remaining > 0f)
            {
                float dt = Mathf.Min(remaining, 1f / 120f);
                velocity += ((target - value) * 600f - velocity * (pressed ? 34f : 17f)) * dt;
                value = Mathf.Clamp(value + velocity * dt, .86f, 1.09f);
                remaining -= dt;
            }
            if (Mathf.Abs(value-target)<.0001f && Mathf.Abs(velocity)<.001f) { value=target;velocity=0f; }
            transform.localScale = rest * value;
        }
        private void OnDisable() { transform.localScale = rest; value = 1f; velocity = 0f; pressed = highlighted = pointerInside = false; }
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || button == null || !button.IsInteractable()) return;
            HapticFeedback.Pulse();
            pressed = true; pointerInside = true; value = Mathf.Min(value, .94f); velocity = -1.4f;
            transform.localScale = rest * value;
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            if (pressed && pointerInside && button != null && button.IsInteractable()) velocity = 2.7f;
            pressed = false;
        }
        public void OnPointerEnter(PointerEventData data) { pointerInside = highlighted = true; }
        public void OnPointerExit(PointerEventData data) { pressed = highlighted = pointerInside = false; }
        public void OnSelect(BaseEventData data) { highlighted=true; }
        public void OnDeselect(BaseEventData data) { pressed=highlighted=false; }
    }
}

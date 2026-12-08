using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class WinNextFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Graphic face;
        private float opacity;
        private bool pressed;
        private void Update()
        {
            if (face == null) return;
            opacity = Mathf.MoveTowards(opacity, pressed ? .16f : 0, Time.unscaledDeltaTime * 2);
            face.color = new Color(1, 1, 1, opacity);
        }
        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left && GetComponent<Button>().IsInteractable()) { pressed = true; HapticFeedback.Pulse(); } }
        public void OnPointerUp(PointerEventData e) => pressed = false;
        public void OnPointerExit(PointerEventData e) => pressed = false;
        private void OnDisable() { pressed = false; opacity = 0; if (face != null) face.color = Color.clear; }
    }
}

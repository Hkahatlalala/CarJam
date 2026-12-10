using UnityEngine;
using UnityEngine.EventSystems;

namespace CarJam
{
    /// <summary>Small squash on press so the generated buttons feel like the rest of the game.</summary>
    public sealed class UiPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 rest;
        private void Awake() => rest = transform.localScale;
        public void OnPointerDown(PointerEventData data) => transform.localScale = rest * .94f;
        public void OnPointerUp(PointerEventData data) => transform.localScale = rest;
        private void OnDisable() => transform.localScale = rest;
    }
}

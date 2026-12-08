using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class CrashFlashOverlay : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float peakOpacity = .95f;
        [SerializeField, Min(0f)] private float holdSeconds = .035f;
        [SerializeField, Min(.01f)] private float fadeSeconds = .22f;
        private Canvas overlay;
        private Image white;

        public float Opacity => white != null && white.enabled ? white.color.a : 0f;

        private void Awake()
        {
            var root = new GameObject("CrashWhiteFlash", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            overlay = root.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 20000;
            var fill = new GameObject("White", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fill.transform.SetParent(root.transform, false);
            var rect = (RectTransform)fill.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            white = fill.GetComponent<Image>();
            white.raycastTarget = false;
            Clear();
        }

        public IEnumerator Pulse()
        {
            overlay.enabled = true;
            white.enabled = true;
            white.color = new Color(1f, 1f, 1f, peakOpacity);
            // The pulse uses real time so opening Settings cannot leave a white screen stuck.
            if (holdSeconds > 0f) yield return new WaitForSecondsRealtime(holdSeconds);
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, fadeSeconds));
                white.color = new Color(1f, 1f, 1f, peakOpacity * (1f - Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            Clear();
        }

        public void Clear()
        {
            if (white != null) { white.color = new Color(1f, 1f, 1f, 0f); white.enabled = false; }
            if (overlay != null) overlay.enabled = false;
        }

        private void OnDisable() => Clear();
    }
}

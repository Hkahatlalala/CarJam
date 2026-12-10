using UnityEngine;

namespace CarJam
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ProfileReferenceLayout : MonoBehaviour
    {
        public const float DesignWidth = 853, DesignHeight = 1844;
        private readonly Vector3[] corners = new Vector3[4];
        private CanvasGroup group;
        private float elapsed;
        private void OnEnable() { elapsed = 0; group = GetComponent<CanvasGroup>(); Refresh(); }
        private void LateUpdate() { if (Application.isPlaying) elapsed += Time.unscaledDeltaTime; Refresh(); }
        public void Refresh()
        {
            var canvas = GetComponentInParent<Canvas>(); var parent = transform.parent as RectTransform;
            if (canvas == null || parent == null) return;
            var root = (RectTransform)canvas.rootCanvas.transform;
            root.GetWorldCorners(corners);
            Vector2 screenLow = parent.InverseTransformPoint(corners[0]), screenHigh = parent.InverseTransformPoint(corners[2]);
            Vector2 low = screenLow, high = screenHigh;
            if (canvas.rootCanvas.renderMode != RenderMode.WorldSpace && Screen.width > 0 && Screen.height > 0)
            {
                Rect safe = Screen.safeArea; Vector2 span = high - low;
                high = low + Vector2.Scale(span, new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height));
                low += Vector2.Scale(span, new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height));
            }
            Vector2 available = high - low;
            bool tablet = available.x / Mathf.Max(1, available.y) >= .65f;
            float width = tablet ? Mathf.Min(available.x * .94f, available.y * .60f) : available.x;
            float fit = Mathf.Min(width / DesignWidth, available.y / 1145f);
            if (fit <= 0) return;
            var rect = (RectTransform)transform;
            // Measurements above are in parent-local coordinates, relative to its pivot.
            rect.anchorMin = rect.anchorMax = parent.pivot;
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            rect.localScale = Vector3.one * fit;
            rect.anchoredPosition = new Vector2((low.x + high.x) * .5f, high.y - DesignHeight * fit * .5f);
            var header = transform.Find("Header") as RectTransform;
            if (header != null)
            {
                float bleed = Mathf.Max(0, (screenHigh.y - high.y) / fit);
                header.anchoredPosition = new Vector2(DesignWidth * .5f - (screenHigh.x - screenLow.x) / fit * .5f, bleed);
                header.sizeDelta = new Vector2((screenHigh.x - screenLow.x) / fit, 219 + bleed);
            }
            var close = transform.Find("CloseButton") as RectTransform;
            if (close != null) close.anchoredPosition = new Vector2((high.x - rect.anchoredPosition.x) / fit + DesignWidth * .5f - 140, -74);
            if (group != null) group.alpha = Application.isPlaying ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .18f)) : 1;
        }
    }
}

using UnityEngine;

namespace CarJam
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class SettingsPanelLayout : MonoBehaviour
    {
        public const float DesignWidth = 853, DesignHeight = 1870;
        private float elapsed;
        private CanvasGroup group;
        private readonly Vector3[] corners = new Vector3[4];
        private void OnEnable() { elapsed = 0; group = GetComponent<CanvasGroup>(); Refresh(); }
        private void LateUpdate() { if (Application.isPlaying) elapsed += Time.unscaledDeltaTime; Refresh(); }

        public void Refresh()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var parent = transform.parent as RectTransform;
            if (parent == null) return;
            var root = (RectTransform)canvas.rootCanvas.transform;
            root.GetWorldCorners(corners);
            Vector2 low = parent.InverseTransformPoint(corners[0]);
            Vector2 high = parent.InverseTransformPoint(corners[2]);
            Vector2 screenLow=low,screenHigh=high;
            // World-space screenshot cameras use their own dimensions and have no device cutout.
            if (canvas.rootCanvas.renderMode != RenderMode.WorldSpace && Screen.width > 0 && Screen.height > 0)
            {
                var safe = Screen.safeArea;
                var span = high - low;
                high = low + Vector2.Scale(span, new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height));
                low += Vector2.Scale(span, new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height));
            }
            float fit = Mathf.Min((high.x - low.x) / DesignWidth, (high.y - low.y) / DesignHeight);
            if (fit <= 0) return;
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(DesignWidth, DesignHeight);
            // Keep the header immediately beneath the safe top, including on very tall phones.
            rect.anchoredPosition = new Vector2((low.x + high.x) * .5f, high.y - DesignHeight * fit * .5f);
            float t = Application.isPlaying ? Mathf.Clamp01(elapsed / .26f) : 1;
            float ease = 1 - Mathf.Pow(1 - t, 3);
            float animatedScale=fit*Mathf.Lerp(.97f,1,ease);
            rect.localScale = Vector3.one * animatedScale;
            if (group != null) group.alpha = Application.isPlaying ? Mathf.Clamp01(elapsed / .15f) : 1;
            var header = transform.Find("Header") as RectTransform;
            if (header != null)
            {
                // Header artwork bleeds to the physical screen edges while its title/X
                // stay at their safe-area positions. This also holds during the entrance.
                header.sizeDelta = new Vector2((screenHigh.x-screenLow.x)/animatedScale,225);
                header.anchoredPosition=new Vector2(((screenLow.x+screenHigh.x)*.5f-rect.anchoredPosition.x)/animatedScale,DesignHeight*.5f-112.5f);
                var surface=header.Find("Surface") as RectTransform;
                if(surface!=null)
                {
                    float top=rect.anchoredPosition.y+DesignHeight*.5f*animatedScale;
                    surface.offsetMin=Vector2.zero;
                    surface.offsetMax=new Vector2(0,Mathf.Max(0,(screenHigh.y-top)/animatedScale)+2);
                }
            }
        }
    }
}

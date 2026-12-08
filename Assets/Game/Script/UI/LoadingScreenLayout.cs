using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class LoadingScreenLayout : MonoBehaviour
    {
        public const float ReferenceWidth = 852;
        public const float ReferenceHeight = 1846;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image logoImage;
        [SerializeField] private RectTransform progressBar;

        private void OnEnable() => Refresh();
        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null || backgroundImage == null || logoImage == null || progressBar == null) return;
            Rect viewport = ((RectTransform)canvas.transform).rect;
            if (viewport.width <= 0 || viewport.height <= 0) return;
            Rect safe = viewport;
            if (canvas.renderMode != RenderMode.WorldSpace && Screen.width > 0 && Screen.height > 0)
            {
                Rect screenSafe = Screen.safeArea;
                safe = Rect.MinMaxRect(viewport.xMin + viewport.width * screenSafe.xMin / Screen.width,
                    viewport.yMin + viewport.height * screenSafe.yMin / Screen.height,
                    viewport.xMin + viewport.width * screenSafe.xMax / Screen.width,
                    viewport.yMin + viewport.height * screenSafe.yMax / Screen.height);
            }

            bool tablet = viewport.width / viewport.height >= .68f;
            Vector2 backgroundSize = viewport.size;
            if (tablet)
            {
                float width = Mathf.Max(viewport.width, viewport.height * ReferenceWidth / ReferenceHeight);
                backgroundSize = new Vector2(width, width * ReferenceHeight / ReferenceWidth);
            }
            Place(backgroundImage.rectTransform, viewport.center, backgroundSize);
            backgroundImage.preserveAspect = false;

            // Keep the supplied PNG whole, including its transparent upper margin.
            // The visible logo is mapped to x~150..702 and y~100..471 at reference size.
            float visibleWidth = Mathf.Min(viewport.width * 552f / ReferenceWidth, viewport.height * .36f);
            float imageWidth = visibleWidth * 1375f / 1368f;
            float imageHeight = imageWidth * 1144f / 1375f;
            float top = Mathf.Min(viewport.yMax - viewport.height * 100f / ReferenceHeight,
                safe.yMax - viewport.width * 12f / ReferenceWidth);
            float fullImageTop = top + imageHeight * 223f / 1144f;
            float visibleCenterOffset = imageWidth * (690f / 1375f - .5f);
            Place(logoImage.rectTransform, new Vector2(viewport.center.x - visibleCenterOffset, fullImageTop - imageHeight * .5f),
                new Vector2(imageWidth, imageHeight));
            logoImage.preserveAspect = true;

            float barWidth = Mathf.Min(viewport.width * 642f / ReferenceWidth, viewport.height * .60f);
            float barHeight = barWidth * 62f / 642f;
            float bottom = Mathf.Max(viewport.yMin + viewport.height * 79f / ReferenceHeight,
                safe.yMin + viewport.width * 12f / ReferenceWidth);
            Place(progressBar, new Vector2(viewport.center.x, bottom + barHeight * .5f), new Vector2(barWidth, barHeight));
        }

        private static void Place(RectTransform rect, Vector2 center, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
        }
    }
}

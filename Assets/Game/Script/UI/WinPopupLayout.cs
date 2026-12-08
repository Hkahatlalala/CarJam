using UnityEngine;

namespace CarJam
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class WinPopupLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform card, gold, hearts;
        private readonly Vector3[] corners = new Vector3[4];
        public void Refresh()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null || card == null || gold == null || hearts == null) return;
            RectTransform parent = (RectTransform)transform;
            ((RectTransform)canvas.rootCanvas.transform).GetWorldCorners(corners);
            Vector2 low = parent.InverseTransformPoint(corners[0]), high = parent.InverseTransformPoint(corners[2]);
            if (canvas.rootCanvas.renderMode != RenderMode.WorldSpace && Screen.width > 0 && Screen.height > 0)
            {
                Rect safe = Screen.safeArea; Vector2 span = high - low;
                high = low + Vector2.Scale(span, new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height));
                low += Vector2.Scale(span, new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height));
            }
            float width = high.x - low.x, height = high.y - low.y;
            float badgeScale = Mathf.Min(width / 852f, height / 1300f);
            float margin = 24 * badgeScale;
            float badgeY = high.y - margin - 46 * badgeScale;
            Place(gold, new Vector2(low.x + margin + 156 * badgeScale, badgeY), new Vector2(312, 92), badgeScale);
            Place(hearts, new Vector2(high.x - margin - 156 * badgeScale, badgeY), new Vector2(312, 92), badgeScale);
            float top = badgeY - 70 * badgeScale, bottom = low.y + margin;
            float scale = Mathf.Min(width * .9f / 1120, (top - bottom) * .83f / 1389);
            Place(card, new Vector2((low.x + high.x) * .5f, (top + bottom) * .5f), new Vector2(1120, 1389), scale);
        }
        private static void Place(RectTransform item, Vector2 position, Vector2 size, float scale)
        {
            item.anchorMin = item.anchorMax = item.pivot = Vector2.one * .5f;
            item.anchoredPosition = position; item.sizeDelta = size; item.localScale = Vector3.one * scale;
        }
        private void OnEnable() => Refresh();
        private void LateUpdate() => Refresh();
    }
}

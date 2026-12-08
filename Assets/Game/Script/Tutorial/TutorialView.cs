using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class TutorialView : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private GameObject visuals;
        [SerializeField] private RectTransform topMask;
        [SerializeField] private RectTransform bottomMask;
        [SerializeField] private RectTransform leftMask;
        [SerializeField] private RectTransform rightMask;
        [SerializeField] private RectTransform spotlightBorder;
        [SerializeField] private Button targetButton;
        [SerializeField] private Button continueBackdrop;
        [SerializeField] private Button continueButton;
        [SerializeField] private RectTransform promptCard;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private RectTransform pointer;
        private Vector2 pointerRest;
        private bool presented;
        private bool pointsDown;

        public event Action TargetPressed;
        public event Action ContinuePressed;
        public RectTransform CanvasRect => (RectTransform)transform;
        public Button RotateButton => targetButton;
        public Button ContinueButton => continueButton;

        private void Awake()
        {
            targetButton.onClick.AddListener(() => TargetPressed?.Invoke());
            continueButton.onClick.AddListener(() => ContinuePressed?.Invoke());
            continueBackdrop.onClick.AddListener(() => ContinuePressed?.Invoke());
            overlay.SetActive(false);
            visuals.SetActive(false);
        }

        public void Present(string prompt, bool showContinue, Rect targetRect, bool pointDown, bool targetInteractable = false)
        {
            presented = true;
            overlay.SetActive(true);
            visuals.SetActive(true);
            pointsDown = pointDown;
            Rect bounds = CanvasRect.rect;
            float left = Mathf.Clamp(targetRect.xMin - 12f, bounds.xMin, bounds.xMax);
            float right = Mathf.Clamp(targetRect.xMax + 12f, bounds.xMin, bounds.xMax);
            float bottom = Mathf.Clamp(targetRect.yMin - 12f, bounds.yMin, bounds.yMax);
            float top = Mathf.Clamp(targetRect.yMax + 12f, bounds.yMin, bounds.yMax);
            Rect hole = Rect.MinMaxRect(left, bottom, right, top);
            SetRect(topMask, Rect.MinMaxRect(bounds.xMin, top, bounds.xMax, bounds.yMax));
            SetRect(bottomMask, Rect.MinMaxRect(bounds.xMin, bounds.yMin, bounds.xMax, bottom));
            SetRect(leftMask, Rect.MinMaxRect(bounds.xMin, bottom, left, top));
            SetRect(rightMask, Rect.MinMaxRect(right, bottom, bounds.xMax, top));
            SetRect(spotlightBorder, hole);
            SetRect((RectTransform)targetButton.transform, hole);
            targetButton.gameObject.SetActive(targetInteractable);
            continueBackdrop.gameObject.SetActive(showContinue);
            continueButton.gameObject.SetActive(showContinue);
            foreach (RectTransform mask in new[] { topMask, bottomMask, leftMask, rightMask })
                mask.GetComponent<Image>().raycastTarget = !showContinue;

            float safeTop = bounds.yMax;
            if (Screen.height > 0)
                safeTop -= (1f - Screen.safeArea.yMax / Screen.height) * bounds.height;
            float width = Mathf.Min(900f, bounds.width - 64f);
            float height = showContinue ? 280f : 180f;
            float cardTop = safeTop - (showContinue ? 390f : 214f);
            promptCard.sizeDelta = new Vector2(width, height);
            promptCard.anchoredPosition = new Vector2(bounds.center.x, cardTop - height * .5f);
            promptLabel.text = prompt.Replace("LET'S GO", "RUN");
            promptLabel.rectTransform.sizeDelta = new Vector2(width - 64f, showContinue ? 108f : 136f);
            ((RectTransform)continueButton.transform).sizeDelta = new Vector2(Mathf.Min(700f, width - 80f), 96f);

            pointerRest = pointDown
                ? new Vector2(hole.center.x, hole.yMax + 92f)
                : new Vector2(hole.center.x, hole.yMin - 92f);
            pointer.localRotation = Quaternion.Euler(0f, 0f, pointDown ? 180f : 0f);
            AnimatePointer();
        }

        public void Hide()
        {
            presented = false;
            overlay.SetActive(false);
            visuals.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            overlay.SetActive(visible && presented);
            visuals.SetActive(visible && presented);
        }

        private void LateUpdate()
        {
            if (!overlay.activeSelf) return;
            AnimatePointer();
        }

        private void AnimatePointer()
        {
            float bob = Mathf.Sin(Time.unscaledTime * 4f) * 8f;
            pointer.anchoredPosition = pointerRest + Vector2.up * (pointsDown ? -bob : bob);
        }

        private static void SetRect(RectTransform transform, Rect value)
        {
            transform.anchorMin = transform.anchorMax = transform.pivot = new Vector2(.5f, .5f);
            transform.anchoredPosition = value.center;
            transform.sizeDelta = new Vector2(Mathf.Max(0f, value.width), Mathf.Max(0f, value.height));
        }
    }
}

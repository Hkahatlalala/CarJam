using TMPro;
using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class GameplayTimerView : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TMP_Text timerLabel;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color warningColor = new Color(1f, 0.35f, 0.25f, 1f);
        [SerializeField, Min(0)] private int warningThresholdSeconds = 10;

        private int displayedSeconds = -1;
        private bool displayedWarning;

        private void Awake()
        {
            ResolveReferences();
            RefreshDisplay(force: true);
        }

        private void Start()
        {
            RefreshDisplay(force: true);
        }

        private void Update()
        {
            RefreshDisplay(force: false);
        }

        /// <summary>Text colours for a restyled timer (e.g. white on the blue Figma time pill).</summary>
        public void SetColors(Color normal, Color warning)
        {
            normalColor = normal;
            warningColor = warning;
            RefreshDisplay(force: true);
        }

        public void RefreshDisplay()
        {
            RefreshDisplay(force: true);
        }

        private void ResolveReferences()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (timerLabel == null)
            {
                timerLabel = GetComponentInChildren<TMP_Text>(true);
            }
        }

        private void RefreshDisplay(bool force)
        {
            if (gameManager == null || timerLabel == null)
            {
                ResolveReferences();
                if (gameManager == null || timerLabel == null)
                {
                    return;
                }
            }

            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(gameManager.RemainingTimeSeconds));
            bool showWarning = gameManager.TimerStarted &&
                totalSeconds <= warningThresholdSeconds;
            if (!force &&
                totalSeconds == displayedSeconds &&
                showWarning == displayedWarning)
            {
                return;
            }

            displayedSeconds = totalSeconds;
            displayedWarning = showWarning;
            timerLabel.SetText("{0:00}:{1:00}", totalSeconds / 60, totalSeconds % 60);
            timerLabel.color = showWarning ? warningColor : normalColor;
        }
    }
}

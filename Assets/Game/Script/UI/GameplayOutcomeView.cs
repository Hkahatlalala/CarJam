using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class GameplayOutcomeView : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private GameObject outcomePanel;
        [SerializeField] private TMP_Text levelDetail;
        [SerializeField] private Button retryButton;

        public GameObject OutcomePanel => outcomePanel;
        public bool IsOpen => outcomePanel != null && outcomePanel.activeInHierarchy;

        private void Awake()
        {
            if (outcomePanel != null) outcomePanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (gameManager == null) return;
            gameManager.StateChanged -= HandleStateChanged;
            gameManager.StateChanged += HandleStateChanged;
            HandleStateChanged(gameManager.State);
        }

        private void Start()
        {
            if (gameManager != null) HandleStateChanged(gameManager.State);
        }

        private void OnDisable()
        {
            if (gameManager != null) gameManager.StateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(GameState state)
        {
            bool lost = state == GameState.Lost;
            if (outcomePanel != null) outcomePanel.SetActive(lost);
            if (retryButton != null) retryButton.interactable = lost && levelLoader != null && LivesInventory.CanPlay;
            if (lost && levelDetail != null && levelLoader != null)
                levelDetail.text = $"Level {levelLoader.CurrentLevelIndex + 1}\n" + (LivesInventory.CanPlay ? "Try a different route." : "Next heart in " + LivesInventory.RecoveryClock);
        }

        private int previousRecovery = -1;
        private bool previousCanPlay;
        private void Update()
        {
            if (gameManager == null || gameManager.State != GameState.Lost) return;
            int recovery = LivesInventory.SecondsUntilNextHeart; bool canPlay = LivesInventory.CanPlay;
            if (recovery == previousRecovery && canPlay == previousCanPlay) return;
            previousRecovery = recovery; previousCanPlay = canPlay; HandleStateChanged(gameManager.State);
        }

        public void Retry()
        {
            if (gameManager == null || gameManager.State != GameState.Lost || levelLoader == null) return;
            levelLoader.RetryCurrentLevel();
        }

        public void ReturnHome()
        {
            if (gameManager == null || gameManager.State != GameState.Lost || levelLoader == null) return;
            FMODAudioManager.Instance?.PlayClick();
            levelLoader.ReturnToHome();
        }
    }
}

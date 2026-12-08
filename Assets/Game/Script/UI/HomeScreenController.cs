using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class HomeScreenController : MonoBehaviour
    {
        [Header("Level Data")]
        [SerializeField] private LevelCatalog levelCatalog;

        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject resetConfirmationPanel;

        [Header("Controls")]
        [SerializeField] private Button levelButton;
        [SerializeField] private TMP_Text levelButtonLabel;

        [Header("Scene Flow")]
        [SerializeField] private string gameplaySceneName = "MainGame";

        private bool sceneLoadRequested;

        private void Awake()
        {
            ShowMainPanel();
            RefreshLevelButton();
        }

        private int lastLifeCount = -1;
        private int lastRecovery = -1;
        private bool lastInfinite;
        private void Update()
        {
            int count = LivesInventory.Count, recovery = LivesInventory.SecondsUntilNextHeart;
            bool infinite = LivesInventory.Infinite;
            if (count == lastLifeCount && recovery == lastRecovery && infinite == lastInfinite) return;
            lastLifeCount = count; lastRecovery = recovery; lastInfinite = infinite; RefreshLevelButton();
        }

        public void PlayHighestUnlockedLevel()
        {
            if (!LivesInventory.CanPlay || sceneLoadRequested || levelCatalog == null || levelCatalog.Count <= 0)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(gameplaySceneName) ||
                !Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            {
                Debug.LogError(
                    $"[CarJam][HomeScreen] Gameplay scene '{gameplaySceneName}' is not available in Build Settings.",
                    this);
                return;
            }

            int levelNumber = LevelProgress.GetHighestUnlockedLevelNumber(levelCatalog.Count);
            LevelProgress.BeginGameplayAtLevelNumber(levelNumber, levelCatalog.Count);
            FMODAudioManager.Instance?.PlayClick();
            sceneLoadRequested = true;
            SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);
        }

        public void OpenSettings()
        {
            SetPanelState(main: false, settings: true, confirmation: false);
        }

        public void CloseSettings()
        {
            ShowMainPanel();
        }

        public void RequestResetProgress()
        {
            SetPanelState(main: false, settings: false, confirmation: true);
        }

        public void CancelResetProgress()
        {
            SetPanelState(main: false, settings: true, confirmation: false);
        }

        public void ConfirmResetProgress()
        {
            LevelProgress.ResetProgress();
            RefreshLevelButton();
            ShowMainPanel();
        }

        private void RefreshLevelButton()
        {
            bool hasLevels = levelCatalog != null && levelCatalog.Count > 0;
            if (levelButton != null)
            {
                levelButton.interactable = hasLevels && LivesInventory.CanPlay;
            }

            if (levelButtonLabel == null)
            {
                return;
            }

            if (hasLevels && !LivesInventory.CanPlay)
            {
                levelButtonLabel.text = "NO HEARTS  " + LivesInventory.RecoveryClock;
                return;
            }
            levelButtonLabel.text = hasLevels
                ? $"Play Level {LevelProgress.GetHighestUnlockedLevelNumber(levelCatalog.Count)}"
                : "No Levels";
        }

        private void ShowMainPanel()
        {
            SetPanelState(main: true, settings: false, confirmation: false);
        }

        private void SetPanelState(bool main, bool settings, bool confirmation)
        {
            if (mainPanel != null)
            {
                mainPanel.SetActive(main);
            }

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(settings);
            }

            if (resetConfirmationPanel != null)
            {
                resetConfirmationPanel.SetActive(confirmation);
            }
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class GameplayControlsView : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private Button runButton;
        [SerializeField] private TMP_Text runLabel;
        [SerializeField] private TMP_Text levelLabel;
        [SerializeField] private TMP_Text winDetail;
        [SerializeField] private TMP_Text goalRuleLabel;
        private int previousLevel = -1;
        private LevelData previousData;
        private bool settingRoute;
        private bool previousCanPlay = true;

        private void OnEnable()
        {
            if (gameManager != null) gameManager.StateChanged += RefreshState;
        }

        private void Start() => RefreshState(gameManager.State);

        private void Update()
        {
            bool canPlay = LivesInventory.CanPlay;
            if (previousCanPlay != canPlay) { previousCanPlay = canPlay; RefreshState(gameManager.State); }
            bool applying = gameManager != null && (gameManager.GetComponent<ShowLineBooster>()?.IsApplying ?? false);
            if (settingRoute != applying) { settingRoute = applying; RefreshState(gameManager.State); }
            if (levelLoader == null || (previousLevel == levelLoader.CurrentLevelIndex && ReferenceEquals(previousData, levelLoader.LoadedLevel))) return;
            previousLevel = levelLoader.CurrentLevelIndex;
            previousData = levelLoader.LoadedLevel;
            levelLabel.text = $"LEVEL {previousLevel + 1:00}";
            if (winDetail != null) winDetail.text = $"Level {previousLevel + 1} complete";
            if (goalRuleLabel != null && previousData != null)
            {
                bool shared=false,colored=false;
                foreach (CellData cell in previousData.map)
                    if (cell.o == "home")
                    {
                        int color=cell.props.Value<int?>("color") ?? -1;
                        if(color<0)shared=true;else colored=true;
                    }
                goalRuleLabel.text = shared && colored ? "COLOR / SHARED" : colored ? "MATCH COLORS" : "SHARED HOME";
            }
        }

        private void OnDisable()
        {
            if (gameManager != null) gameManager.StateChanged -= RefreshState;
        }

        public void Run()
        {
            if (gameManager.State != GameState.Planning || gameManager.IsPaused ||
                (gameManager.GetComponent<ShowLineBooster>()?.IsApplying ?? false)) return;
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Start,.65f);
            gameManager.BeginRun();
        }

        private void RefreshState(GameState state)
        {
            bool applying = gameManager.GetComponent<ShowLineBooster>()?.IsApplying ?? false;
            runButton.interactable = state == GameState.Planning && !applying && LivesInventory.CanPlay;
            runLabel.text = applying ? "SETTING ROUTE" : state == GameState.Running ? "RUNNING" :
                state == GameState.Resetting ? "RESETTING" :
                state == GameState.Lost ? "TIME'S UP" : "RUN";
        }
    }
}

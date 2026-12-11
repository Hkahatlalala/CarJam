using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>
    /// Booster 2 "Freeze Time": one tap stops the level clock for <see cref="BoosterInventory.FreezeTimeSeconds"/>
    /// seconds. Lives in the middle booster slot (scene object "LockedBooster2"); GameManager adds this component
    /// at runtime, so the scene needs no wiring. Unlocks on level <see cref="BoosterInventory.FreezeTimeUnlockLevel"/>.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(GameManager))]
    public sealed class FreezeTimeBooster : MonoBehaviour
    {
        private GameManager game;
        private LevelLoader levelLoader;
        private Button button;
        private GameObject lockIcon;
        private GameObject hintCard;
        private TMP_Text hintLabel;
        private LevelData observedLevel;
        private float messageUntil;
        private int shownFreezeSecond = -1;

        public bool CanUse => game != null && levelLoader != null && levelLoader.LoadedLevel != null &&
            !game.IsPaused && game.InputGate == null && !game.TimerFrozen &&
            !(game.GetComponent<ShowLineBooster>()?.IsApplying ?? false) &&
            (game.State == GameState.Planning || game.State == GameState.Running);

        private void Awake() => game = GetComponent<GameManager>();

        private void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(Use);
            button = null;
        }

        private void Update()
        {
            if (button == null) Bind();
            if (levelLoader == null) levelLoader = FindFirstObjectByType<LevelLoader>();
            LevelData loaded = levelLoader != null ? levelLoader.LoadedLevel : null;
            if (!ReferenceEquals(observedLevel, loaded))
            {
                observedLevel = loaded;
                messageUntil = 0f;
                if (loaded != null)
                {
                    bool wasUnlocked = BoosterInventory.IsFreezeTimeUnlocked;
                    BoosterInventory.EnsureUnlocked(levelLoader.CurrentLevelIndex + 1);
                    if (!wasUnlocked && BoosterInventory.IsFreezeTimeUnlocked)
                        ShowMessage("FREEZE TIME unlocked! Tap the blue booster");
                }
            }
            if (game.TimerFrozen)
            {
                int second = Mathf.CeilToInt(game.TimerFreezeSeconds);
                if (second != shownFreezeSecond) { shownFreezeSecond = second; ShowMessage("TIME FROZEN  " + second + "s", 1.1f); }
            }
            else if (shownFreezeSecond >= 0)
            {
                shownFreezeSecond = -1;
                messageUntil = 0f;
            }
            RefreshView();
        }

        /// <summary>Finds the middle booster slot and the hint card (a copy of the Show Line hint).</summary>
        private void Bind()
        {
            var hud = FindByPath("SafeArea/GameplayHUD/Footer");
            if (hud == null) return;
            var slot = hud.Find("BoosterTray/LockedBooster2");
            if (slot == null) return;
            button = slot.GetComponent<Button>();
            if (button == null) return;
            button.onClick.AddListener(Use);
            lockIcon = slot.Find("Lock")?.gameObject;

            var hint = hud.Find("FreezeTimeHint");
            if (hint == null)
            {
                var template = hud.Find("ShowLineHint");
                if (template != null)
                {
                    hint = Instantiate(template.gameObject, template.parent, false).transform;
                    hint.name = "FreezeTimeHint";
                }
            }
            if (hint != null)
            {
                hintCard = hint.gameObject;
                hintLabel = hint.GetComponentInChildren<TMP_Text>(true);
                hintCard.SetActive(false);
            }
        }

        private static Transform FindByPath(string path)
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas) continue;
                var found = canvas.transform.Find(path);
                if (found != null) return found;
            }
            return null;
        }

        public void Use()
        {
            if (!BoosterInventory.IsFreezeTimeUnlocked) return;
            if (game.TimerFrozen) return;
            if (!CanUse) return;
            if (BoosterInventory.FreezeTimeCount <= 0) { ShowMessage("No Freeze Time left"); return; }
            if (!BoosterInventory.TrySpendFreezeTime()) return;
            game.GetComponent<BigRoadBooster>()?.CancelSelection();
            game.GetComponent<ShowLineBooster>()?.CancelSelection();
            game.FreezeTimer(BoosterInventory.FreezeTimeSeconds);
            shownFreezeSecond = -1;
            if (!GameSfx.Play(GameSfx.FreezeTime, .8f)) FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Arrive, .7f);
            RefreshView();
        }

        private void ShowMessage(string text, float seconds = 2.5f)
        {
            if (hintLabel != null) hintLabel.text = text;
            messageUntil = Time.unscaledTime + seconds;
            if (hintCard != null) hintCard.SetActive(true);
        }

        private void RefreshView()
        {
            bool unlocked = BoosterInventory.IsFreezeTimeUnlocked;
            if (lockIcon != null && lockIcon.activeSelf == unlocked) lockIcon.SetActive(!unlocked);
            if (button != null)
            {
                bool active = unlocked && CanUse;
                if (button.interactable != active) button.interactable = active;
            }
            if (hintCard != null)
            {
                bool otherArmed = (game.GetComponent<BigRoadBooster>()?.IsArmed ?? false) || (game.GetComponent<ShowLineBooster>()?.IsArmed ?? false);
                bool show = !otherArmed && !game.IsPaused && game.State != GameState.Won && game.State != GameState.Lost &&
                    (game.TimerFrozen || Time.unscaledTime < messageUntil);
                if (hintCard.activeSelf != show) hintCard.SetActive(show);
            }
        }
    }
}

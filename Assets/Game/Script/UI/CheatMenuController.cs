using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class CheatMenuController : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private GameManager game;
        [SerializeField] private LevelLoader loader;
        [SerializeField] private Button tab, submitPassword, cancelPassword, jump, win, infinite, close;
        [SerializeField] private GameObject passwordPanel, menuPanel;
        [SerializeField] private TMP_InputField passwordInput, levelInput;
        [SerializeField] private TMP_Text passwordError, summary, message, range, infiniteLabel;
        private static CheatMenuController current;
        private static bool unlocked;
        private static int dismissedFrame = -1;
        [SerializeField] private Button resetProgress;
        private bool resetArmed;
        private bool awaitingOn, ownsPause;
        private int cycles;
        public static bool IsUnlocked => unlocked;
        public static bool IsModalOpen => current != null &&
            (current.passwordPanel.activeSelf || current.menuPanel.activeSelf);
        public static bool BlocksSettingsEscape => IsModalOpen || dismissedFrame == Time.frameCount;
        public bool IsMenuOpen => menuPanel != null && menuPanel.activeSelf;
        public bool IsPasswordOpen => passwordPanel != null && passwordPanel.activeSelf;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetSession() { unlocked = false; current = null; dismissedFrame = -1; LivesInventory.SetInfinite(false); }
        private void Awake()
        {
            current = this; passwordPanel.SetActive(false); menuPanel.SetActive(false);
            tab.gameObject.SetActive(unlocked);
            tab.onClick.AddListener(OpenMenu); submitPassword.onClick.AddListener(SubmitPassword);
            cancelPassword.onClick.AddListener(CancelPassword); jump.onClick.AddListener(JumpToLevel);
            win.onClick.AddListener(WinLevel); infinite.onClick.AddListener(ToggleInfiniteHearts);
            if(resetProgress!=null)resetProgress.onClick.AddListener(ResetProgress);
            close.onClick.AddListener(CloseMenu); passwordInput.onSubmit.AddListener(_ => SubmitPassword());
            levelInput.onSubmit.AddListener(_ => JumpToLevel());
        }
        private void OnDisable() => ReleasePause();
        private void OnDestroy() { if (current == this) current = null; }
        public static void ResetSecretSequence()
        {
            if (current == null) return;
            current.cycles = 0; current.awaitingOn = false;
        }
        public static void NotifySoundToggle(bool enabled)
        {
            if (current == null || IsModalOpen) return;
            if (!enabled) current.awaitingOn = true;
            else if (current.awaitingOn)
            {
                current.awaitingOn = false;
                if (++current.cycles >= 4)
                {
                    ResetSecretSequence();
                    if (unlocked) current.LockCheats();
                    else current.OpenPassword();
                }
            }
        }
        private void OpenPassword()
        {
            passwordInput.text = ""; passwordError.text = "";
            passwordPanel.SetActive(true); passwordInput.Select(); passwordInput.ActivateInputField();
        }
        private void LockCheats()
        {
            CloseMenu(); unlocked = false; tab.gameObject.SetActive(false);
            LivesInventory.SetInfinite(false);
        }
        public void CancelPassword()
        {
            dismissedFrame = Time.frameCount;
            passwordInput.text = ""; passwordPanel.SetActive(false); ResetSecretSequence();
        }
        public void SubmitPassword()
        {
            if (!passwordPanel.activeSelf) return;
            if (!string.Equals(passwordInput.text.Trim(), "hkahatlalala", StringComparison.OrdinalIgnoreCase))
            {
                passwordError.text = "Incorrect password"; passwordInput.Select(); return;
            }
            unlocked = true; passwordInput.text = ""; passwordPanel.SetActive(false);
            CloseSettings(); tab.gameObject.SetActive(true);
        }
        private void CloseSettings()
        {
            foreach (var settings in FindObjectsByType<AudioSettingsPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (settings.IsOpen) settings.Close();
        }
        public void OpenMenu()
        {
            if (!unlocked || menuPanel.activeSelf) return;
            CloseSettings();
            if (game != null && !game.IsPaused) { game.SetPaused(true); ownsPause = true; }
            levelInput.text = loader != null ? (loader.CurrentLevelIndex + 1).ToString() : "1";
            resetArmed=false;if(resetProgress!=null)resetProgress.GetComponentInChildren<TMP_Text>().text="Reset Progress";message.text = ""; menuPanel.SetActive(true); RefreshView();
        }
        public void CloseMenu() { resetArmed=false;dismissedFrame = Time.frameCount; menuPanel.SetActive(false); ReleasePause(); }
        private void ReleasePause()
        {
            if (ownsPause && game != null) game.SetPaused(false);
            ownsPause = false;
        }
        public void JumpToLevel()
        {
            if (!unlocked || !menuPanel.activeSelf) return;
            int count = loader != null ? loader.AvailableLevelCount : catalog != null ? catalog.Count : 0;
            if (!int.TryParse(levelInput.text, out int number) || number < 1 || number > count)
            { message.text = "Enter a level from 1 to " + count; return; }
            if (!LivesInventory.CanPlay) { message.text = "No hearts. Wait " + LivesInventory.RecoveryClock + " or enable infinite hearts."; return; }
            if (loader != null)
            {
                CloseMenu();
                if (!loader.CheatLoadLevel(number)) { menuPanel.SetActive(true); message.text = "Level could not be loaded."; }
            }
            else
            {
                CloseMenu(); LevelProgress.BeginGameplayAtLevelNumber(number, count); Time.timeScale = 1;
                SceneManager.LoadScene("MainGame");
            }
        }
        public void WinLevel()
        {
            if (!unlocked || !menuPanel.activeSelf || game == null) return;
            CloseMenu(); game.CheatWinCurrentLevel();
        }
        public void ToggleInfiniteHearts()
        {
            if (!unlocked || !menuPanel.activeSelf) return;
            LivesInventory.SetInfinite(!LivesInventory.CheatInfinite); RefreshView();
        }
        public void ResetProgress()
        {
            if(!unlocked||!IsMenuOpen)return;
            if(!resetArmed){resetArmed=true;resetProgress.GetComponentInChildren<TMP_Text>().text="Confirm Reset";message.text="Reset levels, hearts, boosters and garage?\nPress Confirm Reset again; X cancels.";return;}
            LevelProgress.ResetProgress();resetArmed=false;resetProgress.GetComponentInChildren<TMP_Text>().text="Reset Progress";message.text="Progress reset to Level 1.";
            FMODAudioManager.Instance?.PlayClick();RefreshView();
            if(loader!=null){CloseMenu();loader.ReturnToHome();}
        }
        private void Update()
        {
            if (menuPanel.activeSelf) RefreshView();
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (passwordPanel.activeSelf) CancelPassword();
            else if (menuPanel.activeSelf) CloseMenu();
        }
        private void RefreshView()
        {
            int count = loader != null ? loader.AvailableLevelCount : catalog != null ? catalog.Count : 0;
            range.text = "LEVEL 1 - " + count;
            summary.text = LivesInventory.Infinite ? "HEARTS: INFINITE" : "HEARTS: " + LivesInventory.Count + " / 5" +
                (LivesInventory.Count < LivesInventory.Maximum ? "   +1 IN " + LivesInventory.RecoveryClock : "");
            infiniteLabel.text = "INFINITE HEARTS: " + (LivesInventory.CheatInfinite ? "ON" : "OFF");
            win.interactable = game != null && loader != null && game.State != GameState.Won;
            jump.interactable = count > 0;
        }
    }
}

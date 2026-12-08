using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class AudioSettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Toggle soundToggle;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private TMP_Text sfxValue;
        [SerializeField] private TMP_Text musicValue;
        [SerializeField] private Button musicButton;
        [SerializeField] private Button soundButton;
        [SerializeField] private Button vibrationButton;
        [SerializeField] private Button notificationsButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private GameObject musicOff;
        [SerializeField] private GameObject soundOff;
        [SerializeField] private GameObject vibrationOff;
        [SerializeField] private TMP_Text notificationLabel;
        [SerializeField] private RectTransform notificationKnob;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private HomeScreenController homeScreen;
        [SerializeField] private GameObject resetConfirmationPanel;
        private const string MasterSoundKey = "CarJam.Audio.SoundEnabled";
        private const string MusicVolumeKey = "CarJam.Audio.MusicVolume";
        private const string SfxVolumeKey = "CarJam.Audio.SfxVolume";
        private const string RememberedMusicKey = "CarJam.Audio.LastMusicVolume";
        private const string RememberedSfxKey = "CarJam.Audio.LastSfxVolume";
        private const string NotificationsKey = "CarJam.Settings.NotificationsEnabled";
        private const float DefaultMusicVolume = .6f;
        private const float DefaultSfxVolume = .8f;
        private const float MinimumAudibleVolume = .0001f;
        private bool ownsPause;
        private bool musicEnabled;
        private bool sfxEnabled;
        private bool notificationsEnabled;

        public bool IsOpen => (panel != null && panel.activeSelf) ||
            (resetConfirmationPanel != null && resetConfirmationPanel.activeSelf);

        private void Awake()
        {
            if (soundToggle != null) soundToggle.onValueChanged.AddListener(SetSound);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(SetSfx);
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(SetMusic);
            if (musicButton != null) musicButton.onClick.AddListener(ToggleMusic);
            if (soundButton != null) soundButton.onClick.AddListener(ToggleSound);
            if (vibrationButton != null) vibrationButton.onClick.AddListener(ToggleVibration);
            if (notificationsButton != null) notificationsButton.onClick.AddListener(ToggleNotifications);
            if (saveButton != null) saveButton.onClick.AddListener(SaveProgress);
            RefreshControls();
            if (panel != null) panel.SetActive(false);
            if (resetConfirmationPanel != null) resetConfirmationPanel.SetActive(false);
        }

        private void Update()
        {
            if (!CheatMenuController.BlocksSettingsEscape && IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (resetConfirmationPanel != null && resetConfirmationPanel.activeSelf) CancelProgressReset();
                else Close();
            }
        }

        public void Open()
        {
            if (IsOpen || panel == null) return;
            if (gameManager != null && !gameManager.IsPaused)
            {
                gameManager.SetPaused(true);
                ownsPause = true;
            }
            CheatMenuController.ResetSecretSequence();
            RefreshControls();
            panel.SetActive(true);
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Open,.35f);
            HapticFeedback.Pulse();
        }

        public void Close()
        {
            if (!IsOpen) return;
            CheatMenuController.ResetSecretSequence();
            if (panel != null) panel.SetActive(false);
            if (resetConfirmationPanel != null) resetConfirmationPanel.SetActive(false);
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Close,.3f);
            HapticFeedback.Pulse();
            ReleasePause();
        }

        public void ReturnHome()
        {
            PressUtility();
            if (panel != null) panel.SetActive(false);
            ReleasePause();
            levelLoader?.ReturnToHome();
        }

        public void RetryLevel()
        {
            if (!IsOpen || levelLoader == null || gameManager == null) return;
            CheatMenuController.ResetSecretSequence();
            if (panel != null) panel.SetActive(false);
            if (resetConfirmationPanel != null) resetConfirmationPanel.SetActive(false);
            ReleasePause();
            PressUtility();
            levelLoader.RestartCurrentLevelFromSettings();
        }

        public void RequestProgressReset()
        {
            if (homeScreen == null || resetConfirmationPanel == null || panel == null || !panel.activeSelf) return;
            PressUtility();
            panel.SetActive(false);
            resetConfirmationPanel.SetActive(true);
        }

        public void CancelProgressReset()
        {
            if (homeScreen == null || resetConfirmationPanel == null || panel == null || !resetConfirmationPanel.activeSelf) return;
            PressUtility();
            resetConfirmationPanel.SetActive(false);
            panel.SetActive(true);
            RefreshControls();
        }

        public void ConfirmProgressReset()
        {
            if (homeScreen == null || resetConfirmationPanel == null || panel == null || !resetConfirmationPanel.activeSelf) return;
            PressUtility();
            homeScreen.ConfirmResetProgress();
            resetConfirmationPanel.SetActive(false);
            panel.SetActive(true);
            RefreshControls();
        }

        private void OnDisable() => ReleasePause();

        private void ReleasePause()
        {
            if (ownsPause && gameManager != null) gameManager.SetPaused(false);
            ownsPause = false;
        }

        private void RefreshControls()
        {
            FMODAudioManager audio = FMODAudioManager.Instance;
            bool masterEnabled = audio != null ? audio.SoundEnabled : PlayerPrefs.GetInt(MasterSoundKey, 1) != 0;
            float sfxVolume = ReadSfxVolume(audio);
            float musicVolume = ReadMusicVolume(audio);
            musicEnabled = masterEnabled && musicVolume > MinimumAudibleVolume;
            sfxEnabled = masterEnabled && sfxVolume > MinimumAudibleVolume;
            RememberNonzeroVolume(RememberedMusicKey, musicVolume);
            RememberNonzeroVolume(RememberedSfxKey, sfxVolume);
            if (soundToggle != null) soundToggle.SetIsOnWithoutNotify(masterEnabled);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfxVolume);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(musicVolume);
            if (musicOff != null) musicOff.SetActive(!musicEnabled);
            if (soundOff != null) soundOff.SetActive(!sfxEnabled);
            if (vibrationOff != null) vibrationOff.SetActive(!HapticFeedback.Enabled);
            notificationsEnabled = PlayerPrefs.GetInt(NotificationsKey, 0) != 0;
            var notificationSurface = notificationsButton != null ?
                notificationsButton.transform.Find("Surface")?.GetComponent<HomeSurfaceGraphic>() : null;
            if (notificationSurface != null)
                notificationSurface.Configure(notificationsEnabled ? HomeSurfaceGraphic.Surface.Green : HomeSurfaceGraphic.Surface.Charcoal, 43f, true);
            if (notificationLabel != null)
            {
                notificationLabel.text = notificationsEnabled ? "On" : "Off";
                Vector2 labelPosition = notificationLabel.rectTransform.anchoredPosition;
                labelPosition.x = notificationsEnabled ? -35f : 35f;
                notificationLabel.rectTransform.anchoredPosition = labelPosition;
            }
            if (notificationKnob != null && notificationKnob.parent is RectTransform track)
            {
                float travel = Mathf.Max(0f, (track.rect.width - notificationKnob.rect.width) * .5f - 8f);
                Vector2 position = notificationKnob.anchoredPosition;
                position.x = notificationsEnabled ? travel : -travel;
                notificationKnob.anchoredPosition = position;
            }
            RefreshLabels();
        }

        public void ToggleMusic()
        {
            RefreshControls();
            bool enabled = !musicEnabled;
            FMODAudioManager audio = FMODAudioManager.Instance;
            RememberNonzeroVolume(RememberedMusicKey, ReadMusicVolume(audio));
            float volume = enabled ? RememberedVolume(RememberedMusicKey, DefaultMusicVolume) : 0f;
            if (enabled) EnableMasterForChannel(audio, true);
            if (audio != null) audio.SetMusicVolume(volume);
            else { PlayerPrefs.SetFloat(MusicVolumeKey, volume); PlayerPrefs.Save(); }
            RefreshControls();
            PressUtility();
            if (IsOpen && panel != null && panel.activeSelf) CheatMenuController.NotifySoundToggle(enabled);
        }

        public void ToggleSound()
        {
            RefreshControls();
            bool enabled = !sfxEnabled;
            FMODAudioManager audio = FMODAudioManager.Instance;
            RememberNonzeroVolume(RememberedSfxKey, ReadSfxVolume(audio));
            // Let the disabling tap play before the SFX bus is muted.
            if (!enabled) PressUtility();
            float volume = enabled ? RememberedVolume(RememberedSfxKey, DefaultSfxVolume) : 0f;
            if (enabled) EnableMasterForChannel(audio, false);
            if (audio != null) audio.SetSfxVolume(volume);
            else { PlayerPrefs.SetFloat(SfxVolumeKey, volume); PlayerPrefs.Save(); }
            RefreshControls();
            if (enabled) PressUtility();
        }

        public void ToggleVibration()
        {
            HapticFeedback.Enabled = !HapticFeedback.Enabled;
            RefreshControls();
            PressUtility();
        }

        public void ToggleNotifications()
        {
            notificationsEnabled = PlayerPrefs.GetInt(NotificationsKey, 0) == 0;
            PlayerPrefs.SetInt(NotificationsKey, notificationsEnabled ? 1 : 0);
            PlayerPrefs.Save();
            RefreshControls();
            PressUtility();
        }

        public void SaveProgress()
        {
            PlayerPrefs.Save();
            PressUtility();
        }

        public void PressUtility()
        {
            FMODAudioManager.Instance?.PlayClick();
            HapticFeedback.Pulse();
        }

        private static float ReadMusicVolume(FMODAudioManager audio) => audio != null ?
            audio.MusicVolume : ValidVolume(PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume), DefaultMusicVolume);

        private static float ReadSfxVolume(FMODAudioManager audio) => audio != null ?
            audio.SfxVolume : ValidVolume(PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume), DefaultSfxVolume);

        private static float ValidVolume(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);

        private static float RememberedVolume(string key, float fallback)
        {
            float volume = ValidVolume(PlayerPrefs.GetFloat(key, fallback), fallback);
            return volume > MinimumAudibleVolume ? volume : fallback;
        }

        private static void RememberNonzeroVolume(string key, float volume)
        {
            if (!float.IsNaN(volume) && !float.IsInfinity(volume) && volume > MinimumAudibleVolume)
                PlayerPrefs.SetFloat(key, Mathf.Clamp01(volume));
        }

        private static void EnableMasterForChannel(FMODAudioManager audio, bool enablingMusic)
        {
            bool masterEnabled = audio != null ? audio.SoundEnabled : PlayerPrefs.GetInt(MasterSoundKey, 1) != 0;
            if (masterEnabled) return;
            // Migrate the old global mute without turning the other channel on as a side effect.
            if (enablingMusic)
            {
                RememberNonzeroVolume(RememberedSfxKey, ReadSfxVolume(audio));
                if (audio != null) audio.SetSfxVolume(0f);
                else PlayerPrefs.SetFloat(SfxVolumeKey, 0f);
            }
            else
            {
                RememberNonzeroVolume(RememberedMusicKey, ReadMusicVolume(audio));
                if (audio != null) audio.SetMusicVolume(0f);
                else PlayerPrefs.SetFloat(MusicVolumeKey, 0f);
            }
            if (audio != null) audio.SetSoundEnabled(true);
            else PlayerPrefs.SetInt(MasterSoundKey, 1);
        }

        private void SetSound(bool value)
        {
            FMODAudioManager.Instance?.SetSoundEnabled(value);
            if (value) FMODAudioManager.Instance?.PlayClick();
            RefreshControls();
        }

        private void SetSfx(float value)
        {
            FMODAudioManager.Instance?.SetSfxVolume(value);
            RememberNonzeroVolume(RememberedSfxKey, value);
            RefreshControls();
        }

        private void SetMusic(float value)
        {
            FMODAudioManager.Instance?.SetMusicVolume(value);
            RememberNonzeroVolume(RememberedMusicKey, value);
            RefreshControls();
        }

        private void RefreshLabels()
        {
            if (sfxValue != null && sfxSlider != null) sfxValue.text = $"{Mathf.RoundToInt(sfxSlider.value * 100f)}%";
            if (musicValue != null && musicSlider != null) musicValue.text = $"{Mathf.RoundToInt(musicSlider.value * 100f)}%";
            bool masterEnabled = soundToggle != null ? soundToggle.isOn :
                FMODAudioManager.Instance == null || FMODAudioManager.Instance.SoundEnabled;
            if (sfxSlider != null) sfxSlider.interactable = masterEnabled;
            if (musicSlider != null) musicSlider.interactable = masterEnabled;
        }
    }
}

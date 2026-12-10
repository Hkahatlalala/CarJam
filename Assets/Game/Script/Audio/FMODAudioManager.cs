using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CarJam
{
    [DefaultExecutionOrder(-1100)]
    [DisallowMultipleComponent]
    public sealed class FMODAudioManager : MonoBehaviour
    {
        private const string LogPrefix = "[CarJam][FMOD]";
        private const string SoundKey = "CarJam.Audio.SoundEnabled";
        private const string SfxKey = "CarJam.Audio.SfxVolume";
        private const string MusicKey = "CarJam.Audio.MusicVolume";
        private const int MaximumSfxInstances = 48;

        [Header("Music - looping FMOD events")]
        [SerializeField] private EventReference homeMusicEvent;
        [SerializeField] private EventReference gameplayMusicEvent;
        [SerializeField, Min(0.05f)] private float crossfadeSeconds = 0.8f;

        [Header("SFX - one-shot FMOD events")]
        [SerializeField] private EventReference crashEvent;
        [SerializeField] private EventReference clickEvent;
        [SerializeField] private EventReference winEvent;
        [SerializeField, Range(0f, 1f)] private float clickGain = 0.8f;
        [SerializeField, Range(0f, 1f)] private float crashGain = 0.9f;
        [SerializeField, Range(0f, 1f)] private float winGain = 0.9f;

        private struct PlayingSfx
        {
            public EventInstance Instance;
            public float Gain;
        }

        private readonly List<PlayingSfx> playingSfx = new List<PlayingSfx>();
        private readonly HashSet<string> reportedWarnings = new HashSet<string>();
        private EventInstance homeMusic;
        private EventInstance gameplayMusic;
        private float homeWeight;
        private float gameplayWeight;
        private float fadeStartHome;
        private float fadeStartGameplay;
        private float targetHome;
        private float targetGameplay;
        private float fadeElapsed;
        private bool initialized;
        private FeedbackAudio feedback;
        private GameAudioExtras extras;
        private float gameplayDuck = 1f;
        private float musicFocus=1f,smoothedFocus=1f;

        public static FMODAudioManager Instance { get; private set; }
        public bool SoundEnabled { get; private set; } = true;
        public float SfxVolume { get; private set; } = 0.8f;
        public float MusicVolume { get; private set; } = 0.6f;
        public float HomeMusicWeight => homeWeight;
        public float GameplayMusicWeight => gameplayWeight;
        public int ActiveSfxCount => playingSfx.Count;
        public event Action SettingsChanged;
        /// <summary>Path-based FMOD events added later (UI, boosters, difficulty music). See GameSfx.</summary>
        public GameAudioExtras Extras => extras;
        /// <summary>Volume the gameplay music currently plays at (settings, pause focus and scene crossfade).</summary>
        public float GameplayMusicLevel => (SoundEnabled ? MusicVolume * smoothedFocus : 0f) * gameplayWeight;
        /// <summary>0..1 multiplier on the normal gameplay loop, used while a difficulty loop replaces it.</summary>
        public void SetGameplayDuck(float value) { gameplayDuck = Mathf.Clamp01(value); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            // Stop the legacy emitter before ObjectStart to prevent a duplicate scene BGM.
            DisableLegacyEmitter();
            if (Instance != null && Instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            feedback=GetComponent<FeedbackAudio>();
            extras=GetComponent<GameAudioExtras>();if(extras==null)extras=gameObject.AddComponent<GameAudioExtras>();
            DontDestroyOnLoad(gameObject);
            SoundEnabled = PlayerPrefs.GetInt(SoundKey, 1) != 0;
            SfxVolume = ReadVolume(SfxKey, 0.8f);
            MusicVolume = ReadVolume(MusicKey, 0.6f);
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            if (Instance != this) return;
            initialized = true;
            TransitionToScene(SceneManager.GetActiveScene().name);
        }

        private void Update()
        {
            if (!initialized) return;
            smoothedFocus=Mathf.Lerp(smoothedFocus,musicFocus,1f-Mathf.Exp(-8f*Time.unscaledDeltaTime));
            fadeElapsed = Mathf.Min(crossfadeSeconds, fadeElapsed + Time.unscaledDeltaTime);
            float t = crossfadeSeconds <= 0f ? 1f : Mathf.Clamp01(fadeElapsed / crossfadeSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            homeWeight = Mathf.Lerp(fadeStartHome, targetHome, eased);
            gameplayWeight = Mathf.Lerp(fadeStartGameplay, targetGameplay, eased);
            ApplyMusicVolumes();

            if (t >= 1f)
            {
                if (targetHome == 0f) StopAndRelease(ref homeMusic);
                if (targetGameplay == 0f) StopAndRelease(ref gameplayMusic);
            }
            ReleaseFinishedSfx();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            feedback?.StopGameplayVoices(true);feedback?.SetGameplayPaused(false);
            musicFocus=1f;
            if (initialized) TransitionToScene(scene.name);
        }

        private void TransitionToScene(string sceneName)
        {
            targetHome = sceneName == "HomeScreen" ? 1f : 0f;
            targetGameplay = sceneName == "MainGame" ? 1f : 0f;
            fadeStartHome = homeWeight;
            fadeStartGameplay = gameplayWeight;
            fadeElapsed = 0f;
            if (targetHome > 0f) EnsureMusic(ref homeMusic, homeMusicEvent, "Home music");
            if (targetGameplay > 0f) EnsureMusic(ref gameplayMusic, gameplayMusicEvent, "Gameplay music");
        }

        public void SetSoundEnabled(bool enabled)
        {
            SoundEnabled = enabled;
            PlayerPrefs.SetInt(SoundKey, enabled ? 1 : 0);
            SaveAndApplySettings();
        }

        public void SetSfxVolume(float volume)
        {
            SfxVolume = ValidVolume(volume, SfxVolume);
            PlayerPrefs.SetFloat(SfxKey, SfxVolume);
            SaveAndApplySettings();
        }

        public void SetMusicVolume(float volume)
        {
            MusicVolume = ValidVolume(volume, MusicVolume);
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
            SaveAndApplySettings();
        }

        private static float ReadVolume(string key, float fallback)
        {
            return ValidVolume(PlayerPrefs.GetFloat(key, fallback), fallback);
        }

        private static float ValidVolume(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);
        }

        private void SaveAndApplySettings()
        {
            ApplyMusicVolumes();
            ApplySfxVolumes();
            feedback?.RefreshVolumes();
            PlayerPrefs.Save();
            SettingsChanged?.Invoke();
        }

        public void PlayFeedback(FeedbackCue cue,float gain=.55f) => feedback?.Play(cue,gain);
        public void PlayDenied(){if(!GameSfx.Play(GameSfx.Deny,.7f))feedback?.PlayUiDenied();}
        public void SetMusicFocus(float value) { musicFocus=Mathf.Clamp(value,.3f,1f); }

        public void PlayLose()=>feedback?.Play(FeedbackCue.Lose,.8f);
        public void SetGameplayFeedbackPaused(bool paused)=>feedback?.SetGameplayPaused(paused);
        public void StopGameplayFeedback()=>feedback?.StopGameplayVoices();

        public void PlayCrash() => PlaySfx(crashEvent, crashGain, nameof(crashEvent));
        public void PlayClick() => PlaySfx(clickEvent, clickGain, nameof(clickEvent));
        public void PlayWin() => PlaySfx(winEvent, winGain, nameof(winEvent));

        private void PlaySfx(EventReference reference, float gain, string label)
        {
            if (!SoundEnabled || SfxVolume <= 0f) return;
            if (reference.IsNull)
            {
                WarnOnce(label, $"'{label}' is not assigned.");
                return;
            }

            EventInstance instance = default;
            try
            {
                ReleaseFinishedSfx();
                if (playingSfx.Count >= MaximumSfxInstances)
                {
                    EventInstance oldest = playingSfx[0].Instance;
                    StopAndRelease(ref oldest);
                    playingSfx.RemoveAt(0);
                }
                instance = RuntimeManager.CreateInstance(reference);
                instance.setVolume(SfxVolume * gain);
                FMOD.RESULT result = instance.start();
                if (result != FMOD.RESULT.OK)
                {
                    StopAndRelease(ref instance);
                    WarnOnce(label, $"Could not start '{label}': {result}.");
                    return;
                }
                // Retain ownership so settings also affect sounds already playing.
                playingSfx.Add(new PlayingSfx { Instance = instance, Gain = gain });
            }
            catch (Exception exception)
            {
                StopAndRelease(ref instance);
                WarnOnce(label, $"Could not play '{label}': {exception.Message}");
            }
        }

        private void EnsureMusic(ref EventInstance instance, EventReference reference, string label)
        {
            if (instance.isValid()) return;
            if (reference.IsNull)
            {
                WarnOnce(label, $"'{label}' is not assigned.");
                return;
            }
            try
            {
                instance = RuntimeManager.CreateInstance(reference);
                instance.setVolume(0f);
                FMOD.RESULT result = instance.start();
                if (result != FMOD.RESULT.OK)
                {
                    StopAndRelease(ref instance);
                    WarnOnce(label, $"Could not start '{label}': {result}.");
                }
            }
            catch (Exception exception)
            {
                StopAndRelease(ref instance);
                WarnOnce(label, $"Could not play '{label}': {exception.Message}");
            }
        }

        private void ApplyMusicVolumes()
        {
            float volume = SoundEnabled ? MusicVolume*smoothedFocus : 0f;
            if (homeMusic.isValid()) homeMusic.setVolume(homeWeight * volume);
            if (gameplayMusic.isValid()) gameplayMusic.setVolume(gameplayWeight * volume * gameplayDuck);
        }

        private void ApplySfxVolumes()
        {
            float volume = SoundEnabled ? SfxVolume : 0f;
            for (int i = 0; i < playingSfx.Count; i++)
                if (playingSfx[i].Instance.isValid())
                    playingSfx[i].Instance.setVolume(volume * playingSfx[i].Gain);
        }

        private void ReleaseFinishedSfx()
        {
            for (int i = playingSfx.Count - 1; i >= 0; i--)
            {
                EventInstance instance = playingSfx[i].Instance;
                if (instance.isValid() && instance.getPlaybackState(out PLAYBACK_STATE state) == FMOD.RESULT.OK &&
                    state != PLAYBACK_STATE.STOPPED) continue;
                if (instance.isValid()) instance.release();
                playingSfx.RemoveAt(i);
            }
        }

        private void DisableLegacyEmitter()
        {
            StudioEventEmitter emitter = GetComponent<StudioEventEmitter>();
            if (emitter == null) return;
            emitter.EventPlayTrigger = EmitterGameEvent.None;
            emitter.EventStopTrigger = EmitterGameEvent.None;
            if (emitter.IsActive) emitter.Stop();
            emitter.enabled = false;
        }

        private void WarnOnce(string key, string message)
        {
            if (reportedWarnings.Add(key)) Debug.LogWarning($"{LogPrefix} {message}", this);
        }

        private static void StopAndRelease(ref EventInstance instance)
        {
            if (!instance.isValid()) return;
            instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            instance.release();
            instance.clearHandle();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            StopAndRelease(ref homeMusic);
            StopAndRelease(ref gameplayMusic);
            for (int i = 0; i < playingSfx.Count; i++)
            {
                EventInstance instance = playingSfx[i].Instance;
                StopAndRelease(ref instance);
            }
            playingSfx.Clear();
            Instance = null;
        }
    }
}

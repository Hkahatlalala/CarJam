using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CarJam
{
    /// <summary>FMOD Studio event paths for the sounds added in Dec 2026 (project FMOD/CarJam).</summary>
    public static class GameSfx
    {
        public const string Purchase = "event:/SFX/UI/Purchase";
        public const string Equip = "event:/SFX/UI/Equip";
        public const string Deny = "event:/SFX/UI/Deny";
        public const string BigRoad = "event:/SFX/Booster/BigRoad";
        public const string ShowLine = "event:/SFX/Booster/ShowLine";
        public const string FreezeTime = "event:/SFX/Booster/FreezeTime";
        public const string HardSting = "event:/SFX/Difficulty/Hard";
        public const string VeryHardSting = "event:/SFX/Difficulty/VeryHard";
        public const string HardMusic = "event:/BFX/BackgroundHard";
        public const string VeryHardMusic = "event:/BFX/BackgroundVeryHard";

        /// <summary>Plays a one-shot. Returns false when the event is missing (banks not rebuilt yet) so callers can fall back.</summary>
        public static bool Play(string path, float gain = .8f)
        {
            var extras = FMODAudioManager.Instance != null ? FMODAudioManager.Instance.Extras : null;
            return extras != null && extras.PlayOneShot(path, gain);
        }
    }

    /// <summary>
    /// Extra FMOD audio that lives next to <see cref="FMODAudioManager"/>: UI/booster one-shots by event path, and
    /// difficulty music. When a Hard or Very Hard level is loaded, the normal gameplay music fades out, the matching
    /// tense loop fades in and a short warning sting plays.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameAudioExtras : MonoBehaviour
    {
        private const string LogPrefix = "[CarJam][FMOD]";
        private const float MusicFadeSeconds = .6f;

        private struct OneShot
        {
            public EventInstance Instance;
            public float Gain;
        }

        private readonly List<OneShot> oneShots = new List<OneShot>();
        private readonly HashSet<string> warned = new HashSet<string>();
        private FMODAudioManager owner;
        private LevelLoader loader;
        private LevelData lastLevel;
        private EventInstance music, fadingMusic;
        private string musicPath;
        private float musicWeight, fadingWeight;

        private void Awake()
        {
            owner = GetComponent<FMODAudioManager>();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Stop(ref music);
            Stop(ref fadingMusic);
            foreach (var shot in oneShots) { var instance = shot.Instance; Stop(ref instance); }
            oneShots.Clear();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            loader = null;
            lastLevel = null;
            if (scene.name != "MainGame") SetMusic(null);
        }

        public bool PlayOneShot(string path, float gain)
        {
            if (owner == null || !owner.SoundEnabled || owner.SfxVolume <= 0f) return true; // muted on purpose: nothing to fall back to
            if (!TryCreate(path, out var instance)) return false;
            instance.setVolume(owner.SfxVolume * Mathf.Clamp01(gain));
            if (instance.start() != FMOD.RESULT.OK) { Stop(ref instance); return false; }
            oneShots.Add(new OneShot { Instance = instance, Gain = Mathf.Clamp01(gain) });
            return true;
        }

        private void Update()
        {
            if (owner == null) return;
            WatchLevel();
            UpdateMusic();
            float sfx = owner.SoundEnabled ? owner.SfxVolume : 0f;
            for (int i = oneShots.Count - 1; i >= 0; i--)
            {
                var shot = oneShots[i];
                if (!Alive(shot.Instance)) { var instance = shot.Instance; Stop(ref instance); oneShots.RemoveAt(i); continue; }
                shot.Instance.setVolume(sfx * shot.Gain);
            }
        }

        private void WatchLevel()
        {
            if (SceneManager.GetActiveScene().name != "MainGame") return;
            if (loader == null) loader = FindFirstObjectByType<LevelLoader>();
            var level = loader != null ? loader.LoadedLevel : null;
            if (level == null || ReferenceEquals(level, lastLevel)) return;
            lastLevel = level;
            string difficulty = (level.diff ?? "normal").Trim().ToLowerInvariant();
            string path = difficulty == "very hard" ? GameSfx.VeryHardMusic : difficulty == "hard" ? GameSfx.HardMusic : null;
            SetMusic(path);
            if (path != null) PlayOneShot(difficulty == "very hard" ? GameSfx.VeryHardSting : GameSfx.HardSting, .9f);
        }

        private void SetMusic(string path)
        {
            if (path == musicPath) return;
            // The current difficulty loop fades out while the new one (if any) fades in.
            Stop(ref fadingMusic);
            fadingMusic = music; fadingWeight = musicWeight;
            music = default; musicWeight = 0f; musicPath = path;
            if (path == null) return;
            if (!TryCreate(path, out music)) { musicPath = null; return; }
            music.setVolume(0f);
            if (music.start() != FMOD.RESULT.OK) { Stop(ref music); musicPath = null; }
        }

        private void UpdateMusic()
        {
            float step = Time.unscaledDeltaTime / MusicFadeSeconds;
            bool playing = music.isValid();
            musicWeight = Mathf.MoveTowards(musicWeight, playing ? 1f : 0f, step);
            fadingWeight = Mathf.MoveTowards(fadingWeight, 0f, step);
            float level = owner.GameplayMusicLevel;
            if (playing) music.setVolume(level * musicWeight);
            if (fadingMusic.isValid())
            {
                fadingMusic.setVolume(level * fadingWeight);
                if (fadingWeight <= 0f) Stop(ref fadingMusic);
            }
            // Duck the normal gameplay loop by however much difficulty music is audible.
            owner.SetGameplayDuck(1f - Mathf.Max(musicWeight, fadingWeight));
        }

        private bool TryCreate(string path, out EventInstance instance)
        {
            instance = default;
            try
            {
                var result = RuntimeManager.StudioSystem.getEvent(path, out EventDescription description);
                if (result != FMOD.RESULT.OK || !description.isValid())
                {
                    Warn(path, $"'{path}' is not in the loaded banks ({result}). Open FMOD/CarJam/CarJam.fspro in FMOD Studio and Build (F7).");
                    return false;
                }
                result = description.createInstance(out instance);
                if (result == FMOD.RESULT.OK) return true;
                Warn(path, $"Could not create '{path}': {result}.");
            }
            catch (Exception exception)
            {
                Warn(path, $"Could not create '{path}': {exception.Message}");
            }
            instance = default;
            return false;
        }

        private void Warn(string key, string message)
        {
            if (warned.Add(key)) Debug.LogWarning($"{LogPrefix} {message}", this);
        }

        private static bool Alive(EventInstance instance) =>
            instance.isValid() && instance.getPlaybackState(out PLAYBACK_STATE state) == FMOD.RESULT.OK && state != PLAYBACK_STATE.STOPPED;

        private static void Stop(ref EventInstance instance)
        {
            if (!instance.isValid()) return;
            instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            instance.release();
            instance.clearHandle();
        }
    }
}

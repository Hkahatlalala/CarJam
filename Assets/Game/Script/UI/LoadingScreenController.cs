using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class LoadingScreenController : MonoBehaviour
    {
        [SerializeField] private LoadingProgressGraphic loadingBar;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private string homeSceneName = "HomeScreen";
        [SerializeField] private string gameplaySceneName = "MainGame";
        [SerializeField] private LevelCatalog levelCatalog;
        private string targetSceneName;
        [SerializeField, Min(0f)] private float minimumVisibleSeconds = 1.2f;
        [SerializeField, Min(0f)] private float fadeSeconds = .25f;
        [SerializeField, Min(.01f)] private float progressSpeed = 1.25f;

        private static LoadingScreenController current;
        private AsyncOperation homeLoad;
        private float visibleSince;

        public float Progress { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;

        private void Awake()
        {
            if (current != null && current != this)
            {
                enabled = false;
                Destroy(gameObject);
                return;
            }

            current = this;
            DontDestroyOnLoad(gameObject);
            visibleSince = Time.realtimeSinceStartup;
            if (loadingBar == null) loadingBar = GetComponentInChildren<LoadingProgressGraphic>(true);
            if (canvasGroup == null) canvasGroup = GetComponentInChildren<CanvasGroup>(true);
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = false;
            SetProgress(0f);
        }

        private IEnumerator Start()
        {
            if (current != this) yield break;
            // Paint the loading screen before starting scene work.
            yield return null;
            _ = GoldInventory.Count;
            LivesInventory.Refresh();
            int count = levelCatalog != null ? levelCatalog.Count : 1;
            int highestLevel = LevelProgress.GetHighestUnlockedLevelNumber(count);
            // Winning level 10 unlocks level 11. Later launches begin at Home.
            targetSceneName = LivesInventory.CanPlay && highestLevel <= 10 ? gameplaySceneName : homeSceneName;
            if (targetSceneName == gameplaySceneName)
            {
                LevelProgress.BeginGameplayAtLevelNumber(highestLevel, count);
            }
            if (!BeginTargetLoad())
            {
                Destroy(gameObject);
                yield break;
            }

            while (homeLoad.progress < .9f || Time.realtimeSinceStartup - visibleSince < minimumVisibleSeconds)
            {
                AdvanceProgress(Mathf.Clamp01(homeLoad.progress / .9f) * .95f);
                yield return null;
            }

            // Activation never waits for the smoothed bar, avoiding the .9 plateau deadlock.
            homeLoad.allowSceneActivation = true;
            while (!homeLoad.isDone)
            {
                AdvanceProgress(.95f);
                yield return null;
            }

            Scene home = SceneManager.GetSceneByName(targetSceneName);
            if (!home.IsValid() || !home.isLoaded)
            {
                Debug.LogError($"[CarJam][Loading] Scene '{targetSceneName}' did not finish loading.", this);
                Destroy(gameObject);
                yield break;
            }

            // Keep the overlay through at least one complete destination frame, including Start.
            int activationFrame = Time.frameCount;
            do { yield return null; } while (Time.frameCount <= activationFrame + 1);
            while (Progress < 1f)
            {
                AdvanceProgress(1f);
                yield return null;
            }
            SetProgress(1f);
            yield return null;

            float elapsed = 0f;
            while (elapsed < fadeSeconds && canvasGroup != null)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeSeconds));
                yield return null;
            }
            Destroy(gameObject);
        }

        private bool BeginTargetLoad()
        {
            if (string.IsNullOrWhiteSpace(targetSceneName) || !Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                Debug.LogError($"[CarJam][Loading] Destination scene '{targetSceneName}' is unavailable in Build Settings.", this);
                return false;
            }

            try
            {
                homeLoad = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Single);
                if (homeLoad != null)
                {
                    homeLoad.allowSceneActivation = false;
                    return true;
                }
            }
            catch (Exception exception)
            {
                Debug.LogError($"[CarJam][Loading] Could not load '{targetSceneName}': {exception.Message}", this);
                return false;
            }

            Debug.LogError($"[CarJam][Loading] No load operation was created for '{targetSceneName}'.", this);
            return false;
        }

        private void AdvanceProgress(float target)
        {
            float next = Mathf.MoveTowards(Progress, Mathf.Clamp01(target), Mathf.Max(.01f, progressSpeed) * Mathf.Min(Time.unscaledDeltaTime, .1f));
            SetProgress(next);
        }

        private void SetProgress(float value)
        {
            Progress = Mathf.Max(Progress, Mathf.Clamp01(value));
            if (loadingBar != null) loadingBar.SetProgress(Progress);
        }

        private void OnDestroy()
        {
            // Async scene operations cannot be cancelled; never leave activation blocked.
            if (homeLoad != null && !homeLoad.isDone) homeLoad.allowSceneActivation = true;
            if (current == this) current = null;
        }
    }
}

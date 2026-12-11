using UnityEngine;

namespace CarJam
{
    public static class LevelProgress
    {
        public const string HighestUnlockedLevelKey = "CarJam.Progress.HighestUnlockedLevel";

        private static int activeGameplayLevelIndex = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetRuntimeState()
        {
            activeGameplayLevelIndex = -1;
        }

        public static int GetHighestUnlockedLevelNumber(int availableLevelCount)
        {
            if (availableLevelCount <= 0)
            {
                return 1;
            }

            int storedLevel = PlayerPrefs.GetInt(HighestUnlockedLevelKey, 1);
            int normalizedLevel = Mathf.Clamp(storedLevel, 1, availableLevelCount);
            if (storedLevel != normalizedLevel)
            {
                PlayerPrefs.SetInt(HighestUnlockedLevelKey, normalizedLevel);
                PlayerPrefs.Save();
            }

            return normalizedLevel;
        }

        public static void BeginGameplayAtLevelNumber(
            int levelNumber,
            int availableLevelCount)
        {
            if (availableLevelCount <= 0)
            {
                activeGameplayLevelIndex = -1;
                return;
            }

            activeGameplayLevelIndex = Mathf.Clamp(
                levelNumber - 1,
                0,
                availableLevelCount - 1);
        }

        public static int ResolveGameplayLevelIndex(
            int inspectorLevelIndex,
            int availableLevelCount)
        {
            if (availableLevelCount <= 0)
            {
                return 0;
            }

            int requestedLevelIndex = activeGameplayLevelIndex >= 0
                ? activeGameplayLevelIndex
                : inspectorLevelIndex;
            return Mathf.Clamp(requestedLevelIndex, 0, availableLevelCount - 1);
        }

        public static void SetActiveGameplayLevel(
            int levelIndex,
            int availableLevelCount)
        {
            if (availableLevelCount <= 0)
            {
                activeGameplayLevelIndex = -1;
                return;
            }

            activeGameplayLevelIndex = Mathf.Clamp(
                levelIndex,
                0,
                availableLevelCount - 1);
        }

        public static void RecordWin(
            int completedLevelIndex,
            int availableLevelCount,
            bool hasPlayableNextLevel)
        {
            if (availableLevelCount <= 0 ||
                completedLevelIndex < 0 ||
                completedLevelIndex >= availableLevelCount)
            {
                return;
            }

            int completedLevelNumber = completedLevelIndex + 1;
            int unlockCandidate = hasPlayableNextLevel
                ? completedLevelNumber + 1
                : completedLevelNumber;
            unlockCandidate = Mathf.Clamp(unlockCandidate, 1, availableLevelCount);

            int storedLevel = GetHighestUnlockedLevelNumber(availableLevelCount);
            int newHighestLevel = Mathf.Max(storedLevel, unlockCandidate);
            if (newHighestLevel == storedLevel)
            {
                return;
            }

            PlayerPrefs.SetInt(HighestUnlockedLevelKey, newHighestLevel);
            PlayerPrefs.Save();
        }

        public static void ResetProgress()
        {
            PlayerPrefs.SetInt(HighestUnlockedLevelKey, 1);
            TutorialProgress.ResetLevelOne();
            BoosterInventory.ResetProgress();
            BoosterIntroPopup.ResetSeen();
            LivesInventory.ResetProgress();
            GoldInventory.ResetProgress();
            GarageInventory.ResetProgress();
            PlayerPrefs.Save();
            activeGameplayLevelIndex = -1;
        }

        public static void EndGameplaySession()
        {
            activeGameplayLevelIndex = -1;
        }
    }
}

using UnityEngine;

namespace CarJam
{
    /// <summary>Player-owned stock. Level JSON never grants or restores boosters.</summary>
    public static class BoosterInventory
    {
        public const int BigRoadUnlockLevel = 4;
        public const int BigRoadStarterCount = 3;
        public const string BigRoadCountKey = "CarJam.Boosters.BigRoad.Count";
        public const string BigRoadGrantedKey = "CarJam.Boosters.BigRoad.StarterGranted";
        public const int ShowLineUnlockLevel = 9;
        public const int ShowLineStarterCount = 3;
        public const string ShowLineCountKey = "CarJam.Boosters.ShowLine.Count";
        public const string ShowLineGrantedKey = "CarJam.Boosters.ShowLine.StarterGranted";

        public static bool IsBigRoadUnlocked => PlayerPrefs.GetInt(BigRoadGrantedKey, 0) == 1;
        public static int BigRoadCount => Mathf.Max(0, PlayerPrefs.GetInt(BigRoadCountKey, 0));
        public static bool IsShowLineUnlocked => PlayerPrefs.GetInt(ShowLineGrantedKey, 0) == 1;
        public static int ShowLineCount => Mathf.Max(0, PlayerPrefs.GetInt(ShowLineCountKey, 0));

        public static void EnsureUnlocked(int currentLevelNumber)
        {
            int highest = PlayerPrefs.GetInt(LevelProgress.HighestUnlockedLevelKey, 1);
            int reached = Mathf.Max(currentLevelNumber, highest);
            bool changed = false;
            if (reached >= BigRoadUnlockLevel && !IsBigRoadUnlocked)
            {
                PlayerPrefs.SetInt(BigRoadCountKey, BigRoadStarterCount);
                PlayerPrefs.SetInt(BigRoadGrantedKey, 1);
                changed = true;
            }
            if (reached >= ShowLineUnlockLevel && !IsShowLineUnlocked)
            {
                PlayerPrefs.SetInt(ShowLineCountKey, ShowLineStarterCount);
                PlayerPrefs.SetInt(ShowLineGrantedKey, 1);
                changed = true;
            }
            if (changed) PlayerPrefs.Save();
        }

        internal static bool TrySpendBigRoad()
        {
            if (!IsBigRoadUnlocked || BigRoadCount <= 0) return false;
            PlayerPrefs.SetInt(BigRoadCountKey, BigRoadCount - 1);
            PlayerPrefs.Save();
            return true;
        }

        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(BigRoadCountKey);
            PlayerPrefs.DeleteKey(BigRoadGrantedKey);
            PlayerPrefs.DeleteKey(ShowLineCountKey);
            PlayerPrefs.DeleteKey(ShowLineGrantedKey);
        }

        internal static bool TrySpendShowLine()
        {
            if (!IsShowLineUnlocked || ShowLineCount <= 0) return false;
            PlayerPrefs.SetInt(ShowLineCountKey, ShowLineCount - 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}

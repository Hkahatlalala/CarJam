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

        // Booster 2 (middle slot): stops the level clock for FreezeTimeSeconds. Unlocks on level 7 (LevelsV2 plan).
        public const int FreezeTimeUnlockLevel = 7;
        public const int FreezeTimeStarterCount = 3;
        public const float FreezeTimeSeconds = 8f;
        public const string FreezeTimeCountKey = "CarJam.Boosters.FreezeTime.Count";
        public const string FreezeTimeGrantedKey = "CarJam.Boosters.FreezeTime.StarterGranted";

        public static bool IsBigRoadUnlocked => PlayerPrefs.GetInt(BigRoadGrantedKey, 0) == 1;
        public static int BigRoadCount => Mathf.Max(0, PlayerPrefs.GetInt(BigRoadCountKey, 0));
        public static bool IsShowLineUnlocked => PlayerPrefs.GetInt(ShowLineGrantedKey, 0) == 1;
        public static int ShowLineCount => Mathf.Max(0, PlayerPrefs.GetInt(ShowLineCountKey, 0));
        public static bool IsFreezeTimeUnlocked => PlayerPrefs.GetInt(FreezeTimeGrantedKey, 0) == 1;
        public static int FreezeTimeCount => Mathf.Max(0, PlayerPrefs.GetInt(FreezeTimeCountKey, 0));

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
            if (reached >= FreezeTimeUnlockLevel && !IsFreezeTimeUnlocked)
            {
                PlayerPrefs.SetInt(FreezeTimeCountKey, FreezeTimeStarterCount);
                PlayerPrefs.SetInt(FreezeTimeGrantedKey, 1);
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

        /// <summary>Adds stock bought or claimed in the Shop. It also counts as unlocking the booster.</summary>
        public static void Grant(int bigRoad, int showLine) => Grant(bigRoad, showLine, 0);

        public static void Grant(int bigRoad, int showLine, int freezeTime)
        {
            if (freezeTime > 0) { PlayerPrefs.SetInt(FreezeTimeCountKey, FreezeTimeCount + freezeTime); PlayerPrefs.SetInt(FreezeTimeGrantedKey, 1); }
            if (bigRoad > 0) { PlayerPrefs.SetInt(BigRoadCountKey, BigRoadCount + bigRoad); PlayerPrefs.SetInt(BigRoadGrantedKey, 1); }
            if (showLine > 0) { PlayerPrefs.SetInt(ShowLineCountKey, ShowLineCount + showLine); PlayerPrefs.SetInt(ShowLineGrantedKey, 1); }
            PlayerPrefs.Save();
        }

        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(BigRoadCountKey);
            PlayerPrefs.DeleteKey(BigRoadGrantedKey);
            PlayerPrefs.DeleteKey(ShowLineCountKey);
            PlayerPrefs.DeleteKey(ShowLineGrantedKey);
            PlayerPrefs.DeleteKey(FreezeTimeCountKey);
            PlayerPrefs.DeleteKey(FreezeTimeGrantedKey);
        }

        internal static bool TrySpendFreezeTime()
        {
            if (!IsFreezeTimeUnlocked || FreezeTimeCount <= 0) return false;
            PlayerPrefs.SetInt(FreezeTimeCountKey, FreezeTimeCount - 1);
            PlayerPrefs.Save();
            return true;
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

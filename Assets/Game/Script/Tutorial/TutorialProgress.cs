using UnityEngine;

namespace CarJam
{
    public static class TutorialProgress
    {
        public const string LevelOneCompletedKey = "CarJam.Tutorial.Level1.Completed";
        public static bool IsCompleted => PlayerPrefs.GetInt(LevelOneCompletedKey, 0) == 1;

        public static void MarkCompleted()
        {
            PlayerPrefs.SetInt(LevelOneCompletedKey, 1);
            PlayerPrefs.Save();
        }

        public static void ResetLevelOne()
        {
            PlayerPrefs.DeleteKey(LevelOneCompletedKey);
        }
    }
}

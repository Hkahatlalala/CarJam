using UnityEngine;

namespace CarJam
{
    /// <summary>Short, optional button feedback; preference is shared across the game UI.</summary>
    public static class HapticFeedback
    {
        private const string EnabledKey = "CarJam.Settings.VibrationEnabled";
        private const float MinimumInterval = .09f;
        private static float lastPulseTime = -1f;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(EnabledKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeCache() => lastPulseTime = -1f;

        public static void Pulse()
        {
            if (!Enabled || Time.realtimeSinceStartup - lastPulseTime < MinimumInterval) return;
            lastPulseTime = Time.realtimeSinceStartup;
#if UNITY_ANDROID && !UNITY_EDITOR
            PulseAndroid();
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void PulseAndroid()
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity?.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        if (version.GetStatic<int>("SDK_INT") >= 26)
                        {
                            using (var vibrationEffect = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var effect = vibrationEffect.CallStatic<AndroidJavaObject>("createOneShot", 25L, -1))
                                vibrator.Call("vibrate", effect);
                        }
                        else vibrator.Call("vibrate", 25L);
                    }
                }
            }
            catch (AndroidJavaException)
            {
                // Devices without the service/permission should still accept the UI tap normally.
            }
        }
#endif
    }
}

using System;
using System.Globalization;
using UnityEngine;

namespace CarJam
{
    /// <summary>Five hearts, real-time recovery, timed rewards and a separate session cheat override.</summary>
    public static class LivesInventory
    {
        public const int Maximum = 5;
        public const int RecoverySeconds = 15 * 60;
        public const string CountKey = "CarJam.Lives.Count";
        public const string RecoveryKey = "CarJam.Lives.NextRecoveryUtc";
        public const string InfiniteKey = "CarJam.Lives.Infinite";
        public const string TimedInfiniteKey = "CarJam.Lives.TimedInfiniteUntilUtc";
        private static bool loaded, infinite;
        private static int count;
        private static long nextRecovery, timedInfiniteUntil, lastRefresh = -1;
        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public static int Count { get { Refresh(); return count; } }
        /// <summary>Effective immunity used by gameplay. UI can distinguish its two sources below.</summary>
        public static bool Infinite { get { Refresh(); return infinite || timedInfiniteUntil > Now; } }
        public static bool CheatInfinite { get { Refresh(); return infinite; } }
        public static bool TimedInfinite { get { Refresh(); return timedInfiniteUntil > Now; } }
        public static long TimedInfiniteExpiryUtc { get { Refresh(); return timedInfiniteUntil; } }
        public static int SecondsUntilTimedInfiniteExpires
        {
            get { Refresh(); return (int)Math.Max(0, Math.Min(int.MaxValue, timedInfiniteUntil - Now)); }
        }
        public static string TimedInfiniteClock
        {
            get { int seconds = SecondsUntilTimedInfiniteExpires; return $"{seconds / 60:00}:{seconds % 60:00}"; }
        }
        public static bool CanPlay => Infinite || Count > 0;
        public static int SecondsUntilNextHeart
        {
            get { Refresh(); return count >= Maximum ? 0 : (int)Math.Max(0, Math.Min(RecoverySeconds, nextRecovery - Now)); }
        }
        public static string RecoveryClock
        {
            get { int seconds = SecondsUntilNextHeart; return $"{seconds / 60:00}:{seconds % 60:00}"; }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetRuntimeCache() { loaded = false; lastRefresh = -1; }
        public static void Refresh()
        {
            long now = Now;
            if (!loaded)
            {
                count = Mathf.Clamp(PlayerPrefs.GetInt(CountKey, Maximum), 0, Maximum);
                infinite = PlayerPrefs.GetInt(InfiniteKey, 0) == 1;
                long.TryParse(PlayerPrefs.GetString(RecoveryKey, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out nextRecovery);
                long.TryParse(PlayerPrefs.GetString(TimedInfiniteKey, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out timedInfiniteUntil);
                timedInfiniteUntil = Math.Max(0, Math.Min(DateTimeOffset.MaxValue.ToUnixTimeSeconds(), timedInfiniteUntil));
                loaded = true; lastRefresh = -1;
            }
            if (lastRefresh == now) return;
            lastRefresh = now;
            int before = count; long previous = nextRecovery, previousTimedInfinite = timedInfiniteUntil;
            if (timedInfiniteUntil <= now) timedInfiniteUntil = 0;
            if (count >= Maximum) nextRecovery = 0;
            else
            {
                if (nextRecovery <= 0 || nextRecovery > now + RecoverySeconds) nextRecovery = now + RecoverySeconds;
                if (now >= nextRecovery)
                {
                    int due = (int)Math.Min(Maximum - count, 1 + (now - nextRecovery) / RecoverySeconds);
                    count += due;
                    nextRecovery = count >= Maximum ? 0 : nextRecovery + (long)due * RecoverySeconds;
                }
            }
            if (count != before || nextRecovery != previous || timedInfiniteUntil != previousTimedInfinite) Save();
        }
        public static void RecordLoss()
        {
            Refresh();
            if (infinite || timedInfiniteUntil > Now || count <= 0) return;
            count--;
            if (nextRecovery <= 0) nextRecovery = Now + RecoverySeconds;
            Save();
        }
        /// <summary>Cheat override only; turning it off does not cancel a timed reward.</summary>
        internal static void SetInfinite(bool enabled) { Refresh(); infinite = enabled; Save(); }
        /// <summary>Add reward time, retaining any time already remaining. Normal hearts keep recovering.</summary>
        public static void GrantTimedInfinite(int durationSeconds)
        {
            if (durationSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Duration must be positive.");
            Refresh();
            timedInfiniteUntil = Math.Min(DateTimeOffset.MaxValue.ToUnixTimeSeconds(), Math.Max(Now, timedInfiniteUntil) + durationSeconds);
            Save();
        }
        /// <summary>Refill hearts from a Shop pack, never above the normal maximum.</summary>
        public static void AddHearts(int amount)
        {
            if (amount <= 0) return;
            Refresh();
            count = Math.Min(Maximum, count + amount);
            if (count >= Maximum) nextRecovery = 0;
            Save();
        }
        /// <summary>Remove a timed reward without changing stored hearts or the cheat override.</summary>
        public static void ClearTimedInfinite() { Refresh(); timedInfiniteUntil = 0; Save(); }
        public static void ResetProgress()
        {
            loaded = true; count = Maximum; infinite = false; nextRecovery = timedInfiniteUntil = 0; lastRefresh = -1; Save();
        }
        private static void Save()
        {
            PlayerPrefs.SetInt(CountKey, count);
            PlayerPrefs.SetString(RecoveryKey, nextRecovery.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.SetInt(InfiniteKey, infinite ? 1 : 0);
            PlayerPrefs.SetString(TimedInfiniteKey, timedInfiniteUntil.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }
    }
}

using System;
using UnityEngine;

namespace CarJam
{
    public static class GoldInventory
    {
        public const int InitialBalance = 800;
        public const int MaximumWinReward = 60;
        public const string SaveKey = "CarJam.Gold.Wallet.v1";
        [Serializable] private sealed class Wallet { public int balance = InitialBalance; public string receipt = ""; }
        private static Wallet wallet;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearCache() => wallet = null;

        public static int Count { get { EnsureLoaded(); return wallet.balance; } }
        private static void EnsureLoaded()
        {
            if (wallet != null) return;
            try { wallet = JsonUtility.FromJson<Wallet>(PlayerPrefs.GetString(SaveKey, "")); }
            catch (ArgumentException) { wallet = null; }
            if (wallet == null) { wallet = new Wallet(); Save(); }
            wallet.balance = Mathf.Max(0, wallet.balance);
        }
        // Balance and receipt share one saved record. Reopening a win popup or
        // double-tapping Continue cannot collect the same attempt twice.
        public static int RewardFor(string difficulty) => difficulty == "very hard" ? 60 : difficulty == "hard" ? 40 : 20;
        public static bool GrantWin(string receipt, string difficulty)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(receipt) || wallet.receipt == receipt) return false;
            wallet.balance = (int)Math.Min(int.MaxValue, (long)wallet.balance + RewardFor(difficulty));
            wallet.receipt = receipt;
            Save();
            return true;
        }
        public static void Add(int amount)
        {
            EnsureLoaded();
            if (amount <= 0) return;
            wallet.balance = (int)Math.Min(int.MaxValue, (long)wallet.balance + amount);
            Save();
        }
        public static bool TrySpend(int amount)
        {
            EnsureLoaded();
            if (amount < 0 || wallet.balance < amount) return false;
            wallet.balance -= amount;
            Save();
            return true;
        }
        public static void ResetProgress() { wallet = new Wallet(); Save(); }
        private static void Save() { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(wallet)); PlayerPrefs.Save(); }
    }
}

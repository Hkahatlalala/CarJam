using UnityEngine;

namespace CarJam
{
    /// <summary>
    /// Offline car collection for the Garage tab. Cars reuse the nine profile
    /// avatars; equipping a car also makes it the player's avatar.
    /// </summary>
    public static class GarageInventory
    {
        public const int Count = 9;
        private const string OwnedKey = "CarJam.Garage.Owned.v1";
        private static readonly string[] names = { "Blue Classic", "Red Racer", "Sunny Cab", "Green Eco", "Purple Van", "Pickup", "Rally GT", "City Taxi", "Pink Mini" };
        private static readonly int[] prices = { 0, 500, 0, 0, 1000, 1500, 2000, 3000, 4000 };
        private static readonly int[] unlockLevels = { 0, 0, 0, 0, 0, 0, 20, 30, 40 };

        public static string Name(int car) => names[Mathf.Clamp(car, 0, Count - 1)];
        public static int Price(int car) => prices[Mathf.Clamp(car, 0, Count - 1)];
        public static int UnlockLevel(int car) => unlockLevels[Mathf.Clamp(car, 0, Count - 1)];
        public static int Equipped => LocalPlayerProfile.Avatar;

        /// <summary>Bumped whenever ownership changes, so an open Garage page knows to redraw.</summary>
        public static int Version { get; private set; }

        private static int OwnedMask
        {
            get
            {
                // Starter cars (0, 2, 3) and whatever avatar the profile already uses are always owned.
                int mask = PlayerPrefs.GetInt(OwnedKey, 0) | 0b1101;
                return mask | (1 << Equipped);
            }
        }

        public static bool IsOwned(int car) => car >= 0 && car < Count && (OwnedMask & (1 << car)) != 0;
        public static bool IsLocked(int car, int highestLevel) => !IsOwned(car) && highestLevel < UnlockLevel(car);

        public static bool TryBuy(int car, int highestLevel)
        {
            if (car < 0 || car >= Count || IsOwned(car) || IsLocked(car, highestLevel)) return false;
            if (!GoldInventory.TrySpend(Price(car))) return false;
            PlayerPrefs.SetInt(OwnedKey, OwnedMask | (1 << car));
            PlayerPrefs.Save();
            Version++;
            return true;
        }

        public static bool Equip(int car)
        {
            if (!IsOwned(car)) return false;
            return LocalPlayerProfile.Save(LocalPlayerProfile.Name, car);
        }

        /// <summary>
        /// Back to the starter cars only. The equipped car is the profile avatar and always counts as owned,
        /// so it goes back to the first starter car too.
        /// </summary>
        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(OwnedKey);
            LocalPlayerProfile.Save(LocalPlayerProfile.Name, 0);
            PlayerPrefs.Save();
            Version++;
        }
    }
}

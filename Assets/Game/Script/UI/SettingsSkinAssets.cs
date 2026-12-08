using UnityEngine;

namespace CarJam
{
    /// <summary>Whole supplied Settings sprites, kept independently from the Home skin.</summary>
    public sealed class SettingsSkinAssets : ScriptableObject
    {
        public Sprite[] icons;
        public Sprite[] offStates;
        public Sprite[] controls;
    }
}

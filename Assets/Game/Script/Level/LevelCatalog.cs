using System.Collections.Generic;
using UnityEngine;

namespace CarJam
{
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "CarJam/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] private List<TextAsset> levels = new List<TextAsset>();

        public int Count => levels != null ? levels.Count : 0;
        public IReadOnlyList<TextAsset> Levels => levels;

        public TextAsset GetLevel(int index)
        {
            if (levels == null || index < 0 || index >= levels.Count)
            {
                return null;
            }

            return levels[index];
        }
    }
}

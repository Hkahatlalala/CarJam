#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using CarJam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CarJamEditor
{
    /// <summary>
    /// Chọn bộ level mà game dùng: bộ 1 (Levels/, LevelCatalog.asset) hoặc bộ 2 (LevelsV2/, LevelCatalogV2.asset).
    /// Đổi mọi ô LevelCatalog trong các scene build sang catalog được chọn, rồi reset level đã mở về 1.
    /// </summary>
    public static class CarJamLevelSetSwitch
    {
        public const string CatalogV1Path = "Assets/Game/Data/LevelCatalog.asset";
        public const string CatalogV2Path = "Assets/Game/Data/LevelCatalogV2.asset";
        private const string MenuV1 = "CarJam/Levels/Dùng bộ 1 (20 màn cũ)";
        private const string MenuV2 = "CarJam/Levels/Dùng bộ 2 (LevelsV2, 50 màn)";
        private const string ProbeScene = "Assets/Game/Scenes/MainGame.unity";

        [MenuItem(MenuV1, false, 10)]
        public static void UseSet1() => Switch(CatalogV1Path);

        [MenuItem(MenuV2, false, 11)]
        public static void UseSet2() => Switch(CatalogV2Path);

        [MenuItem(MenuV1, true)]
        private static bool ValidateSet1() { Menu.SetChecked(MenuV1, ActiveCatalogPath() == CatalogV1Path); return !EditorApplication.isPlaying; }

        [MenuItem(MenuV2, true)]
        private static bool ValidateSet2() { Menu.SetChecked(MenuV2, ActiveCatalogPath() == CatalogV2Path); return !EditorApplication.isPlaying; }

        /// <summary>Catalog mà scene MainGame đang dùng (đọc thẳng file scene, không cần mở scene).</summary>
        public static string ActiveCatalogPath()
        {
            string full = Path.GetFullPath(ProbeScene);
            if (!File.Exists(full)) return CatalogV1Path;
            string v1 = AssetDatabase.AssetPathToGUID(CatalogV1Path);
            string v2 = AssetDatabase.AssetPathToGUID(CatalogV2Path);
            foreach (Match m in Regex.Matches(File.ReadAllText(full), @"guid: ([0-9a-f]{32}), type: 2"))
            {
                string g = m.Groups[1].Value;
                if (g == v2) return CatalogV2Path;
                if (g == v1) return CatalogV1Path;
            }
            return CatalogV1Path;
        }

        /// <summary>True for an empty field whose declared type is LevelCatalog (repairs fields an older version emptied).</summary>
        private static bool IsLevelCatalogField(SerializedProperty property)
        {
            string type = property.type; // "PPtr<$LevelCatalog>"
            return type != null && type.Contains("LevelCatalog");
        }

        private static void Switch(string catalogPath)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(catalogPath);
            if (catalog == null)
            {
                EditorUtility.DisplayDialog("CarJam", "Không tìm thấy " + catalogPath, "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            var log = new List<string>();
            try
            {
                foreach (string path in CarJamSubmissionBuild.Scenes)
                {
                    Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    // OpenScene(Single) unloads unused assets, which destroys a catalog loaded before it:
                    // assigning that dead object writes {fileID: 0} into the scene. Load it again for each scene.
                    catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(catalogPath);
                    if (catalog == null) throw new System.InvalidOperationException("Không tải được " + catalogPath);
                    int changed = 0;
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                        {
                            if (mb == null) continue;
                            var so = new SerializedObject(mb);
                            SerializedProperty it = so.GetIterator();
                            bool dirty = false;
                            while (it.Next(true))
                            {
                                if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                                bool emptyCatalogField = it.objectReferenceValue == null && IsLevelCatalogField(it);
                                if (!emptyCatalogField && (!(it.objectReferenceValue is LevelCatalog current) || current == catalog)) continue;
                                it.objectReferenceValue = catalog;
                                dirty = true;
                                changed++;
                                log.Add($"{Path.GetFileNameWithoutExtension(path)}: {mb.GetType().Name}.{it.name}");
                            }
                            if (dirty) so.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                    if (changed > 0)
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                }
            }
            finally
            {
                if (previous != null && previous.Length > 0 && System.Array.TrueForAll(previous, s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(previous);
            }

            // Level đã mở của bộ cũ không còn đúng với bộ mới: đưa về level 1 (giữ vàng, booster, garage).
            PlayerPrefs.SetInt(LevelProgress.HighestUnlockedLevelKey, 1);
            PlayerPrefs.Save();
            AssetDatabase.SaveAssets();

            string summary = $"Đang dùng {Path.GetFileNameWithoutExtension(catalogPath)} ({catalog.Count} màn). Đã đổi {log.Count} ô, level đã mở reset về 1.";
            Debug.Log("[CarJam] " + summary + (log.Count > 0 ? "\n" + string.Join("\n", log) : ""), catalog);
            EditorUtility.DisplayDialog("CarJam", summary, "OK");
        }
    }
}
#endif

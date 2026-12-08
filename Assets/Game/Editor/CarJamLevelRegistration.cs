using System;
using System.Collections.Generic;
using System.IO;
using CarJam;
using UnityEditor;
using UnityEngine;

namespace CarJamEditor
{
    public static class CarJamLevelRegistration
    {
        private const string MenuPath = "Assets/CarJam/Register Level JSON";
        private const string CatalogPath = "Assets/Game/Data/LevelCatalog.asset";

        [MenuItem(MenuPath, true)]
        private static bool CanRegister()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode && Selection.activeObject is TextAsset;
        }

        [MenuItem(MenuPath)]
        private static void RegisterSelected()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            try
            {
                if (catalog == null) throw new InvalidOperationException("Không tìm thấy LevelCatalog của CarJam.");
                TextAsset[] selected = Selection.GetFiltered<TextAsset>(SelectionMode.Assets);
                TextAsset[] updated = BuildCatalogUpdate(catalog, selected, out string summary);
                if (summary.Length == 0)
                {
                    EditorUtility.DisplayDialog("CarJam", "Các level đã nằm đúng vị trí trong catalog.", "OK");
                    return;
                }

                if (!EditorUtility.DisplayDialog("Đăng ký level vào CarJam", summary, "Đăng ký", "Hủy")) return;
                var serialized = new SerializedObject(catalog);
                SerializedProperty levels = serialized.FindProperty("levels");
                levels.arraySize = updated.Length;
                for (int i = 0; i < updated.Length; i++)
                    levels.GetArrayElementAtIndex(i).objectReferenceValue = updated[i];
                serialized.ApplyModifiedProperties();
                AssetDatabase.SaveAssetIfDirty(catalog);
                Debug.Log("[CarJam] LevelCatalog đã cập nhật.\n" + summary, catalog);
            }
            catch (InvalidOperationException exception)
            {
                EditorUtility.DisplayDialog("Chưa đăng ký level", exception.Message, "OK");
            }
        }

        internal static TextAsset[] BuildCatalogUpdate(LevelCatalog catalog, TextAsset[] selected, out string summary)
        {
            if (selected.Length == 0) throw new InvalidOperationException("Chọn file JSON trong cửa sổ Project.");

            var selectedByLevel = new SortedDictionary<int, TextAsset>();
            foreach (TextAsset asset in selected)
            {
                string path = AssetDatabase.GetAssetPath(asset);
                if (!path.StartsWith("Assets/", StringComparison.Ordinal) ||
                    !string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"Hãy chọn file .json trong Assets: {asset.name}.");
                if (!LevelLoader.TryParseLevelJson(asset.text, out LevelData level, out string error))
                    throw new InvalidOperationException($"{asset.name}: {error}");
                if (selectedByLevel.ContainsKey(level.level))
                    throw new InvalidOperationException($"Đã chọn nhiều file cùng số level {level.level}.");
                selectedByLevel.Add(level.level, asset);
            }

            var updated = new List<TextAsset>();
            for (int i = 0; i < catalog.Count; i++) updated.Add(catalog.GetLevel(i));
            var changes = new List<string>();
            foreach (var entry in selectedByLevel)
            {
                int index = entry.Key - 1;
                TextAsset asset = entry.Value;
                if (index > updated.Count)
                    throw new InvalidOperationException($"Còn thiếu level {updated.Count + 1} trước level {entry.Key}.");

                int existingIndex = updated.IndexOf(asset);
                if (existingIndex >= 0 && existingIndex != index)
                    throw new InvalidOperationException($"{asset.name} đang ở vị trí level {existingIndex + 1} trong catalog. Đưa số level về đúng vị trí hoặc chọn asset khác.");

                if (index == updated.Count)
                {
                    updated.Add(asset);
                    changes.Add($"Thêm level {entry.Key}: {asset.name}");
                }
                else if (updated[index] != asset)
                {
                    updated[index] = asset;
                    changes.Add($"Đổi file ở level {entry.Key}: {asset.name}");
                }
            }

            summary = string.Join("\n", changes);
            if (summary.Length > 0 && selectedByLevel.ContainsKey(1))
                summary += "\n\nTutorial màn 1 chỉ hoạt động khi ô hướng dẫn khớp cấu hình của game.";
            return updated.ToArray();
        }
    }
}

#if UNITY_EDITOR
using System;
using CarJam;
using UnityEditor;
using UnityEngine;
namespace CarJamEditor
{
    public static class CarJamReferenceLevelSetup
    {
        [MenuItem("CarJam/Register Compatible Reference Levels")]
        public static void Apply()
        {
            LevelCatalog catalog=AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/LevelCatalog.asset");
            if(catalog==null||catalog.Count<5)throw new InvalidOperationException("Existing campaign catalog is required.");
            for(int i=0;i<Math.Min(catalog.Count,15);i++)
                if(catalog.GetLevel(i)==null||catalog.GetLevel(i).name!=$"Level_{i+1:000}")
                    throw new InvalidOperationException("Existing level order has changed; inspect the catalog first.");
            var data=new SerializedObject(catalog);var levels=data.FindProperty("levels");
            int existingCount=levels.arraySize;
            if(levels.arraySize<15)levels.arraySize=15;
            for(int i=5;i<15;i++)
            {
                TextAsset level=AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Game/Data/Levels/Level_{i+1:000}.json");
                if(level==null)throw new InvalidOperationException("Converted reference level is missing.");
                var slot=levels.GetArrayElementAtIndex(i);
                if(i<existingCount&&slot.objectReferenceValue!=null&&slot.objectReferenceValue!=level)
                    throw new InvalidOperationException("Catalog slot is already assigned to different content.");
                slot.objectReferenceValue=level;
            }
            data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][Levels] Registered compatible reference levels through Level15, preserving the existing campaign.");
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace CarJamEditor
{
    public static class CarJamGoalRulesSetup
    {
        [MenuItem("CarJam/Apply Colored and Shared Home Rules")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            CarJamReferenceLevelSetup.Apply();
            var scene=EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            var controls=UnityEngine.Object.FindFirstObjectByType<GameplayControlsView>();
            var canvas=UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var label=canvas.transform.Find("SafeArea/GameplayHUD/Header/Brand").GetComponent<TMP_Text>();
            label.text="SHARED HOME";label.fontSize=26;label.characterSpacing=1;
            var data=new SerializedObject(controls);data.FindProperty("goalRuleLabel").objectReferenceValue=label;data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][Goals] Goal rule HUD bound; colored8-10 and GDD shared11-12 registered.");
        }
    }
}
#endif

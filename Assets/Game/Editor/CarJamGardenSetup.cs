#if UNITY_EDITOR
using System;
using CarJam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace CarJamEditor
{
    public static class CarJamGardenSetup
    {
        [MenuItem("CarJam/Use Board Only Layout")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before changing board layout.");
            var scene=EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            // Remove the garden component itself: it must not generate hidden meshes at runtime.
            foreach(var garden in UnityEngine.Object.FindObjectsByType<BoardEnvironment>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(garden.gameObject.name=="BoardGarden"&&garden.GetComponents<Component>().Length==2)
                    UnityEngine.Object.DestroyImmediate(garden.gameObject);
                else UnityEngine.Object.DestroyImmediate(garden);
            }
            var fit=UnityEngine.Object.FindFirstObjectByType<BoardCameraAutoFit>();
            if(fit==null)throw new InvalidOperationException("MainGame camera fit is missing.");
            var data=new SerializedObject(fit);
            data.FindProperty("paddingInCells").floatValue=.03f;
            data.ApplyModifiedPropertiesWithoutUndo();
            var camera=fit.GetComponent<Camera>();camera.orthographic=true;
            camera.transform.rotation=Quaternion.Euler(42,0,0);
            foreach(var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if(renderer.name=="Ground")renderer.enabled=false;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][BoardFocus] Garden removed; board-only framing with0.03-cell margin and96% horizontal safe viewport.");
        }
    }
}
#endif

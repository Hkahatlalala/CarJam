#if UNITY_EDITOR
using System;
using CarJam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace CarJamEditor
{
    public static class CarJamMechanicFeedbackSetup
    {
        public static void BindEvents(FeedbackAudio feedback)
        {
            string[] names=Enum.GetNames(typeof(FeedbackCue));
            var data=new SerializedObject(feedback);var events=data.FindProperty("events");events.arraySize=names.Length;
            for(int i=0;i<names.Length;i++)
            {
                string path=FeedbackAudio.EventPath((FeedbackCue)i);
                var editorEvent=FMODUnity.EventManager.EventFromPath(path);
                if(editorEvent==null)throw new InvalidOperationException("Studio bank event missing: "+path);
                var reference=new FMODUnity.EventReference{Path=path,Guid=editorEvent.Guid};
                if(reference.Guid.IsNull)throw new InvalidOperationException("Missing Studio event in built banks: "+path);
                events.GetArrayElementAtIndex(i).boxedValue=reference;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        [MenuItem("CarJam/Audio/Apply Mechanic SFX And VFX")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play first.");
            FMODUnity.EventManager.RefreshBanks();
            var shader=Shader.Find("CarJam/Mechanic Feedback");if(shader==null||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Feedback shader missing or invalid.");
            const string materialPath="Assets/Game/Art/Materials/MechanicFeedback.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,materialPath);}
            foreach(string sceneName in new[]{"HomeScreen","MainGame"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/Game/Scenes/"+sceneName+".unity");
                var manager=UnityEngine.Object.FindFirstObjectByType<FMODAudioManager>();
                var feedback=manager.GetComponent<FeedbackAudio>()??manager.gameObject.AddComponent<FeedbackAudio>();
                BindEvents(feedback);
                if(sceneName=="MainGame")
                {
                    var game=UnityEngine.Object.FindFirstObjectByType<GameManager>();var vfx=game.GetComponent<MechanicFeedbackVfx>()??game.gameObject.AddComponent<MechanicFeedbackVfx>();
                    var fx=new SerializedObject(vfx);fx.FindProperty("effectMaterial").objectReferenceValue=material;fx.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            var car=PrefabUtility.LoadPrefabContents("Assets/Game/Art/Prefabs/Car.prefab");
            try{if(car.GetComponent<CarDriveAudio>()==null)car.AddComponent<CarDriveAudio>();PrefabUtility.SaveAsPrefabAsset(car,"Assets/Game/Art/Prefabs/Car.prefab");}
            finally{PrefabUtility.UnloadPrefabContents(car);}
            AssetDatabase.SaveAssets();Debug.Log("[CarJam][FeedbackSetup] 15 FMOD Studio events mapped in both scenes; bounded mechanic VFX installed on MainGame.");
        }
    }
}
#endif

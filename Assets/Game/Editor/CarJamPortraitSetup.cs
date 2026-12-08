#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
namespace CarJamEditor
{
    public static class CarJamPortraitSetup
    {
        [MenuItem("CarJam/Use Portrait Display")]
        public static void Apply()
        {
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait=true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=false;
            PlayerSettings.allowedAutorotateToLandscapeRight=false;
            PlayerSettings.defaultScreenWidth=540;
            PlayerSettings.defaultScreenHeight=960;
            PlayerSettings.defaultIsNativeResolution=false;
            PlayerSettings.resizableWindow=true;
            var platform=FMODUnity.Settings.Instance.PlayInEditorPlatform;
            if(platform!=null)
            {
                var serialized=new SerializedObject(platform);
                serialized.FindProperty("Properties.Overlay.Value").intValue=(int)FMODUnity.TriStateBool.Disabled;
                serialized.FindProperty("Properties.Overlay.HasValue").boolValue=true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(platform);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][UI] Portrait display configured; responsive Canvas and safe area support tall portrait ratios.");
        }
    }
}
#endif

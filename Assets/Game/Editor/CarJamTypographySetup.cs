#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
namespace CarJamEditor
{
    public static class CarJamTypographySetup
    {
        [MenuItem("CarJam/Build Rounded Cartoon Font")]
        public static void Apply()
        {
            const string path="Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset";
            if(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path)!=null)return;
            Font source=AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Art/Fonts/Fredoka-Bold.ttf");
            if(source==null)throw new InvalidOperationException("Fredoka Bold source font is missing.");
            TMP_FontAsset font=TMP_FontAsset.CreateFontAsset(source,90,9,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic);
            if(font==null)throw new InvalidOperationException("Unable to generate Fredoka font atlas.");
            font.name="Fredoka-Bold SDF";
            string characters="";for(int c=32;c<=126;c++)characters+=(char)c;
            if(!font.TryAddCharacters(characters,out string missing)||!string.IsNullOrEmpty(missing))
                throw new InvalidOperationException("Fredoka atlas is missing characters: "+missing);
            font.atlasPopulationMode=AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(font,path);
            foreach(Texture2D atlas in font.atlasTextures)
            {
                if(atlas==null)continue;atlas.name="Fredoka-Bold SDF Atlas";AssetDatabase.AddObjectToAsset(atlas,font);
            }
            font.material.name="Fredoka-Bold SDF Material";AssetDatabase.AddObjectToAsset(font.material,font);
            EditorUtility.SetDirty(font);AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][Art] Fredoka rounded SDF font generated from the supplied HTML5 reference; OFL retained.");
        }
    }
}
#endif

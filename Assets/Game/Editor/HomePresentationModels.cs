#if UNITY_EDITOR
using System;
using System.Linq;
using CarJam;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace CarJamEditor
{
    // Home uses the supplied whole background and transparent car, with no preview camera.
    internal static class HomePresentationModels
    {
        const string Art="Assets/Game/Art/UI/HomeSkin/";
        public static void Build(RectTransform root,Canvas canvas,string unused)
        {
            var background=Image(root,"Sky",Whole("HomeRoadBackground.png","HomeRoadBackground"));background.SetAsFirstSibling();
            var shadow=new GameObject("HeroShadow",typeof(RectTransform),typeof(HomeSurfaceGraphic)).GetComponent<RectTransform>();shadow.gameObject.layer=5;shadow.SetParent(root,false);shadow.SetSiblingIndex(1);var shadowGraphic=shadow.GetComponent<HomeSurfaceGraphic>();shadowGraphic.Configure(HomeSurfaceGraphic.Surface.CarShadow,0);shadowGraphic.raycastTarget=false;
            var car=Image(root,"Hero2D",Whole("HomeRoadCar.png","HomeRoadCar"));car.SetSiblingIndex(2);
            var owner=root.GetComponent<HomeHeroView>();if(owner==null)owner=root.gameObject.AddComponent<HomeHeroView>();
            Set(owner,"backgroundImage",background.GetComponent<Image>());Set(owner,"heroCar",car);Set(owner,"groundShadow",shadow);
            Set(owner,"menu",root.GetComponent<HomeMenuView>());Set(owner,"settings",canvas.GetComponent<AudioSettingsPanel>());BuildClouds(root);
        }
        static void BuildClouds(RectTransform root)
        {
            string path=Art+"Cloud.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer==null)throw new InvalidOperationException("Missing supplied cloud atlas: "+path);
            importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.sRGBTexture=true;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var skin=AssetDatabase.LoadAssetAtPath<HomeSkinAssets>(Art+"HomeSkin.asset");
            // Whole individual clouds, including transparent padding, from the supplied atlas.
            Rect[] areas={new Rect(25,481,584,283),new Rect(665,476,461,340),new Rect(1204,478,539,307),new Rect(12,80,604,328),new Rect(679,113,420,243),new Rect(1161,104,607,286)};
            var sprites=new Sprite[areas.Length];
            for(int i=0;i<areas.Length;i++){string name="HomeCloud_"+i;var sprite=AssetDatabase.LoadAllAssetsAtPath(Art+"HomeSkin.asset").OfType<Sprite>().FirstOrDefault(v=>v.name==name);if(sprite==null){sprite=Sprite.Create(tex,areas[i],new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,skin);}sprites[i]=sprite;}
            var parent=new GameObject("UpperClouds",typeof(RectTransform)).GetComponent<RectTransform>();parent.gameObject.layer=5;parent.SetParent(root,false);parent.anchorMin=parent.anchorMax=parent.pivot=new Vector2(.5f,.5f);parent.sizeDelta=new Vector2(853,1844);parent.SetSiblingIndex(1);
            int[] variant={0,2,5};for(int i=0;i<variant.Length;i++)Image(parent,"Cloud"+i,sprites[variant[i]]);
            EditorUtility.SetDirty(skin);
        }
        static Sprite Whole(string file,string name)
        {
            string path=Art+file;var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer==null)throw new InvalidOperationException("Missing supplied Home artwork: "+path);
            importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;
            importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.alphaIsTransparency=file.Contains("Car");
            importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            var skin=AssetDatabase.LoadAssetAtPath<HomeSkinAssets>(Art+"HomeSkin.asset");
            var sprite=AssetDatabase.LoadAllAssetsAtPath(Art+"HomeSkin.asset").OfType<Sprite>().FirstOrDefault(s=>s.name==name);
            if(sprite==null){var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,skin);}
            EditorUtility.SetDirty(skin);return sprite;
        }
        static RectTransform Image(Transform parent,string name,Sprite sprite)
        {
            var rect=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();rect.gameObject.layer=5;rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(sprite.rect.width,sprite.rect.height);
            var image=rect.GetComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return rect;
        }
        static void Set(UnityEngine.Object target,string field,UnityEngine.Object value)
        {var data=new SerializedObject(target);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
    }
}
#endif

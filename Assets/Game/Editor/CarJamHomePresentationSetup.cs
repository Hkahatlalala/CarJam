#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
namespace CarJamEditor
{
    [InitializeOnLoad]
    public static class CarJamHomePresentationSetup
    {
        const string Art="Assets/Game/Art/UI/HomeSkin/",Models=Art+"Presentation/";
        static TMP_FontAsset font;static HomeSkinAssets skin;static Material blueType,creamType;
        static readonly Color Blue=new Color32(22,147,220,255),Cream=new Color32(255,248,228,255);
        static CarJamHomePresentationSetup()
        {
            EditorApplication.delayCall+=()=>
            {
                string request=System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName,"Library/CarJamHomePresentation.apply.request");
                if(!System.IO.File.Exists(request)||EditorApplication.isPlayingOrWillChangePlaymode)return;
                System.IO.File.Delete(request);Apply();
            };
        }
        [MenuItem("CarJam/UI/Complete Responsive Animated Home")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play first");
            AssetDatabase.Refresh();if(!AssetDatabase.IsValidFolder(Models.TrimEnd('/')))AssetDatabase.CreateFolder(Art.TrimEnd('/'),"Presentation");
            skin=AssetDatabase.LoadAssetAtPath<HomeSkinAssets>(Art+"HomeSkin.asset");font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");
            ImportIcons();ImportAvatars();ImportReferenceSprites();blueType=TypeMaterial("Home Blue Type",new Color32(12,89,143,255));creamType=TypeMaterial("Home Cream Type",new Color32(96,107,47,255));
            EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity");var canvas=GameObject.Find("Canvas").GetComponent<Canvas>();var safe=canvas.transform.Find("SafeArea");var root=(RectTransform)safe.Find("HomeDesign");
            Remove(safe,"HomeEdgeBleeds");Remove(root,"Backdrop");Remove(root,"Sky");Remove(root,"Clouds");Remove(root,"UpperClouds");Remove(root,"Hero3D");Remove(root,"Hero2D");Remove(root,"HeroShadow");Remove(root,"Header");Remove(root,"Navigation");
            var stage=GameObject.Find("HomePreviewStage");if(stage!=null)UnityEngine.Object.DestroyImmediate(stage);
            Remove(root,"LevelSign");Remove(root,"SignPost1");Remove(root,"SignPost2");Header(root);Navigation(root);Play(root);
            var layout=root.GetComponent<HomeSkinLayout>();Set(layout,"header",root.Find("Header"));Set(layout,"navigation",root.Find("Navigation"));
            foreach(string name in new[]{"ProfileModal","EditModal","NoticeModal"})
            {
                var modal=root.Find(name);var old=modal.GetComponent<Image>();old.color=Color.clear;
                Remove(modal,"ViewportDim");var dim=Rect(modal,"ViewportDim",0,0,853,1844);dim.SetAsFirstSibling();dim.gameObject.AddComponent<Image>().color=new Color(0,.025f,.04f,.82f);
                modal.SetAsLastSibling();
            }
            BuildModels(root,canvas);Set(layout,"sky",root.Find("Sky"));
            if(root.GetComponent<HomeMenuMotion>()==null)root.gameObject.AddComponent<HomeMenuMotion>();
            layout.Refresh();CarJamPopupThemeSetup.ApplyScene(canvas);EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);EditorSceneManager.SaveScene(canvas.gameObject.scene);AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][HomePresentation] Responsive Home, supplied road background and animated 2D car installed. MainGame untouched.");
        }
        static void ImportIcons()
        {
            string path=Art+"HomeIconsHD.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);string[] names={"Car","Coin","Heart","Gear","Shop","Rank","Home","Garage","Cards"};var sprites=new Sprite[9];
            for(int i=0;i<9;i++)
            {
                string name="HomeHD_"+names[i];var sprite=AssetDatabase.LoadAllAssetsAtPath(Art+"HomeSkin.asset").OfType<Sprite>().FirstOrDefault(s=>s.name==name);
                if(sprite==null){float cell=texture.width/3f;int x=i%3,y=i/3;sprite=Sprite.Create(texture,new Rect(x*cell,y==2?0:texture.height-(y+1)*cell,cell,cell),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,skin);}sprites[i]=sprite;
            }
            skin.homeCar=sprites[0];skin.homeCoin=sprites[1];skin.homeHeart=sprites[2];skin.homeGear=sprites[3];skin.homeNavigation=new[]{sprites[4],sprites[5],sprites[6],sprites[7],sprites[8]};EditorUtility.SetDirty(skin);
        }
        static Material TypeMaterial(string name,Color shadow)
        {
            string path=Models+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(font.material);AssetDatabase.CreateAsset(m,path);}
            m.EnableKeyword("UNDERLAY_ON");m.SetColor(ShaderUtilities.ID_UnderlayColor,shadow);m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX,.05f);m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY,-.45f);m.SetFloat(ShaderUtilities.ID_UnderlayDilate,.09f);m.SetFloat(ShaderUtilities.ID_UnderlaySoftness,.15f);m.SetColor(ShaderUtilities.ID_OutlineColor,Color.Lerp(shadow,Color.white,.2f));m.SetFloat(ShaderUtilities.ID_OutlineWidth,.035f);EditorUtility.SetDirty(m);return m;
        }
        static void ImportAvatars()
        {
            string path=Art+"HomeAvatarsHD.png";if(!System.IO.File.Exists(path))return;
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);skin.homeAvatars=new Sprite[9];
            for(int i=0;i<9;i++)
            {
                string name="HomeHD_Avatar"+i;var sprite=AssetDatabase.LoadAllAssetsAtPath(Art+"HomeSkin.asset").OfType<Sprite>().FirstOrDefault(s=>s.name==name);
                if(sprite==null){float cell=texture.width/3f;int x=i%3,y=i/3;sprite=Sprite.Create(texture,new Rect(x*cell,texture.height-(y+1)*cell,cell,cell),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,skin);}skin.homeAvatars[i]=sprite;
            }
            EditorUtility.SetDirty(skin);
        }
        static Material Atmosphere(string name,float kind)
        {
            string path=Models+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("CarJam/Home Atmosphere"));AssetDatabase.CreateAsset(m,path);}m.SetFloat("_Kind",kind);EditorUtility.SetDirty(m);return m;
        }
        static void ImportReferenceSprites()
        {
            Sprite Whole(string file,string name)
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(Art+file);if(importer==null)return null;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=4096;importer.SaveAndReimport();
                var sprite=AssetDatabase.LoadAllAssetsAtPath(Art+"HomeSkin.asset").OfType<Sprite>().FirstOrDefault(s=>s.name==name);
                if(sprite==null){var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+file);sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,skin);}return sprite;
            }
            skin.hardLevelBase=Whole("Hard-LevelBase.png","HardLevelBase");skin.veryHardLevelBase=Whole("VHard-LevelBase.png","VeryHardLevelBase");
            skin.hardPlay=Whole("Hard-Play.png","HardPlayReference");skin.veryHardPlay=Whole("VHard-Play.png","VeryHardPlayReference");skin.infiniteHeart=Whole("InfinityHeart.png","InfiniteHeart");
            if(System.IO.File.Exists(Art+"HeartPlainHD.png"))skin.homePlainHeart=Whole("HeartPlainHD.png","HomePlainHeart");EditorUtility.SetDirty(skin);
        }
        static void Header(RectTransform root)
        {
            var h=Rect(root,"Header",27,HomeSkinLayout.HeaderTopInset,800,158);
            var avatar=Button(h,"ProfileButton",0,0,158,158,HomeSurfaceGraphic.Surface.Cream,47);Surface(avatar.transform,"InnerBlue",17,17,124,124,HomeSurfaceGraphic.Surface.Selected,32);Image(avatar.transform,"Avatar",15,15,128,128,skin.homeCar);
            var coins=Surface(h,"Coins",167,29,260,94,HomeSurfaceGraphic.Surface.Cream,47);Image(coins,"Coin",10,8,78,78,skin.homeCoin);Text(coins,"Count",83,17,103,59,"\u2014",40,Blue);Plus(coins,192,16);
            var hearts=Surface(h,"Hearts",439,29,254,94,HomeSurfaceGraphic.Surface.Cream,47);Image(hearts,"Heart",3,2,89,89,skin.homePlainHeart!=null?skin.homePlainHeart:skin.homeHeart);Text(hearts,"Count",20,16,55,62,"5",46,Cream);Text(hearts,"Status",88,16,108,62,"Full",40,Blue);Plus(hearts,200,21);var heartPlus=(RectTransform)hearts.Find("PlusButton");heartPlus.sizeDelta=new Vector2(45,50);((RectTransform)heartPlus.Find("Label")).sizeDelta=new Vector2(45,50);
            var gear=Button(h,"SettingsButton",705,28,95,100,HomeSurfaceGraphic.Surface.Cream,49);Image(gear.transform,"Gear",14,15,67,67,skin.homeGear);
            Right(coins,373,29);Right(hearts,107,29);Right((RectTransform)gear.transform,0,28);
            Rect(hearts,"RecoveryFX",0,0,254,94).gameObject.AddComponent<HomeUiAccent>().Configure(HomeUiAccent.Effect.Sparkles);
        }
        static void Right(RectTransform rect,float right,float top){rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one;rect.anchoredPosition=new Vector2(-right,-top);}
        static void Plus(Transform parent,float x,float y){var b=Button(parent,"PlusButton",x,y,55,60,HomeSurfaceGraphic.Surface.Green,28);Text(b.transform,"Label",0,-2,55,60,"+",50,Cream);}
        static void Navigation(RectTransform root)
        {
            var nav=Rect(root,"Navigation",0,1616,853,HomeSkinLayout.NavigationHeight);Surface(nav,"Bar",0,102,853,126,HomeSurfaceGraphic.Surface.Navigation,35);
            string[] names={"Shop","Rank","Home","Garage","Cards"};
            for(int i=0;i<5;i++)
            {
                var b=Rect(nav,names[i],i*170.6f,0,170.6f,228);var hit=b.gameObject.AddComponent<Image>();hit.color=Color.clear;var button=b.gameObject.AddComponent<Button>();button.targetGraphic=hit;button.transition=Selectable.Transition.None;b.gameObject.AddComponent<ButtonFeedback>();
                var c=Rect(b,"Content",0,0,170.6f,228);c.anchorMin=c.anchorMax=new Vector2(.5f,0);c.pivot=new Vector2(.5f,0);c.anchoredPosition=Vector2.zero;
                Surface(c,"Selection",-11.7f,0,194,228,HomeSurfaceGraphic.Surface.Selected,48).gameObject.SetActive(i==2);
                var icon=Image(c,"Icon",30,55,111,111,skin.homeNavigation[i]);icon.anchorMin=icon.anchorMax=new Vector2(.5f,0);icon.pivot=new Vector2(.5f,.5f);icon.anchoredPosition=new Vector2(0,i==2?136:63);icon.localScale=Vector3.one*(i==2?1.5f:1);
                var label=Text(c,"Label",0,0,190,44,names[i],34,Cream);label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(.5f,0);label.rectTransform.pivot=new Vector2(.5f,.5f);label.rectTransform.anchoredPosition=new Vector2(0,28);label.gameObject.SetActive(i==2);
                Rect(c,"SelectionFX",-11.7f,0,194,228).gameObject.AddComponent<HomeUiAccent>().Configure(HomeUiAccent.Effect.Sparkles);
            }
        }
        static void Play(RectTransform root)
        {
            var b=root.Find("PlayButton");var clipped=b.GetComponent<ClippedSpriteImage>();if(clipped!=null)UnityEngine.Object.DestroyImmediate(clipped);var image=b.GetComponent<Image>();if(image==null)image=b.gameObject.AddComponent<Image>();image.sprite=null;image.color=Color.clear;image.raycastTarget=true;b.GetComponent<Button>().targetGraphic=image;
            Remove(b,"Content");var c=Rect(b,"Content",0,0,613,204);c.gameObject.AddComponent<HomeDifficultyGraphic>().Configure(HomeDifficultyGraphic.Difficulty.Normal);c.GetComponent<Graphic>().raycastTarget=false;
            Remove(b,"ReferenceArt");Image(b,"ReferenceArt",-30,-10,673,224,null).gameObject.SetActive(false);
            b.GetComponent<Button>().transition=Selectable.Transition.None;
            Rect(c,"Sheen",0,0,613,204).gameObject.AddComponent<HomeUiAccent>().Configure(HomeUiAccent.Effect.Sheen);
            Remove(b,"LevelLabel");Text(b,"LevelLabel",202,21,386,144,"Level 1",76,Cream);
        }
        static void Style(TMP_Text t,float size,Color color)
        {
            t.font=font;t.fontSize=size;t.color=color;t.fontSharedMaterial=color==Cream?creamType:blueType;t.enableVertexGradient=true;
            t.colorGradient=new VertexGradient(Color.white,Color.white,new Color(.76f,.84f,.9f),new Color(.76f,.84f,.9f));
        }
        static TMP_Text Text(Transform p,string name,float x,float y,float w,float h,string text,float size,Color color)
        {var r=Rect(p,name,x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.text=text;t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.NoWrap;t.overflowMode=TextOverflowModes.Overflow;t.raycastTarget=false;Style(t,size,color);t.enableAutoSizing=true;t.fontSizeMax=size;t.fontSizeMin=8;return t;}
        static RectTransform Image(Transform p,string name,float x,float y,float w,float h,Sprite sprite)
        {var r=Rect(p,name,x,y,w,h);var image=r.gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return r;}
        static RectTransform Surface(Transform p,string name,float x,float y,float w,float h,HomeSurfaceGraphic.Surface kind,float radius)
        {var r=Rect(p,name,x,y,w,h);var g=r.gameObject.AddComponent<HomeSurfaceGraphic>();g.Configure(kind,radius);g.raycastTarget=false;return r;}
        static Button Button(Transform p,string name,float x,float y,float w,float h,HomeSurfaceGraphic.Surface kind,float radius)
        {var r=Surface(p,name,x,y,w,h,kind,radius);r.GetComponent<Graphic>().raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Graphic>();r.gameObject.AddComponent<ButtonFeedback>();return b;}
        static RectTransform Rect(Transform p,string name,float x,float y,float w,float h)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.gameObject.layer=5;r.SetParent(p,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        static void Remove(Transform parent,string path){var t=parent.Find(path);if(t!=null)UnityEngine.Object.DestroyImmediate(t.gameObject);}
        static void Set(UnityEngine.Object o,string field,UnityEngine.Object value){var so=new SerializedObject(o);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}

        static void BuildModels(RectTransform root,Canvas canvas)=>HomePresentationModels.Build(root,canvas,Models);
    }
}
#endif

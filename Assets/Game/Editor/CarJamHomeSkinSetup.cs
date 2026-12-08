#if UNITY_EDITOR
using System;
using System.Linq;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;
namespace CarJamEditor
{
    public static class CarJamHomeSkinSetup
    {
        const string Art="Assets/Game/Art/UI/HomeSkin/";
        static readonly Color Navy=new Color32(0,37,151,255),Cream=new Color32(255,246,221,255),Sky=new Color32(0,168,244,255);
        static TMP_FontAsset font,nameFont;static HomeSkinAssets skin;
        [MenuItem("CarJam/UI/Apply Imported Home And Profile")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play before UI setup.");
            AssetDatabase.Refresh();skin=CreateSkin();font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");nameFont=CreateDynamicFont();
            EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity");
            var canvas=GameObject.Find("Canvas").GetComponent<Canvas>();var safe=canvas.transform.Find("SafeArea");
            var home=UnityEngine.Object.FindFirstObjectByType<HomeScreenController>();var settings=UnityEngine.Object.FindFirstObjectByType<AudioSettingsPanel>();
            foreach(var backdrop in UnityEngine.Object.FindObjectsByType<SkyBackdrop>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(backdrop);
            foreach(var show in UnityEngine.Object.FindObjectsByType<HomeShowcase>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(show);
            var stage=GameObject.Find("HomePreviewStage");if(stage!=null)UnityEngine.Object.DestroyImmediate(stage);
            foreach(var lives in canvas.GetComponentsInChildren<LivesStatusView>(true))UnityEngine.Object.DestroyImmediate(lives.gameObject);
            var old=safe.Find("MainPanel");if(old!=null){old.name="LegacyMainPanel";old.gameObject.SetActive(false);}
            var oldShowcase=safe.Find("HomeShowcase");if(oldShowcase!=null)UnityEngine.Object.DestroyImmediate(oldShowcase.gameObject);
            var oldBleed=safe.Find("HomeEdgeBleeds");if(oldBleed!=null)UnityEngine.Object.DestroyImmediate(oldBleed.gameObject);
            var previous=safe.Find("HomeDesign");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var root=Rect(safe,"HomeDesign",0,0,853,1844);root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);root.anchoredPosition=Vector2.zero;root.gameObject.AddComponent<HomeSkinLayout>();root.SetAsFirstSibling();
            var bleed=Rect(safe,"HomeEdgeBleeds",0,0,0,0);bleed.anchorMin=Vector2.zero;bleed.anchorMax=Vector2.one;bleed.offsetMin=bleed.offsetMax=Vector2.zero;bleed.SetAsFirstSibling();
            Image Edge(string name,Sprite sprite,Vector2 min,Vector2 max,Vector2 pivot){var edge=ArtImage(bleed,name,0,0,0,0,sprite,false);edge.anchorMin=min;edge.anchorMax=max;edge.pivot=pivot;edge.anchoredPosition=Vector2.zero;return edge.GetComponent<Image>();}
            var fit=root.GetComponent<HomeSkinLayout>();Set(fit,"left",Edge("Left",skin.edgeLeft,new Vector2(0,0),new Vector2(0,1),new Vector2(0,.5f)));Set(fit,"right",Edge("Right",skin.edgeRight,new Vector2(1,0),new Vector2(1,1),new Vector2(1,.5f)));Set(fit,"top",Edge("Top",skin.edgeTop,new Vector2(0,1),new Vector2(1,1),new Vector2(.5f,1)));Set(fit,"bottom",Edge("Bottom",skin.edgeBottom,new Vector2(0,0),new Vector2(1,0),new Vector2(.5f,0)));
            ArtImage(root,"Backdrop",0,0,853,1844,skin.backdrop,false);
            Header(root);Sign(root);var play=SpriteButton(root,"PlayButton",120,1380,613,204,skin.play);Text(root,"PlayHint",100,1585,653,40,"",25,Navy);
            var nav=Rect(root,"Navigation",0,1595,853,249);string[] tabs={"Shop","Rank","Home","Garage","Cards"};for(int i=0;i<5;i++){float x=i*170.6f;SpriteButton(nav,tabs[i],x,0,170.6f,249,skin.navigation[i]);}
            Profile(root);EditProfile(root);Notice(root);
            var view=root.gameObject.AddComponent<HomeMenuView>();Set(view,"skin",skin);Set(view,"catalog",AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/LevelCatalog.asset"));Set(view,"home",home);Set(view,"settings",settings);
            Set(home,"mainPanel",root.gameObject);Set(home,"levelButton",play);Set(home,"levelButtonLabel",null);
            CarJamGameplaySkinSetup.StyleShared(canvas);
            root.GetComponent<HomeSkinLayout>().Refresh();EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);EditorSceneManager.SaveScene(canvas.gameObject.scene);
            EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            CarJamGameplaySkinSetup.ApplyScene(GameObject.Find("Canvas").GetComponent<Canvas>());
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity");Debug.Log("[CarJam][HomeSkin] Interactive Home/Profile/Edit Profile installed. All 20 levels, lives rules and Studio events retained.");
        }
        static void Header(RectTransform root)
        {
            var header=Rect(root,"Header",0,0,853,300);
            var avatar=SurfaceButton(header,"ProfileButton",27,122,150,150,HomeSurfaceGraphic.Surface.Cream,45);ArtImage(avatar.transform,"Avatar",17,17,116,116,skin.avatars[0]);
            var coins=Surface(header,"Coins",183,151,260,94,HomeSurfaceGraphic.Surface.Cream,47);ArtImage(coins,"Coin",13,9,77,77,skin.coin);Text(coins,"Count",84,18,102,58,"\u2014",41,new Color32(19,146,223,255));SpriteButton(coins,"PlusButton",192,16,55,60,skin.plus);
            var hearts=Surface(header,"Hearts",454,151,254,94,HomeSurfaceGraphic.Surface.Cream,47);ArtImage(hearts,"Heart",15,15,70,65,skin.heart);Text(hearts,"Count",25,24,50,50,"5",33,Cream);Text(hearts,"Status",84,18,108,58,"FULL",32,new Color32(19,146,223,255));SpriteButton(hearts,"PlusButton",188,16,55,60,skin.plus);
            SpriteButton(header,"SettingsButton",719,148,106,106,skin.settings);
        }
        static void Sign(RectTransform root)
        {
            Surface(root,"SignPost1",300,1328,36,60,HomeSurfaceGraphic.Surface.Silver,10);Surface(root,"SignPost2",516,1328,36,60,HomeSurfaceGraphic.Surface.Silver,10);
            var sign=Surface(root,"LevelSign",223,1150,408,208,HomeSurfaceGraphic.Surface.Sign,45);Text(sign,"Caption",55,15,298,66,"LEVEL",49,new Color32(18,147,224,255),true);Text(sign,"Number",66,65,276,133,"1",113,new Color32(18,147,224,255),true);
        }
        static RectTransform Modal(RectTransform root,string name)
        {
            var panel=Rect(root,name,0,0,853,1844);var dim=panel.gameObject.AddComponent<Image>();dim.color=new Color(0,.025f,.04f,.82f);dim.raycastTarget=true;return panel;
        }
        static void Profile(RectTransform root)
        {
            var modal=Modal(root,"ProfileModal");var window=Rect(modal,"Window",0,0,853,1844);
            Surface(window,"Header",-10,-24,873,242,HomeSurfaceGraphic.Surface.Blue,50);Text(window,"Title",190,55,470,125,"Profile",83,Cream,true);SpriteButton(window,"CloseButton",714,76,106,106,skin.close);
            var user=Surface(window,"UserCard",8,250,837,296,HomeSurfaceGraphic.Surface.Silver,65);
            var avatar=Surface(user,"Avatar",40,43,205,205,HomeSurfaceGraphic.Surface.Gold,56);ArtImage(avatar,"Art",15,15,175,175,skin.avatars[0]);
            Text(user,"Name",267,42,314,65,"Player",47,Navy);ArtImage(user,"TeamIcon",267,110,66,64,skin.team);Text(user,"Team",341,113,245,58,"No team",39,Navy);
            ArtImage(user,"Calendar",265,180,65,65,skin.calendar);Text(user,"Joined",342,180,236,65,"12/2026",38,Navy);
            var ribbon=Surface(user,"LevelRibbon",590,-2,194,249,HomeSurfaceGraphic.Surface.Ribbon,73);Text(ribbon,"Caption",12,35,170,55,"LEVEL",36,new Color32(255,215,37,255),true);Text(ribbon,"Number",12,88,170,125,"1",90,Cream,true);
            SpriteButton(user,"EditButton",27,182,82,82,skin.edit);
            var stats=Surface(window,"StatsCard",8,568,837,505,HomeSurfaceGraphic.Surface.Silver,65);Surface(stats,"Inner",22,78,793,397,HomeSurfaceGraphic.Surface.Silver,55);
            var title=Surface(stats,"TitlePlate",131,23,575,111,HomeSurfaceGraphic.Surface.Orange,52);Text(title,"Title",12,0,551,105,"General Statistics",48,Cream,true);
            var first=Surface(stats,"FirstTry",41,153,374,181,HomeSurfaceGraphic.Surface.Cream,43);Text(first,"Label",5,4,364,64,"First-try wins",37,Navy);ArtImage(first,"Icon",18,62,107,107,skin.target);Text(first,"Value",163,66,157,87,"\u2014",56,Navy);
            var help=Surface(stats,"Helps",427,153,369,181,HomeSurfaceGraphic.Surface.Cream,43);Text(help,"Label",5,4,359,64,"Helps given",37,Navy);ArtImage(help,"Icon",31,66,92,92,skin.heart);Text(help,"Value",159,66,157,87,"\u2014",56,Navy);
            Text(stats,"Pending",79,368,679,66,"Statistics will be available in a future update.",25,new Color32(85,102,127,255));modal.gameObject.SetActive(false);
        }
        static void EditProfile(RectTransform root)
        {
            var modal=Modal(root,"EditModal");var window=Surface(modal,"Window",61,266,731,1188,HomeSurfaceGraphic.Surface.Silver,60);
            var heading=Surface(window,"Header",78,-60,590,126,HomeSurfaceGraphic.Surface.Blue,62);Text(heading,"Title",7,0,576,120,"Edit Profile",65,Cream,true);SpriteButton(window,"CloseButton",642,-37,91,91,skin.close);
            var preview=Surface(window,"Preview",24,83,683,211,HomeSurfaceGraphic.Surface.Dark,55);var avatar=Surface(preview,"Avatar",21,14,176,176,HomeSurfaceGraphic.Surface.Gold,45);ArtImage(avatar,"Art",14,14,148,148,skin.avatars[0]);
            var namePlate=Surface(preview,"NamePlate",216,48,446,94,HomeSurfaceGraphic.Surface.Cream,42);Text(preview,"Name",237,61,338,65,"Player",39,Navy);SpriteButton(preview,"EditNameButton",577,58,71,71,skin.edit);
            var tray=Surface(window,"ContentPlate",19,310,693,636,HomeSurfaceGraphic.Surface.Cream,55);var tabs=Rect(window,"Tabs",39,330,653,79);string[] labels={"Avatar","Frames","Badges","Name"};for(int i=0;i<4;i++){var tab=SurfaceButton(tabs,"Tab"+i,i*163.25f,0,163.25f,79,HomeSurfaceGraphic.Surface.Blue,18);Text(tab.transform,"Label",0,0,163.25f,77,labels[i],35,Cream,true);}
            var grid=Rect(window,"AvatarContent",62,437,607,502);
            for(int i=0;i<9;i++)
            {
                float x=(i%3)*207,y=(i/3)*170;var tile=SurfaceButton(grid,"Avatar"+i,x,y,190,158,HomeSurfaceGraphic.Surface.Silver,29);ArtImage(tile.transform,"Art",9,9,172,140,skin.avatars[i],false);
                var selected=Surface(tile.transform,"Selected",139,109,48,48,HomeSurfaceGraphic.Surface.Green,24);var c1=Rect(selected,"Check1",12,24,13,6);c1.gameObject.AddComponent<Image>().color=Cream;c1.localRotation=Quaternion.Euler(0,0,-45);var c2=Rect(selected,"Check2",20,27,24,6);c2.gameObject.AddComponent<Image>().color=Cream;c2.localRotation=Quaternion.Euler(0,0,45);selected.gameObject.SetActive(i==0);
            }
            var coming=Rect(window,"ComingContent",52,445,627,454);Text(coming,"Title",20,133,587,100,"Coming soon",49,Navy);Text(coming,"Body",35,236,557,85,"More profile styles are on the way.",30,Navy);coming.gameObject.SetActive(false);
            var names=Rect(window,"NameContent",52,445,627,454);Text(names,"Label",15,48,597,66,"Player name",43,Navy);var input=Input(names,"NameInput",26,141,575,100);Text(names,"Help",40,272,547,90,"Choose a name up to 20 characters.",28,Navy);names.gameObject.SetActive(false);
            Text(window,"Error",35,953,661,47,"",27,new Color32(170,16,35,255));var save=SurfaceButton(window,"SaveButton",184,1006,365,113,HomeSurfaceGraphic.Surface.Green,53);Text(save.transform,"Label",4,0,357,110,"Save",73,Cream,true);modal.gameObject.SetActive(false);
        }
        static void Notice(RectTransform root)
        {
            var modal=Modal(root,"NoticeModal");var box=Surface(modal,"Window",92,620,669,490,HomeSurfaceGraphic.Surface.Cream,57);Text(box,"Title",43,25,583,86,"Coming soon",56,Navy);Text(box,"Body",43,139,583,190,"",34,Navy);SpriteButton(box,"CloseButton",585,-35,90,90,skin.close);var okay=SurfaceButton(box,"OkayButton",175,356,319,88,HomeSurfaceGraphic.Surface.Green,43);Text(okay.transform,"Label",0,0,319,84,"OK",48,Cream,true);modal.gameObject.SetActive(false);
        }
        static TMP_InputField Input(Transform parent,string name,float x,float y,float w,float h)
        {
            var rect=Surface(parent,name,x,y,w,h,HomeSurfaceGraphic.Surface.Cream,32);var viewport=Rect(rect,"TextArea",20,10,w-40,h-20);viewport.gameObject.AddComponent<RectMask2D>();var text=Text(viewport,"Text",0,0,w-40,h-20,"",39,Navy);text.font=nameFont;text.alignment=TextAlignmentOptions.MidlineLeft;text.richText=false;
            var placeholder=Text(viewport,"Placeholder",0,0,w-40,h-20,"Enter name",35,new Color32(110,130,165,255));placeholder.alignment=TextAlignmentOptions.MidlineLeft;
            var input=rect.gameObject.AddComponent<TMP_InputField>();input.targetGraphic=rect.GetComponent<HomeSurfaceGraphic>();input.textViewport=viewport;input.textComponent=text;input.placeholder=placeholder;input.characterLimit=20;input.lineType=TMP_InputField.LineType.SingleLine;input.richText=false;return input;
        }
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var go=new GameObject(name,typeof(RectTransform));go.layer=5;var r=go.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        static RectTransform Surface(Transform parent,string name,float x,float y,float w,float h,HomeSurfaceGraphic.Surface style,float radius)
        {
            var r=Rect(parent,name,x,y,w,h);var image=r.gameObject.AddComponent<HomeSurfaceGraphic>();image.Configure(style,radius);image.raycastTarget=false;return r;
        }
        static Button SurfaceButton(Transform parent,string name,float x,float y,float w,float h,HomeSurfaceGraphic.Surface style,float radius)
        {
            var r=Surface(parent,name,x,y,w,h,style,radius);r.GetComponent<HomeSurfaceGraphic>().raycastTarget=true;var button=r.gameObject.AddComponent<Button>();button.targetGraphic=r.GetComponent<HomeSurfaceGraphic>();ConfigureButton(button);return button;
        }
        static Button SpriteButton(Transform parent,string name,float x,float y,float w,float h,Sprite sprite)
        {
            var r=ArtImage(parent,name,x,y,w,h,sprite,false);
            var button=r.gameObject.AddComponent<Button>();button.targetGraphic=r.GetComponent<Image>();button.targetGraphic.raycastTarget=true;ConfigureButton(button);return button;
        }
        static void ConfigureButton(Button button)
        {
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.86f,.91f,.98f);colors.disabledColor=new Color(.6f,.6f,.6f,.82f);button.colors=colors;button.gameObject.AddComponent<ButtonFeedback>();
        }
        static RectTransform ArtImage(Transform parent,string name,float x,float y,float w,float h,Sprite sprite,bool preserve=true)
        {
            var r=Rect(parent,name,x,y,w,h);Image image;
            bool circle=sprite==skin.close||sprite==skin.edit||sprite==skin.settings||sprite==skin.plus||sprite==skin.coin;
            bool avatar=skin.avatars.Contains(sprite),heart=sprite==skin.heart,play=sprite==skin.play,shield=sprite==skin.team;
            if(circle||avatar||heart||play||shield){var clipped=r.gameObject.AddComponent<ClippedSpriteImage>();clipped.SetShape(circle?ClippedSpriteImage.Shape.Circle:heart?ClippedSpriteImage.Shape.Heart:play?ClippedSpriteImage.Shape.Capsule:shield?ClippedSpriteImage.Shape.Shield:ClippedSpriteImage.Shape.Rounded);image=clipped;}
            else image=r.gameObject.AddComponent<Image>();
            image.sprite=sprite;image.raycastTarget=false;image.preserveAspect=preserve;return r;
        }
        static TMP_Text Text(Transform parent,string name,float x,float y,float w,float h,string value,float size,Color color,bool outline=false)
        {
            var r=Rect(parent,name,x,y,w,h);var text=r.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.text=value;text.fontSize=size;text.color=color;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.textWrappingMode=TextWrappingModes.NoWrap;text.overflowMode=TextOverflowModes.Overflow;
            if(value.Contains("—"))text.font=nameFont;
            if(name=="Body"||name=="Pending"||name=="Help")text.textWrappingMode=TextWrappingModes.Normal;
            if(name=="Name"){text.font=nameFont;text.richText=false;text.alignment=TextAlignmentOptions.MidlineLeft;text.enableAutoSizing=true;text.fontSizeMin=size*.65f;text.fontSizeMax=size;text.overflowMode=TextOverflowModes.Ellipsis;}
            if(outline)CarJamGameplaySkinSetup.Outline(text,.1f);
            return text;
        }
        static void Set(UnityEngine.Object target,string field,UnityEngine.Object value){var data=new SerializedObject(target);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
        static TMP_FontAsset CreateDynamicFont()
        {
            const string path=Art+"ProfileNameFont.asset";var asset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);if(asset!=null)return asset;
            var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Art/Fonts/Fredoka-Bold.ttf");asset=TMP_FontAsset.CreateFontAsset(source,64,8,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);asset.name="Profile Name Fredoka";AssetDatabase.CreateAsset(asset,path);AssetDatabase.AddObjectToAsset(asset.material,asset);foreach(var texture in asset.atlasTextures)AssetDatabase.AddObjectToAsset(texture,asset);return asset;
        }
        static void EnsureAvatarSprites(HomeSkinAssets asset)
        {
            for(int i=1;i<9;i++)
            {
                string name="AvatarFull"+i;var sprite=AssetDatabase.LoadAllAssetsAtPath(Art+"HomeSkin.asset").OfType<Sprite>().FirstOrDefault(v=>v.name==name);
                if(sprite==null){int[] x={0,376,595,151,376,595,151,376,595},y={0,605,603,782,783,783,956,956,955};var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"EditProfile.png");sprite=Sprite.Create(texture,new Rect(x[i],texture.height-y[i]-166,194,166),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,asset);}asset.avatars[i]=sprite;
            }
            EditorUtility.SetDirty(asset);
        }
        static void EnsureEdges(HomeSkinAssets asset)
        {
            Sprite Edge(string name,int x,int y,int w,int h){var sprite=AssetDatabase.LoadAllAssetsAtPath(Art+"HomeSkin.asset").OfType<Sprite>().FirstOrDefault(v=>v.name==name);if(sprite!=null)return sprite;var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"HomeBackdrop.png");sprite=Sprite.Create(tex,new Rect(x,y,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,asset);return sprite;}
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"HomeBackdrop.png");asset.edgeLeft=Edge("EdgeLeft",0,0,1,texture.height);asset.edgeRight=Edge("EdgeRight",texture.width-1,0,1,texture.height);asset.edgeTop=Edge("EdgeTop",0,texture.height-1,texture.width,1);asset.edgeBottom=Edge("EdgeBottom",0,0,texture.width,1);EditorUtility.SetDirty(asset);
        }
        static void EnsurePlaySprites(HomeSkinAssets asset)
        {
            Sprite Make(string file,string name,int x,int top,int w,int h)
            {
                var sprite=AssetDatabase.LoadAllAssetsAtPath(Art+"HomeSkin.asset").OfType<Sprite>().FirstOrDefault(s=>s.name==name);
                if(sprite==null){var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+file);sprite=Sprite.Create(texture,new Rect(x,texture.height-top-h,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,asset);}
                return sprite;
            }
            asset.play=Make("Homescreen.png","PlayClean",117,1380,620,206);asset.hardPlay=Make("Hard-Play.png","HardPlayClean",100,45,1980,650);asset.veryHardPlay=Make("VHard-Play.png","VeryHardPlayClean",100,45,1980,650);EditorUtility.SetDirty(asset);
        }
        static HomeSkinAssets CreateSkin()
        {
            foreach(string file in new[]{"Homescreen.png","Profile.png","EditProfile.png","Hard-Play.png","VHard-Play.png","InfinityHeart.png","HomeBackdrop.png"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(Art+file);importer.textureType=TextureImporterType.Default;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            const string path=Art+"HomeSkin.asset";var asset=AssetDatabase.LoadAssetAtPath<HomeSkinAssets>(path);if(asset!=null){EnsurePlaySprites(asset);EnsureEdges(asset);EnsureAvatarSprites(asset);return asset;}
            asset=ScriptableObject.CreateInstance<HomeSkinAssets>();AssetDatabase.CreateAsset(asset,path);
            Sprite Slice(string file,string name,int x,int top,int w,int h)
            {
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+file);var sprite=Sprite.Create(texture,new Rect(x,texture.height-top-h,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,asset);return sprite;
            }
            Sprite All(string file,string name){var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+file);return Slice(file,name,0,0,t.width,t.height);}
            asset.backdrop=All("HomeBackdrop.png","HomeBackdrop");asset.play=Slice("Homescreen.png","Play",117,1380,620,206);asset.hardPlay=All("Hard-Play.png","HardPlay");asset.veryHardPlay=All("VHard-Play.png","VeryHardPlay");
            asset.settings=Slice("Homescreen.png","Settings",717,145,111,112);asset.plus=Slice("Homescreen.png","Plus",375,166,59,62);asset.coin=Slice("Homescreen.png","Coin",196,160,70,73);
            asset.heart=Slice("Profile.png","Heart",465,784,96,101);asset.infiniteHeart=All("InfinityHeart.png","InfiniteHeart");asset.close=Slice("Profile.png","Close",714,73,110,111);asset.edit=Slice("Profile.png","Edit",35,425,82,84);asset.target=Slice("Profile.png","Target",72,778,112,113);asset.team=Slice("Profile.png","Team",277,360,68,67);asset.calendar=Slice("Profile.png","Calendar",275,432,75,65);
            asset.avatars=new Sprite[9];asset.avatars[0]=Slice("Homescreen.png","AvatarBlue",44,140,116,116);
            int[] ax={0,389,607,167,393,611,166,392,613},ay={0,622,621,798,798,797,970,970,969};
            for(int i=1;i<9;i++)asset.avatars[i]=Slice("EditProfile.png","Avatar"+i,ax[i],ay[i],155,133);
            asset.navigation=new Sprite[5];for(int i=0;i<5;i++){int left=Mathf.RoundToInt(i*853f/5),right=Mathf.RoundToInt((i+1)*853f/5);asset.navigation[i]=Slice("Homescreen.png","Navigation"+i,left,1595,right-left,249);}
            EnsurePlaySprites(asset);EnsureEdges(asset);EnsureAvatarSprites(asset);EditorUtility.SetDirty(asset);return asset;
        }
    }
}
#endif

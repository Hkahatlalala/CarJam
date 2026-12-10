#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace CarJamEditor
{
    [InitializeOnLoad] public static class CarJamEditProfileSetup
    {
        private const string Art="Assets/Game/Art/UI/EditProfileProvided/";
        private static SettingsSkinAssets sheet;private static HomeSkinAssets skin;private static Material material;private static TMP_FontAsset font,nameFont;
        static CarJamEditProfileSetup(){EditorApplication.update+=CheckRequest;}
        private static void CheckRequest()
        {
            string root=Directory.GetParent(Application.dataPath).FullName,path=Path.Combine(root,"Library/CarJamEdit.apply.request");
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            string center=Path.Combine(root,"Library/CarJamEdit.center.request");
            if(File.Exists(center))
            {
                File.Delete(center);EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity");
                var home=GameObject.Find("Canvas").transform.Find("SafeArea/HomeDesign");
                for(int i=0;i<4;i++)CenterLabel((RectTransform)home.Find("EditModal/Window/Tabs/Tab"+i+"/Label"));
                EditorSceneManager.MarkSceneDirty(home.gameObject.scene);EditorSceneManager.SaveScene(home.gameObject.scene);
                File.WriteAllText(Path.Combine(root,"Library/CarJamEdit.centered.txt"),DateTime.UtcNow.ToString("O"));
                Debug.Log("[CarJam][EditProfile] Four tab labels centred in their buttons.");return;
            }
            if(!File.Exists(path))return;
            File.Delete(path);Apply();File.WriteAllText(Path.Combine(root,"Library/CarJamEdit.applied.txt"),DateTime.UtcNow.ToString("O"));
        }
        [MenuItem("CarJam/UI/Apply Edit Profile Sheet")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play first.");AssetDatabase.Refresh();EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity");
            var root=(RectTransform)GameObject.Find("Canvas").transform.Find("SafeArea/HomeDesign");Rebuild(root);
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);AssetDatabase.SaveAssets();Debug.Log("[CarJam][EditProfile] Supplied sheet, coloured portraits and three locked avatars applied.");
        }
        public static void Rebuild(RectTransform root)
        {
            Import();skin=AssetDatabase.LoadAssetAtPath<HomeSkinAssets>("Assets/Game/Art/UI/HomeSkin/HomeSkin.asset");font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");nameFont=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/ProfileNameFont.asset");
            var previous=root.Find("EditModal");int order=previous!=null?previous.GetSiblingIndex():root.childCount;if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var modal=Rect(root,"EditModal",0,0,853,1844);modal.SetSiblingIndex(order);var dim=Image(modal,"ViewportDim",0,0,853,1844,-1);dim.color=new Color(0,0,0,PopupBackdrop.RenderedOpacity(.8f));dim.raycastTarget=true;
            var back=modal.gameObject.AddComponent<PopupBackdrop>();Set(back,"backdrop",dim);
            var window=Image(modal,"Window",61,266,731,1188,3).rectTransform;window.gameObject.AddComponent<CanvasGroup>();
            Image(window,"Header",78,-60,590,126,0);Image(window.Find("Header"),"Title",61,17,467,90,1,true);Button(window,"CloseButton",642,-37,91,91,2);
            var preview=Image(window,"Preview",24,83,683,211,4).rectTransform;
            var avatar=Rect(preview,"Avatar",21,14,176,176);Backdrop(avatar,"FrameBackground",17,17,142,142);
            Portrait(avatar,"Art",skin.homeAvatars[0]);var profileSheet=AssetDatabase.LoadAssetAtPath<SettingsSkinAssets>("Assets/Game/Art/UI/ProfileProvided/Sheet.asset");
            var frame=Rect(avatar,"FrameOverlay",0,0,176,176).gameObject.AddComponent<ProfileAvatarFrameImage>();frame.sprite=profileSheet.controls[3];frame.material=material;frame.raycastTarget=false;
            Image(preview,"NamePlate",216,48,446,94,6);var name=Text(preview,"Name",237,61,338,65,"Player",39);name.font=nameFont;Button(preview,"EditNameButton",577,58,71,71,7);
            Image(window,"ContentPlate",19,310,693,636,15);
            var tabs=Rect(window,"Tabs",39,330,653,79);for(int i=0;i<4;i++){var tab=Button(tabs,"Tab"+i,i*163.25f,0,163.25f,79,i==0?8:9);CenterLabel(Image(tab.transform,"Label",9,21,145,40,10+i,true).rectTransform);}
            Image(window,"Separator",51,419,629,7,14);
            var grid=Rect(window,"AvatarContent",62,437,607,502);
            for(int i=0;i<9;i++)
            {
                var tile=Rect(grid,"Avatar"+i,(i%3)*207,(i/3)*170,190,158);var bg=Backdrop(tile,"Background",15,14,160,130);
                var picture=Portrait(tile,"Art",skin.homeAvatars[i]);var rim=Image(tile,"Rim",0,0,190,158,17);rim.raycastTarget=true;
                var button=tile.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=rim;tile.gameObject.AddComponent<ButtonFeedback>();
                var selected=Rect(tile,"Selected",0,0,190,158);Image(selected,"Rim",0,0,190,158,16);Image(selected,"Check",143,109,47,47,18,true);
                var locked=Rect(tile,"Locked",58,31,74,94).gameObject.AddComponent<AvatarLockImage>();locked.sprite=sheet.controls[21];locked.material=material;locked.raycastTarget=false;
                var view=tile.gameObject.AddComponent<AvatarChoiceView>();view.Configure(picture,rim,bg,selected.gameObject,locked.gameObject);view.Refresh(i,i==0);
            }
            var coming=Rect(window,"ComingContent",52,445,627,454);Text(coming,"Title",20,133,587,100,"Coming soon",49);Text(coming,"Body",35,236,557,85,"More profile styles are on the way.",30);coming.gameObject.SetActive(false);
            var names=Rect(window,"NameContent",52,445,627,454);Text(names,"Label",15,48,597,66,"Player name",43);
            var inputImage=Image(names,"NameInput",26,141,575,100,6);var area=Rect(inputImage.transform,"TextArea",20,10,535,80);area.gameObject.AddComponent<RectMask2D>();
            var text=Text(area,"Text",0,0,535,80,"",39);text.font=nameFont;text.alignment=TextAlignmentOptions.MidlineLeft;var hint=Text(area,"Placeholder",0,0,535,80,"Enter name",35);hint.color=new Color32(110,130,165,255);hint.alignment=TextAlignmentOptions.MidlineLeft;
            var input=inputImage.gameObject.AddComponent<TMP_InputField>();input.targetGraphic=inputImage;input.textViewport=area;input.textComponent=text;input.placeholder=hint;input.characterLimit=20;input.lineType=TMP_InputField.LineType.SingleLine;input.richText=false;
            Text(names,"Help",40,272,547,90,"Choose a name up to 20 characters.",28);names.gameObject.SetActive(false);
            Text(window,"Error",35,953,661,47,"",27);var save=Button(window,"SaveButton",184,1006,365,113,19);Image(save.transform,"Label",82,16,201,80,20,true);
            window.gameObject.AddComponent<EditProfileLayout>().Refresh();var controller=root.GetComponent<HomeMenuView>();if(controller!=null)Set(controller,"editSkin",sheet);
            SyncBackdrops(root);modal.gameObject.SetActive(false);root.GetComponent<HomeSkinLayout>()?.Refresh();
        }
        public static void SyncBackdrops(RectTransform root)
        {
            foreach(string path in new[]{"Header/ProfileButton/SharedAvatarBackground","ProfileModal/Window/UserCard/Avatar/Inset"})
            {
                var target=root.Find(path);if(target==null)continue;var old=target.GetComponent<Graphic>();if(old!=null&&!(old is AvatarBackdropGraphic))UnityEngine.Object.DestroyImmediate(old);
                if(target.GetComponent<AvatarBackdropGraphic>()==null)target.gameObject.AddComponent<AvatarBackdropGraphic>();target.GetComponent<AvatarBackdropGraphic>().raycastTarget=false;
            }
        }
        private static void CenterLabel(RectTransform label)
        {
            // Image.preserveAspect uses its pivot when placing a narrower sprite.
            label.anchorMin=label.anchorMax=label.pivot=new Vector2(.5f,.5f);label.anchoredPosition=Vector2.zero;
        }
        private static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.gameObject.layer=5;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;}
        private static Image Image(Transform p,string name,float x,float y,float w,float h,int index,bool aspect=false)
        {var image=Rect(p,name,x,y,w,h).gameObject.AddComponent<Image>();if(index>=0){image.sprite=sheet.controls[index];image.material=material;}image.preserveAspect=aspect;image.raycastTarget=false;return image;}
        private static UnityEngine.UI.Button Button(Transform p,string name,float x,float y,float w,float h,int index)
        {var image=Image(p,name,x,y,w,h,index);image.raycastTarget=true;var button=image.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;image.gameObject.AddComponent<ButtonFeedback>();return button;}
        private static AvatarBackdropGraphic Backdrop(Transform p,string name,float x,float y,float w,float h)
        {var bg=Rect(p,name,x,y,w,h).gameObject.AddComponent<AvatarBackdropGraphic>();bg.raycastTarget=false;return bg;}
        private static FramedAvatarImage Portrait(Transform p,string name,Sprite sprite)
        {var image=Rect(p,name,0,0,1,1).gameObject.AddComponent<FramedAvatarImage>();var rect=image.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;image.Configure(skin);image.sprite=sprite;return image;}
        private static TMP_Text Text(Transform p,string name,float x,float y,float w,float h,string text,float size)
        {var label=Rect(p,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();label.font=font;label.text=text;label.richText=false;label.color=new Color32(0,27,151,255);label.fontSize=label.fontSizeMax=size;label.fontSizeMin=12;label.enableAutoSizing=true;label.textWrappingMode=TextWrappingModes.NoWrap;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;return label;}
        private static void Set(UnityEngine.Object target,string name,UnityEngine.Object value){var serialized=new SerializedObject(target);serialized.FindProperty(name).objectReferenceValue=value;serialized.ApplyModifiedPropertiesWithoutUndo();}
        private static void Import()
        {
            Texture2D Load(string file){var importer=(TextureImporter)AssetImporter.GetAtPath(Art+file);importer.textureType=TextureImporterType.Default;importer.textureShape=TextureImporterShape.Texture2D;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(Art+file);}
            var texture=Load("EditSheet.png");var lockTexture=Load("LockedTile.png");string path=Art+"EditSkin.asset";sheet=AssetDatabase.LoadAssetAtPath<SettingsSkinAssets>(path);if(sheet==null){sheet=ScriptableObject.CreateInstance<SettingsSkinAssets>();AssetDatabase.CreateAsset(sheet,path);}
            string[] names={"Header","Title","Close","Body","Preview","GoldFrame","NamePlate","Edit","TabActive","TabInactive","AvatarLabel","FramesLabel","BadgesLabel","NameLabel","Separator","ContentPlate","SelectedRim","IdleRim","Check","Save","SaveTitle","Lock"};
            Rect[] cells={new Rect(30,27,546,123),new Rect(597,43,464,91),new Rect(1101,32,110,113),new Rect(14,175,443,624),new Rect(470,191,518,118),new Rect(1006,160,182,179),new Rect(465,345,370,84),new Rect(1135,342,91,94),new Rect(461,449,152,75),new Rect(614,449,151,75),new Rect(777,463,105,42),new Rect(890,463,124,42),new Rect(1017,463,122,42),new Rect(1142,463,102,42),new Rect(474,544,752,20),new Rect(14,812,442,409),new Rect(1063,597,166,164),new Rect(1062,779,167,164),new Rect(1101,980,85,80),new Rect(492,1107,427,130),new Rect(980,1123,222,94),new Rect(503,508,234,291)};
            sheet.controls=new Sprite[names.Length];var all=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();for(int i=0;i<names.Length;i++){var sprite=all.FirstOrDefault(v=>v!=null&&v.name==names[i]);if(sprite==null){var source=i==21?lockTexture:texture;var c=cells[i];sprite=Sprite.Create(source,new Rect(c.x,source.height-c.y-c.height,c.width,c.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=names[i];AssetDatabase.AddObjectToAsset(sprite,sheet);}sheet.controls[i]=sprite;}
            material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/UI/ProfileProvided/Sheet.mat");EditorUtility.SetDirty(sheet);AssetDatabase.SaveAssets();
        }
    }
}
#endif

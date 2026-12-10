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
    [InitializeOnLoad] public static class CarJamProfileSetup
    {
        private const string Art = "Assets/Game/Art/UI/ProfileGenerated";
        private static TMP_FontAsset font, nameFont;
        private static HomeSkinAssets skin;
        private static Material titleType, orangeType, sheetMaterial;
        private static SettingsSkinAssets sheet;
        private const string Provided="Assets/Game/Art/UI/ProfileProvided/";
        private static readonly Color Cream = new Color32(255, 242, 215, 255), Navy = new Color32(0, 27, 151, 255);
        static CarJamProfileSetup()
        {
            EditorApplication.update += CheckRequest;
        }
        private static void CheckRequest()
        {
            string request = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library/CarJamProfile.apply.request");
            if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            File.Delete(request); Apply();
            File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library/CarJamProfile.applied.txt"), "Profile scene applied " + DateTime.UtcNow.ToString("O"));
        }
        [MenuItem("CarJam/UI/Apply Reference Profile")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play before saving Profile UI.");
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity");
            var root = GameObject.Find("Canvas").transform.Find("SafeArea/HomeDesign") as RectTransform;
            Rebuild(root);
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene); EditorSceneManager.SaveScene(root.gameObject.scene);
            AssetDatabase.SaveAssets(); Debug.Log("[CarJam][Profile] Reference layout, supplied sheet and shared Home avatar frame applied.");
        }
        public static void Rebuild(RectTransform root)
        {
            if (root == null) throw new InvalidOperationException("HomeDesign is required");
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");
            nameFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/ProfileNameFont.asset");
            skin = AssetDatabase.LoadAssetAtPath<HomeSkinAssets>("Assets/Game/Art/UI/HomeSkin/HomeSkin.asset");
            if (!AssetDatabase.IsValidFolder(Art)) AssetDatabase.CreateFolder("Assets/Game/Art/UI", "ProfileGenerated");
            ImportSheet();
            CarJamAvatarBounds.Refresh(skin);
            titleType = Type("Title", new Color32(3, 15, 44, 255), .16f);
            orangeType = Type("StatisticsTitle", new Color32(124, 36, 0, 255), .12f);
            var previous = root.Find("ProfileModal"); int order = previous != null ? previous.GetSiblingIndex() : root.childCount;
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var modal = Rect(root, "ProfileModal", 0, 0, 853, 1844); modal.SetSiblingIndex(order);
            var dim = Rect(modal, "ViewportDim", 0, 0, 853, 1844).gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, PopupBackdrop.RenderedOpacity(.8f)); dim.raycastTarget = true;
            var backdrop = modal.gameObject.AddComponent<PopupBackdrop>();
            var data = new SerializedObject(backdrop); data.FindProperty("backdrop").objectReferenceValue = dim; data.ApplyModifiedPropertiesWithoutUndo();
            var window = Rect(modal, "Window", 0, 0, 853, 1844);
            window.gameObject.AddComponent<CanvasGroup>();
            Surface(window, "Header", 0, 0, 853, 219, ProfileSurfaceGraphic.Style.Header, 52);
            Label(window, "Title", 190, 54, 470, 125, "Profile", 87, Cream, titleType);
            SymbolButton(window, "CloseButton", 714, 74, 106, 106, ProfileSymbolGraphic.Symbol.Close);
            var user = Surface(window, "UserCard", 8, 250, 837, 296, ProfileSurfaceGraphic.Style.SilverPanel, 65);
            var avatar = Surface(user, "Avatar", 40, 43, 205, 205, ProfileSurfaceGraphic.Style.GoldAvatar, 48);
            Surface(avatar, "Inset", 20, 20, 165, 165, ProfileSurfaceGraphic.Style.AvatarInset, 30);
            var art = Rect(avatar, "Art", 0, 0, 205, 205).gameObject.AddComponent<FramedAvatarImage>();
            art.Configure(skin); art.sprite = skin.homeAvatars[0];
            var overlay=Rect(avatar,"FrameOverlay",0,0,205,205).gameObject.AddComponent<ProfileAvatarFrameImage>();overlay.sprite=sheet.controls[3];overlay.material=sheetMaterial;overlay.raycastTarget=false;avatar.GetComponent<Image>().enabled=false;
            var name = Label(user, "Name", 267, 42, 314, 65, "Player", 47, Navy);
            name.font = nameFont != null ? nameFont : font; name.richText = false; name.alignment = TextAlignmentOptions.MidlineLeft;
            Symbol(user, "TeamIcon", 267, 110, 66, 64, ProfileSymbolGraphic.Symbol.Team);
            Label(user, "Team", 341, 113, 245, 58, "No team", 39, Navy).alignment = TextAlignmentOptions.MidlineLeft;
            Symbol(user, "Calendar", 265, 180, 65, 65, ProfileSymbolGraphic.Symbol.Calendar);
            Label(user, "Joined", 342, 180, 236, 65, "12/2026", 40, Navy).alignment = TextAlignmentOptions.MidlineLeft;
            var ribbon = Surface(user, "LevelRibbon", 590, -2, 204, 249, ProfileSurfaceGraphic.Style.LevelRibbon, 62);
            Label(ribbon, "Caption", 15, 35, 174, 55, "LEVEL", 37, new Color32(255, 211, 0, 255), orangeType);
            Label(ribbon, "Number", 15, 88, 174, 125, "1", 94, Cream, orangeType);
            SymbolButton(user, "EditButton", 27, 182, 82, 82, ProfileSymbolGraphic.Symbol.Edit);
            var stats = Surface(window, "StatsCard", 8, 568, 837, 505, ProfileSurfaceGraphic.Style.SilverPanel, 65);
            Surface(stats, "Inner", 22, 78, 793, 397, ProfileSurfaceGraphic.Style.InnerSilver, 55);
            var plate = Surface(stats, "TitlePlate", 131, 23, 575, 111, ProfileSurfaceGraphic.Style.OrangePlaque, 26);
            Label(plate, "Title", 12, 0, 551, 105, "General Statistics", 48, Cream, orangeType);
            Stat(stats, "FirstTry", 41, 374, "First-try wins", ProfileSymbolGraphic.Symbol.Target);
            Stat(stats, "Helps", 427, 369, "Helps given", ProfileSymbolGraphic.Symbol.Heart);
            window.gameObject.AddComponent<ProfileReferenceLayout>().Refresh();
            modal.gameObject.SetActive(false); SharedHomeFrame(root); root.GetComponent<HomeSkinLayout>()?.Refresh();
        }
        private static void Stat(RectTransform parent, string name, float x, float width, string caption, ProfileSymbolGraphic.Symbol symbol)
        {
            var tile = Surface(parent, name, x, 153, width, 181, ProfileSurfaceGraphic.Style.CreamTile, 43);
            Label(tile, "Label", 5, 4, width - 10, 64, caption, 38, Navy);
            Surface(tile, "ValuePlate", 103, 77, width - 134, 70, ProfileSurfaceGraphic.Style.GreenValue, 35);
            Symbol(tile, "Icon", symbol == ProfileSymbolGraphic.Symbol.Target ? 18 : 31, symbol == ProfileSymbolGraphic.Symbol.Target ? 62 : 66,
                symbol == ProfileSymbolGraphic.Symbol.Target ? 107 : 92, symbol == ProfileSymbolGraphic.Symbol.Target ? 107 : 92, symbol);
            Label(tile, "Value", 145, 65, width - 181, 88, "\u2014", 57, Navy);
        }
        private static Material Type(string name, Color stroke, float width)
        {
            string path = Art + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(font.material); AssetDatabase.CreateAsset(material, path); }
            material.EnableKeyword("UNDERLAY_ON"); material.EnableKeyword("OUTLINE_ON"); material.SetColor(ShaderUtilities.ID_OutlineColor, stroke);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, width); material.SetColor(ShaderUtilities.ID_UnderlayColor, stroke);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, .035f); material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -.35f);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, .06f); material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, .12f);
            EditorUtility.SetDirty(material); return material;
        }
        private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.gameObject.layer = 5;
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); return rect;
        }
        private static RectTransform Surface(Transform p,string name,float x,float y,float w,float h,ProfileSurfaceGraphic.Style style,float radius)
        {
            var rect=Rect(p,name,x,y,w,h);
            if(style==ProfileSurfaceGraphic.Style.AvatarInset){rect.gameObject.AddComponent<AvatarBackdropGraphic>();return rect;}
            int index=style==ProfileSurfaceGraphic.Style.Header?0:style==ProfileSurfaceGraphic.Style.SilverPanel?(name=="StatsCard"?2:1):style==ProfileSurfaceGraphic.Style.InnerSilver?2:style==ProfileSurfaceGraphic.Style.CreamTile?5:style==ProfileSurfaceGraphic.Style.OrangePlaque?4:style==ProfileSurfaceGraphic.Style.GoldAvatar?3:style==ProfileSurfaceGraphic.Style.LevelRibbon?6:7;
            if(style==ProfileSurfaceGraphic.Style.InnerSilver){rect.gameObject.SetActive(false);return rect;}
            Image image;
            if(index==3)image=rect.gameObject.AddComponent<ProfileAvatarFrameImage>();
            else image=rect.gameObject.AddComponent<Image>();
            image.sprite=sheet.controls[index];image.material=sheetMaterial;image.raycastTarget=false;return rect;
        }
        private static Image Symbol(Transform p,string name,float x,float y,float w,float h,ProfileSymbolGraphic.Symbol kind)
        {
            int index=kind==ProfileSymbolGraphic.Symbol.Close?8:kind==ProfileSymbolGraphic.Symbol.Edit?9:kind==ProfileSymbolGraphic.Symbol.Team?10:kind==ProfileSymbolGraphic.Symbol.Calendar?11:kind==ProfileSymbolGraphic.Symbol.Target?12:13;
            var image=Rect(p,name,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=sheet.controls[index];image.material=sheetMaterial;image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        private static void SharedHomeFrame(RectTransform root)
        {
            var button=root.Find("Header/ProfileButton").GetComponent<Button>();var rect=(RectTransform)button.transform;
            var old=button.GetComponent<HomeSurfaceGraphic>();if(old!=null)old.enabled=false;
            FitImage(button.transform.Find("Avatar"),skin.homeAvatars[0]);
            var previous=button.transform.Find("SharedProfileFrame");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var bg=button.transform.Find("SharedAvatarBackground");if(bg==null){bg=Rect(button.transform,"SharedAvatarBackground",0,0,1,1);bg.gameObject.AddComponent<AvatarBackdropGraphic>();}
            var background=(RectTransform)bg;background.anchorMin=background.anchorMax=background.pivot=new Vector2(.5f,.5f);background.anchoredPosition=Vector2.zero;background.sizeDelta=rect.sizeDelta*.76f;background.GetComponent<Graphic>().raycastTarget=false;background.SetAsFirstSibling();
            var frame=Rect(button.transform,"SharedProfileFrame",0,0,1,1);frame.anchorMin=frame.anchorMax=frame.pivot=new Vector2(.5f,.5f);frame.anchoredPosition=Vector2.zero;frame.sizeDelta=rect.sizeDelta;
            var image=frame.gameObject.AddComponent<ProfileAvatarFrameImage>();image.sprite=sheet.controls[3];image.material=sheetMaterial;image.raycastTarget=true;button.targetGraphic=image;
            FitEditAvatars(root);
        }
        private static FramedAvatarImage FitImage(Transform target, Sprite sprite)
        {
            var image=target.GetComponent<FramedAvatarImage>();
            if(image==null){var old=target.GetComponent<Image>();if(old!=null)UnityEngine.Object.DestroyImmediate(old);image=target.gameObject.AddComponent<FramedAvatarImage>();}
            var rect=(RectTransform)target;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,.5f);rect.offsetMin=rect.offsetMax=Vector2.zero;
            image.Configure(skin);image.sprite=sprite;return image;
        }
        internal static void FitEditAvatars(RectTransform root)
        {
            var edit=root.Find("EditModal/Window");if(edit==null)return;
            var avatar=edit.Find("Preview/Avatar");
            var graphic=avatar.GetComponent<HomeSurfaceGraphic>();if(graphic!=null)graphic.enabled=false;
            FitImage(avatar.Find("Art"),skin.homeAvatars[0]);
            if(avatar.Find("FrameBackground")==null)
            {
                var background=Rect(avatar,"FrameBackground",17,17,142,142);background.gameObject.AddComponent<ProfileSurfaceGraphic>().Configure(ProfileSurfaceGraphic.Style.AvatarInset,30);background.SetAsFirstSibling();
            }
            var previous=avatar.Find("FrameOverlay");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var frame=Rect(avatar,"FrameOverlay",0,0,176,176).gameObject.AddComponent<ProfileAvatarFrameImage>();frame.sprite=sheet.controls[3];frame.material=sheetMaterial;frame.raycastTarget=false;
            for(int i=0;i<9;i++)FitImage(edit.Find("AvatarContent/Avatar"+i+"/Art"),skin.homeAvatars[i]);
        }
        private static void ImportSheet()
        {
            string file=Provided+"ProfileSheet.png";AssetDatabase.ImportAsset(file);
            var importer=(TextureImporter)AssetImporter.GetAtPath(file);importer.textureType=TextureImporterType.Default;importer.textureShape=TextureImporterShape.Texture2D;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();
            string path=Provided+"Sheet.asset";sheet=AssetDatabase.LoadAssetAtPath<SettingsSkinAssets>(path);if(sheet==null){sheet=ScriptableObject.CreateInstance<SettingsSkinAssets>();AssetDatabase.CreateAsset(sheet,path);}
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(file); if(texture==null) throw new InvalidOperationException("Profile sheet texture not imported: "+file);
            string[] names={"Header","UserPanel","StatsPanel","AvatarFrame","StatisticsPlate","StatTile","Ribbon","ValuePlate","Close","Edit","Shield","Calendar","Target","Heart","ProfileTitle","StatisticsTitle","LevelCaption"};
            Rect[] cells={new Rect(22,14,822,138),new Rect(15,167,706,228),new Rect(15,410,664,359),new Rect(740,172,209,209),new Rect(697,416,447,96),new Rect(698,614,354,149),new Rect(1163,368,172,208),new Rect(1085,637,250,80),new Rect(1270,20,120,120),new Rect(1172,221,105,105),new Rect(1304,233,82,80),new Rect(1414,223,101,91),new Rect(148,784,141,127),new Rect(319,798,117,110),new Rect(891,26,313,97),new Rect(707,531,431,56),new Rect(1365,380,146,58)};
            sheet.controls=new Sprite[names.Length];var existing=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            for(int i=0;i<names.Length;i++){var sprite=existing.FirstOrDefault(v=>v!=null && v.name==names[i]);if(sprite==null){Rect c=cells[i];sprite=Sprite.Create(texture,new Rect(c.x,texture.height-c.y-c.height,c.width,c.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);if(sprite==null) throw new InvalidOperationException("Cannot create profile sprite "+names[i]+" from "+texture.width+"x"+texture.height);sprite.name=names[i];AssetDatabase.AddObjectToAsset(sprite,sheet);}sheet.controls[i]=sprite;}
            string materialPath=Provided+"Sheet.mat";sheetMaterial=AssetDatabase.LoadAssetAtPath<Material>(materialPath);if(sheetMaterial==null){sheetMaterial=new Material(Shader.Find("CarJam/UI/Profile Sheet"));AssetDatabase.CreateAsset(sheetMaterial,materialPath);}EditorUtility.SetDirty(sheet);AssetDatabase.SaveAssets();
        }
        private static void SymbolButton(Transform p, string name, float x, float y, float w, float h, ProfileSymbolGraphic.Symbol kind)
        {
            var image = Symbol(p, name, x, y, w, h, kind); image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = Color.white; colors.pressedColor = new Color(.85f, .89f, .94f); button.colors = colors;
            image.gameObject.AddComponent<ButtonFeedback>();
        }
        private static TMP_Text Label(Transform p, string name, float x, float y, float w, float h, string text, float size, Color color, Material material = null)
        {
            int artIndex=text=="Profile"?14:text=="General Statistics"?15:text=="LEVEL"?16:-1;
            if(artIndex>=0)
            {
                if(artIndex==14){x=276.5f;y=68;w=300;h=93;}
                if(artIndex==15){x=62.5f;y=25.5f;w=450;h=60;}
                var image=Rect(p,name,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=sheet.controls[artIndex];image.material=sheetMaterial;image.preserveAspect=true;image.raycastTarget=false;return null;
            }
            var label = Rect(p, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.color = color; label.fontSize = size;
            if (material != null)
            {
                label.fontSharedMaterial = material;
                label.enableVertexGradient = true;
                label.colorGradient = new VertexGradient(Color.white, Color.white, new Color32(244, 213, 167, 255), new Color32(244, 213, 167, 255));
            }
            label.enableAutoSizing = true; label.fontSizeMax = size; label.fontSizeMin = 12;
            label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Truncate;
            label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false; return label;
        }
    }
}
#endif

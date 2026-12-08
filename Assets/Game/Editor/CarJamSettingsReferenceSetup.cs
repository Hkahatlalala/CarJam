#if UNITY_EDITOR
using System.Linq;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace CarJamEditor
{
    public static class CarJamSettingsReferenceSetup
    {
        const string Art = "Assets/Game/Art/UI/HomeSkin/";
        static readonly Color Cream = new Color32(255,247,224,255), Navy = new Color32(5,27,75,255);
        public static void Apply(Canvas canvas, AudioSettingsPanel settings, RectTransform card)
        {
            if(Object.FindFirstObjectByType<GameManager>()!=null)
            {
                CarJamIngameSettingsSetup.ApplyScene(canvas,settings,card);
                return;
            }
            var skin = Import();
            foreach (Transform child in card.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            foreach (var effect in card.GetComponents<Shadow>()) Object.DestroyImmediate(effect);
            var entrance = card.GetComponent<PanelEntrance>(); if (entrance != null) Object.DestroyImmediate(entrance);
            var image = card.GetComponent<Image>(); if (image != null) { image.color = Color.clear; image.raycastTarget = false; }
            if (card.GetComponent<CanvasGroup>() == null) card.gameObject.AddComponent<CanvasGroup>();
            var layout = card.GetComponent<SettingsPanelLayout>() ?? card.gameObject.AddComponent<SettingsPanelLayout>();
            card.localScale = Vector3.one;
            var header = Top(card,"Header",new Vector2(853,225),0);
            Face(header,HomeSurfaceGraphic.Surface.SettingsHeader,30,false);
            Text(header,"Label","Settings",84,Cream,new Vector2(630,130),new Vector2(-20,-5),true);
            var close=AtlasButton(header,"CloseButton",skin.controls[0],new Vector2(116,116),new Vector2(334,-5),true);
            UnityEventTools.AddPersistentListener(close.onClick,settings.Close);

            var tray=Top(card,"AudioTray",new Vector2(750,270),278); Face(tray,HomeSurfaceGraphic.Surface.SettingsSilver,52,false);
            string[] labels={"Music","Sound","Vibration"}; string[] fields={"music","sound","vibration"};
            for(int i=0;i<3;i++)
            {
                float x=(i-1)*225;
                Text(tray,labels[i]+"Label",labels[i],45,Navy,new Vector2(220,62),new Vector2(x,89));
                var b=AtlasButton(tray,labels[i]+"Button",skin.controls[i+1],new Vector2(165,165),new Vector2(x,-25),false);
                var off=Rect(b.transform,"OffState",new Vector2(165,165),Vector2.zero);
                var state=off.gameObject.AddComponent<Image>();state.sprite=skin.offStates[i];state.preserveAspect=true;state.raycastTarget=false;
                Set(settings,fields[i]+"Button",b);Set(settings,fields[i]+"Off",off.gameObject);
            }
            var social=Top(card,"SocialTray",new Vector2(750,290),575); Face(social,HomeSurfaceGraphic.Surface.SettingsSilver,52,false);
            Icon(social,"Bell",skin.icons[4],new Vector2(78,78),new Vector2(-292,79));
            Text(social,"NotificationsLabel","Notifications",46,Navy,new Vector2(355,70),new Vector2(-90,79));
            var notification=PlainButton(social,"NotificationsButton",new Vector2(230,86),new Vector2(211,79));
            Face(notification.transform,HomeSurfaceGraphic.Surface.Charcoal,43,true);
            var knob=Rect(notification.transform,"Knob",new Vector2(72,72),new Vector2(-71,0));Face(knob,HomeSurfaceGraphic.Surface.Selected,36,false);
            var status=Text(notification.transform,"Status","Off",42,Cream,new Vector2(125,64),new Vector2(36,0),true);
            Set(settings,"notificationsButton",notification);Set(settings,"notificationKnob",knob);Set(settings,"notificationLabel",status);
            var line=Rect(social,"Divider",new Vector2(670,4),new Vector2(0,17));line.gameObject.AddComponent<Image>().color=new Color32(111,119,139,255);
            Utility(social,"GroupButton",skin.controls[4],new Vector2(340,94),new Vector2(-178,-65),settings);
            Utility(social,"FollowButton",skin.controls[5],new Vector2(340,94),new Vector2(178,-65),settings);
            UtilityTop(card,"LanguageButton",skin.controls[6],new Vector2(660,146),886,settings);
            var save=AtlasButton(card,"SaveProgressButton",skin.controls[7],new Vector2(660,146),new Vector2(0,935-1040-73),false);Set(settings,"saveButton",save);
            UtilityTop(card,"TermsButton",skin.controls[8],new Vector2(660,140),1197,settings);
            Utility(card,"MailButton",skin.controls[10],new Vector2(340,102),new Vector2(-180,935-1357-51),settings);
            Utility(card,"SupportButton",skin.controls[11],new Vector2(340,102),new Vector2(180,935-1357-51),settings);
            foreach(string field in new[]{"soundToggle","sfxSlider","musicSlider","sfxValue","musicValue","resetConfirmationPanel"})Set(settings,field,null);
            var old=canvas.transform.Find("ResetProgressOverlay");if(old!=null)Object.DestroyImmediate(old.gameObject);
            var controller=Object.FindFirstObjectByType<HomeScreenController>();if(controller!=null)Set(controller,"resetConfirmationPanel",null);
            layout.Refresh();
        }
        static SettingsSkinAssets Import()
        {
            string path=Art+"SettingsSkin.asset";
            var skin=AssetDatabase.LoadAssetAtPath<SettingsSkinAssets>(path);
            if(skin==null){skin=ScriptableObject.CreateInstance<SettingsSkinAssets>();AssetDatabase.CreateAsset(skin,path);}
            Sprite Slice(string file,string name,int x,int top,int w,int h)
            {
                string asset=Art+file;var imp=(TextureImporter)AssetImporter.GetAtPath(asset);
                if(imp==null)throw new System.IO.FileNotFoundException(asset);
                if(imp.textureType!=TextureImporterType.Default||imp.npotScale!=TextureImporterNPOTScale.None||imp.textureCompression!=TextureImporterCompression.Uncompressed||imp.mipmapEnabled||imp.maxTextureSize<4096||!imp.alphaIsTransparency){imp.textureType=TextureImporterType.Default;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.mipmapEnabled=false;imp.alphaIsTransparency=true;imp.maxTextureSize=4096;imp.npotScale=TextureImporterNPOTScale.None;imp.SaveAndReimport();}
                var existing=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s=>s.name==name);
                if(existing!=null)return existing;
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(asset);var sprite=Sprite.Create(tex,new Rect(x,tex.height-top-h,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,skin);return sprite;
            }
            int[][] iconRects={new[]{107,118,202,202},new[]{424,93,231,237},new[]{754,101,272,228},new[]{1090,95,292,236},new[]{85,414,244,268},new[]{409,429,267,224},new[]{760,419,257,259},new[]{1094,430,276,237},new[]{61,744,274,272},new[]{424,750,245,246},new[]{749,773,278,209},new[]{1083,742,311,273}};
            skin.icons=iconRects.Select((a,i)=>Slice("SettingsIconsHD.png","SettingsIcon"+i,a[0],a[1],a[2],a[3])).ToArray();
            skin.offStates=Enumerable.Range(0,3).Select(i=>Slice("SettingsOffStates.png","SettingsOff"+i,new[]{109,793,1475}[i],73, i==1?587:588,578)).ToArray();
            // The supplied atlas has an opaque sheet background. A rounded UI stencil trims
            // only the outside corners at runtime; original bitmap pixels remain byte-exact.
            int[][] r={new[]{164,35,205,209},new[]{486,30,222,214},new[]{812,30,225,214},new[]{1142,30,226,214},new[]{92,282,658,174},new[]{781,282,665,174},new[]{80,485,671,155},new[]{777,485,678,155},new[]{125,665,672,146},new[]{904,663,429,150},new[]{91,835,653,165},new[]{782,834,665,166}};
            skin.controls=r.Select((a,i)=>Slice("SettingsControlsAtlas.png","SettingsControl"+i,a[0],a[1],a[2],a[3])).ToArray();
            EditorUtility.SetDirty(skin);AssetDatabase.SaveAssets();return skin;
        }
        static void UtilityTop(Transform p,string n,Sprite s,Vector2 size,float top,AudioSettingsPanel settings)=>Utility(p,n,s,size,new Vector2(0,935-top-size.y*.5f),settings);
        static void Utility(Transform p,string n,Sprite s,Vector2 size,Vector2 pos,AudioSettingsPanel settings){var b=AtlasButton(p,n,s,size,pos,false);UnityEventTools.AddPersistentListener(b.onClick,settings.PressUtility);}
        static Button AtlasButton(Transform p,string n,Sprite sprite,Vector2 size,Vector2 pos,bool circle)
        {
            var b=PlainButton(p,n,size,pos);var mask=Rect(b.transform,"OnState",size,Vector2.zero);
            var face=mask.gameObject.AddComponent<HomeSurfaceGraphic>();face.Configure(HomeSurfaceGraphic.Surface.Cream,circle||size.x>size.y*2?size.y*.5f:Mathf.Min(size.x,size.y)*.29f);face.raycastTarget=false;
            var stencil=mask.gameObject.AddComponent<Mask>();stencil.showMaskGraphic=false;
            Icon(mask,"Artwork",sprite,size,Vector2.zero);return b;
        }
        static Button PlainButton(Transform p,string n,Vector2 size,Vector2 pos){var r=Rect(p,n,size,pos);var hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=hit;b.transition=Selectable.Transition.None;b.navigation=new Navigation{mode=Navigation.Mode.None};r.gameObject.AddComponent<ButtonFeedback>();return b;}
        static void Icon(Transform p,string n,Sprite s,Vector2 size,Vector2 pos){var r=Rect(p,n,size,pos);var i=r.gameObject.AddComponent<Image>();i.sprite=s;i.preserveAspect=false;i.raycastTarget=false;}
        static RectTransform Top(Transform p,string n,Vector2 size,float top)=>Rect(p,n,size,new Vector2(0,935-top-size.y*.5f));
        static RectTransform Rect(Transform p,string n,Vector2 size,Vector2 pos){var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.gameObject.layer=5;r.SetParent(p,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.sizeDelta=size;r.anchoredPosition=pos;return r;}
        static void Face(Transform p,HomeSurfaceGraphic.Surface kind,float radius,bool rim){var r=Rect(p,"Surface",Vector2.zero,Vector2.zero);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;var f=r.gameObject.AddComponent<HomeSurfaceGraphic>();f.Configure(kind,radius,rim);f.raycastTarget=false;}
        static TMP_Text Text(Transform p,string n,string value,float size,Color color,Vector2 dimensions,Vector2 pos,bool outline=false){var r=Rect(p,n,dimensions,pos);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");t.text=value;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=20;t.fontSizeMax=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;if(outline)CarJamGameplaySkinSetup.Outline(t,.08f);return t;}
        static void Set(Object o,string field,Object value){var s=new SerializedObject(o);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    }
}
#endif

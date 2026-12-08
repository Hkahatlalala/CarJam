#if UNITY_EDITOR
using System;
using System.Linq;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace CarJamEditor
{
    public static class CarJamGameplaySkinSetup
    {
        static readonly Color Navy=new Color32(0,52,145,255),Cream=new Color32(255,247,224,255);
        [MenuItem("CarJam/UI/Apply Matching Gameplay Popups")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play first.");
            EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");ApplyScene(GameObject.Find("Canvas").GetComponent<Canvas>());
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        }
        public static void ApplyScene(Canvas canvas)
        {
            StyleShared(canvas);
            foreach(string name in new[]{"Win","Lose","SettingsOverlay","ResetProgressOverlay"}){var overlay=canvas.transform.Find(name)?.GetComponent<Image>();if(overlay!=null)overlay.color=new Color(0,.025f,.04f,.72f);}
            var win=canvas.transform.Find("Win/WinCard");Face(win,HomeSurfaceGraphic.Surface.Silver,58);Heading(win,"LEVEL COMPLETE",350,HomeSurfaceGraphic.Surface.Blue);
            var lose=canvas.transform.Find("Lose/OutcomeSafeArea/LoseCard");if(lose!=null){Face(lose,HomeSurfaceGraphic.Surface.Silver,58);Heading(lose,"Time's up",310,HomeSurfaceGraphic.Surface.Orange);var title=lose.Find("LoseTitle");if(title!=null)title.gameObject.SetActive(false);}
            Debug.Log("[CarJam][GameplaySkin] Matching Settings/Win/Lose popups. Gameplay HUD, hearts, timer, RUN and booster visuals are unchanged.");
        }
        public static void StyleShared(Canvas canvas)
        {
            var state=canvas.GetComponent<ImportedUiSkinState>()??canvas.gameObject.AddComponent<ImportedUiSkinState>();
            foreach(var card in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if(card==null)continue;string name=card.name;
                if(name=="SettingsCard"||name=="ResetProgressCard")Face(card,HomeSurfaceGraphic.Surface.Silver,58);
                if(name=="SettingsCard")Heading(card,"Settings",((RectTransform)card).rect.height*.5f-75,HomeSurfaceGraphic.Surface.Blue);
                if(name=="ResetProgressCard"){Heading(card,"Reset progress?",310,HomeSurfaceGraphic.Surface.Blue);var title=card.Find("ResetTitle");if(title!=null)title.gameObject.SetActive(false);}
            }
            var settings=canvas.transform.Find("SettingsOverlay/SettingsCard");
            if(settings!=null)
            {
                var title=settings.Find("Title");if(title!=null)title.gameObject.SetActive(false);
                foreach(var image in settings.GetComponentsInChildren<Image>(true).ToArray())
                {
                    if(image==null)continue;
                    if(image.name=="SoundRow"||image.name=="Surface"||image.name=="ValueBadge"||image.name=="Track"||image.name=="Handle")Face(image.transform,image.name=="ValueBadge"?HomeSurfaceGraphic.Surface.Blue:HomeSurfaceGraphic.Surface.Cream,image.name=="Handle"?28:25);
                    if(image.name=="Fill")Face(image.transform,HomeSurfaceGraphic.Surface.Green,10);
                    if(image.name=="SoundToggle")Face(image.transform,HomeSurfaceGraphic.Surface.Green,28);
                }
                foreach(var text in settings.GetComponentsInChildren<TMP_Text>(true)){text.color=text.name=="Value"||Ancestor(text.transform,"ImportedHeading")?Cream:Navy;}
            }
            foreach(var button in canvas.GetComponentsInChildren<Button>(true))
            {
                if(button.transform.Find("ImportedSurface")!=null||button.name=="RunButton")continue;
                bool inside=Ancestor(button.transform,"SettingsOverlay")||Ancestor(button.transform,"ResetProgressOverlay")||Ancestor(button.transform,"Win")||Ancestor(button.transform,"Lose");
                if(!inside)continue;
                bool secondary=button.name=="ReturnHomeButton"||button.name=="CancelResetButton";
                Face(button.transform,secondary?HomeSurfaceGraphic.Surface.Blue:HomeSurfaceGraphic.Surface.Green,42,true);
                foreach(var label in button.GetComponentsInChildren<TMP_Text>(true)){label.color=Cream;Outline(label,.1f);}
            }
        }
        static bool Ancestor(Transform node,string name){for(var p=node;p!=null;p=p.parent)if(p.name==name)return true;return false;}
        static HomeSurfaceGraphic Face(Transform target,HomeSurfaceGraphic.Surface style,float radius,bool rim=false)
        {
            var old=target.Find("ImportedSurface");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            var image=target.GetComponent<Image>();if(image!=null)image.color=Color.clear;
            var r=Stretch(target,"ImportedSurface");r.SetAsFirstSibling();var face=r.gameObject.AddComponent<HomeSurfaceGraphic>();face.Configure(style,radius,rim);face.raycastTarget=false;
            var shadow=target.GetComponent<Shadow>();if(shadow!=null)UnityEngine.Object.DestroyImmediate(shadow);return face;
        }
        static RectTransform Stretch(Transform parent,string name)
        {
            var root=new GameObject(name,typeof(RectTransform));root.layer=5;var r=root.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        static void Heading(Transform parent,string text,float y,HomeSurfaceGraphic.Surface style)
        {
            var previous=parent.Find("ImportedHeading");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var r=Stretch(parent,"ImportedHeading");r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(748,104);r.anchoredPosition=new Vector2(0,y);var face=r.gameObject.AddComponent<HomeSurfaceGraphic>();face.Configure(style,49);face.raycastTarget=false;
            var label=Stretch(r,"Label").gameObject.AddComponent<TextMeshProUGUI>();label.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");label.text=text;label.fontSize=52;label.color=Cream;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;Outline(label,.1f);
        }
        public static void Outline(TMP_Text label,float width)
        {
            string path="Assets/Game/Art/UI/HomeSkin/"+(width>.08f?"RaisedTypeStrong.mat":"RaisedTypeSoft.mat");
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                material=new Material(label.font.material);material.name=width>.08f?"Raised Type Strong":"Raised Type Soft";
                material.SetFloat("_OutlineWidth",width>.08f?.08f:.04f);material.SetColor("_OutlineColor",new Color32(45,34,24,220));
                material.EnableKeyword("UNDERLAY_ON");material.SetColor("_UnderlayColor",new Color32(47,30,16,150));material.SetFloat("_UnderlayOffsetX",0);material.SetFloat("_UnderlayOffsetY",-1.1f);material.SetFloat("_UnderlaySoftness",.15f);
                AssetDatabase.CreateAsset(material,path);
            }
            label.fontSharedMaterial=material;
        }
        static void Set(UnityEngine.Object target,string name,UnityEngine.Object value){var data=new SerializedObject(target);data.FindProperty(name).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
    }
}
#endif

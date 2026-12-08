#if UNITY_EDITOR
using System;
using System.Linq;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace CarJamEditor
{
    [InitializeOnLoad]
    public static class CarJamPopupThemeSetup
    {
        static readonly Color Cream=new Color32(255,247,224,255),Navy=new Color32(0,70,155,255);
        static CarJamPopupThemeSetup(){EditorApplication.delayCall+=()=>{string p=System.IO.Path.Combine(Application.dataPath,"../Library/CarJamPopupTheme.apply.request");if(System.IO.File.Exists(p)&&!EditorApplication.isPlayingOrWillChangePlaymode){System.IO.File.Delete(p);Apply();}};}
        [MenuItem("CarJam/UI/Apply Settings And Popup Theme")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play first");
            foreach(string scene in new[]{"HomeScreen","MainGame"}){var s=EditorSceneManager.OpenScene("Assets/Game/Scenes/"+scene+".unity");ApplyScene(GameObject.Find("Canvas").GetComponent<Canvas>());EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);}
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity");Debug.Log("[CarJam][PopupTheme] Settings/X/cheat reset and shared 80% black popup backgrounds applied. HUD untouched.");
        }
        public static void ApplyScene(Canvas canvas)
        {
            var settings=canvas.GetComponent<AudioSettingsPanel>();var card=canvas.transform.Find("SettingsOverlay/SettingsCard");
            if(settings!=null&&card!=null)
            {
                CarJamSettingsReferenceSetup.Apply(canvas, settings, (RectTransform)card);
            }
            var cheat=canvas.GetComponentInChildren<CheatMenuController>(true);
            if(cheat!=null)
            {
                var menu=cheat.transform.Find("CheatMenuOverlay/SafeArea/CheatMenuCard");Place((RectTransform)menu,new Vector2(790,900),Vector2.zero);Face(menu,HomeSurfaceGraphic.Surface.Cream,50);
                string[] names={"Title","HeartsSummary","LevelRange","LevelInput","Jump","WinLevel","InfiniteHearts","Message"};float[] ys={360,275,210,130,130,10,-110,-345};
                for(int i=0;i<names.Length;i++){var item=menu.Find(names[i]) as RectTransform;if(item!=null)item.anchoredPosition=new Vector2(item.anchoredPosition.x,ys[i]);}
                var reset=Button(menu,"ResetProgress","Reset Progress",HomeSurfaceGraphic.Surface.Orange,new Vector2(660,90),new Vector2(0,-230));Set(cheat,"resetProgress",reset);
                var close=menu.Find("Close");Place((RectTransform)close,new Vector2(90,90),new Vector2(375,430));Face(close,HomeSurfaceGraphic.Surface.Red,45);Cross(close);
                var pass=cheat.transform.Find("PasswordOverlay/SafeArea/PasswordCard");Face(pass,HomeSurfaceGraphic.Surface.Cream,46);var cancel=pass.Find("Cancel");Place((RectTransform)cancel,new Vector2(90,90),new Vector2(375,195));Face(cancel,HomeSurfaceGraphic.Surface.Red,45);Cross(cancel);
                var submit=pass.Find("Submit");Place((RectTransform)submit,new Vector2(400,85),new Vector2(0,-139));
                foreach(var button in cheat.GetComponentsInChildren<Button>(true))
                {
                    if(button.name=="CheatTab"||button==reset||button.transform==close||button.transform==cancel)continue;
                    Face(button.transform,HomeSurfaceGraphic.Surface.Green,36);foreach(var t in button.GetComponentsInChildren<TMP_Text>())t.color=Cream;
                }
                foreach(var t in cheat.GetComponentsInChildren<TMP_Text>(true))if(t.name=="Title"){t.color=Navy;t.fontSize=52;}
            }
            foreach(var node in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if(!new[]{"SettingsOverlay","Win","Lose","ProfileModal","EditModal","NoticeModal","PasswordOverlay","CheatMenuOverlay"}.Contains(node.name))continue;
                var dim=node.Find("ViewportDim")?.GetComponent<Image>()??node.GetComponent<Image>();if(dim==null)continue;
                if(dim.transform!=node&&node.GetComponent<Image>()!=null)node.GetComponent<Image>().color=Color.clear;
                dim.color=new Color(0,0,0,PopupBackdrop.RenderedOpacity(PopupBackdrop.DisplayOpacity));dim.raycastTarget=true;var modal=node.GetComponent<PopupBackdrop>()??node.gameObject.AddComponent<PopupBackdrop>();Set(modal,"backdrop",dim);
            }
        }
        static void Remove(Transform p,string n){var t=p.Find(n);if(t!=null)UnityEngine.Object.DestroyImmediate(t.gameObject);}
        static RectTransform Rect(Transform p,string n,Vector2 size,Vector2 pos){var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.gameObject.layer=5;r.SetParent(p,false);Place(r,size,pos);return r;}
        static void Place(RectTransform r,Vector2 size,Vector2 pos){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.sizeDelta=size;r.anchoredPosition=pos;}
        static void Face(Transform p,HomeSurfaceGraphic.Surface kind,float radius)
        {
            Remove(p,"ImportedSurface");var image=p.GetComponent<Image>();if(image!=null)image.color=Color.clear;
            var r=Rect(p,"ImportedSurface",Vector2.zero,Vector2.zero);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.SetAsFirstSibling();var f=r.gameObject.AddComponent<HomeSurfaceGraphic>();f.Configure(kind,radius,radius>10);f.raycastTarget=false;
        }
        static Button Button(Transform p,string n,string text,HomeSurfaceGraphic.Surface kind,Vector2 size,Vector2 pos)
        {
            Remove(p,n);var r=Rect(p,n,size,pos);var hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=hit;b.transition=Selectable.Transition.None;r.gameObject.AddComponent<ButtonFeedback>();Face(r,kind,size.y*.5f);if(text!="")Text(r,"Label",text,36,Cream,size-new Vector2(30,8),Vector2.zero);return b;
        }
        static void Cross(Transform p)
        {
            Remove(p,"Label");Remove(p,"TopEdge");Remove(p,"X1");Remove(p,"X2");
            foreach(int dir in new[]{-1,1}){var r=Rect(p,dir<0?"X1":"X2",new Vector2(11,43),Vector2.zero);r.localRotation=Quaternion.Euler(0,0,dir*45);var i=r.gameObject.AddComponent<Image>();i.color=Cream;i.raycastTarget=false;}
        }
        static void Text(Transform p,string n,string text,float size,Color color,Vector2 dimensions,Vector2 pos){var r=Rect(p,n,dimensions,pos);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");t.text=text;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=12;t.fontSizeMax=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;CarJamGameplaySkinSetup.Outline(t,.04f);}
        static void Set(UnityEngine.Object o,string field,UnityEngine.Object value){var s=new SerializedObject(o);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    }
}
#endif

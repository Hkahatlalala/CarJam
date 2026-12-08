#if UNITY_EDITOR
using System;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CarJamEditor
{
    public static class CarJamHudSetup
    {
        static readonly Color Navy=new Color32(28,58,87,255),Cream=new Color32(255,251,239,255),Mint=new Color32(38,195,160,255);
        static Sprite Rounded=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/PanelRounded.png");
        [MenuItem("CarJam/UI/Apply HUD and Time Stars")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            var scene=EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            Canvas canvas=UnityEngine.Object.FindFirstObjectByType<Canvas>();
            canvas.GetComponent<CanvasScaler>().matchWidthOrHeight=0f;
            Transform header=canvas.transform.Find("SafeArea/GameplayHUD/Header"),footer=canvas.transform.Find("SafeArea/GameplayHUD/Footer");
            var h=(RectTransform)header;h.sizeDelta=new Vector2(0,284);
            header.GetComponent<Image>().color=new Color32(226,240,238,255);
            header.GetComponent<Image>().raycastTarget=true;
            footer.GetComponent<Image>().raycastTarget=true;
            var refs=new SerializedObject(canvas.GetComponent<GameplayPolish>());
            TMP_Text count=refs.FindProperty("arrivals").objectReferenceValue as TMP_Text;
            count.transform.SetParent(header,false);
            var target=Card("FinishedTarget",header,new Vector2(300,126),new Vector2(32,-24),new Vector2(0,1),new Vector2(0,1),Cream);
            target.anchorMax=new Vector2(.32f,1);target.sizeDelta=new Vector2(-48,126);
            var carIcon=Icon("CarCheck",target,HudIconKind.Car,new Vector2(92,92),Vector2.zero);carIcon.rectTransform.anchorMin=carIcon.rectTransform.anchorMax=new Vector2(.18f,.5f);
            count.transform.SetParent(target,false);Place(count.rectTransform,new Vector2(174,76),new Vector2(40,15),new Vector2(.5f,.5f),new Vector2(.5f,.5f));
            count.fontSize=64;count.enableAutoSizing=true;count.fontSizeMin=44;count.fontSizeMax=64;count.alignment=TextAlignmentOptions.Center;count.text="0/1";
            count.rectTransform.anchorMin=new Vector2(.36f,.5f);count.rectTransform.anchorMax=new Vector2(.98f,.5f);count.rectTransform.sizeDelta=new Vector2(0,76);count.rectTransform.anchoredPosition=new Vector2(0,15);
            var caption=Text("FinishedCaption",target,"FINISHED",22,new Vector2(168,28),new Vector2(40,-39));
            caption.rectTransform.anchorMin=new Vector2(.36f,.5f);caption.rectTransform.anchorMax=new Vector2(.98f,.5f);caption.rectTransform.sizeDelta=new Vector2(0,28);caption.rectTransform.anchoredPosition=new Vector2(0,-39);
            var badge=(RectTransform)header.Find("LevelBadge");Place(badge,new Vector2(300,126),new Vector2(0,-24),new Vector2(.5f,1),new Vector2(.5f,1));
            badge.GetComponent<Image>().color=Navy;
            badge.anchorMin=new Vector2(.35f,1);badge.anchorMax=new Vector2(.65f,1);badge.sizeDelta=new Vector2(-16,126);
            TMP_Text level=header.Find("LevelLabel")?.GetComponent<TMP_Text>()??badge.GetComponentInChildren<TMP_Text>(true);
            level.transform.SetParent(badge,false);Place(level.rectTransform,new Vector2(280,68),new Vector2(0,20),new Vector2(.5f,.5f),new Vector2(.5f,.5f));
            level.fontSize=48;level.fontSizeMin=38;level.fontSizeMax=48;level.enableAutoSizing=true;level.alignment=TextAlignmentOptions.Center;level.color=Cream;
            level.rectTransform.anchorMin=new Vector2(0,.5f);level.rectTransform.anchorMax=new Vector2(1,.5f);level.rectTransform.sizeDelta=new Vector2(-20,68);
            var settings=(RectTransform)header.Find("SettingsButton");Place(settings,new Vector2(190,126),new Vector2(-32,-24),new Vector2(1,1),new Vector2(1,1));
            settings.GetComponent<Image>().color=Mint;
            settings.anchorMin=new Vector2(.79f,1);settings.anchorMax=Vector2.one;settings.sizeDelta=new Vector2(-48,126);
            TMP_Text settingsText=settings.GetComponentInChildren<TMP_Text>(true);
            Place(settingsText.rectTransform,new Vector2(170,36),new Vector2(0,-35),new Vector2(.5f,.5f),new Vector2(.5f,.5f));
            settingsText.fontSize=28;settingsText.fontSizeMin=26;settingsText.fontSizeMax=28;
            Icon("Gear",settings,HudIconKind.Gear,new Vector2(54,54),new Vector2(0,17));
            var timer=(RectTransform)header.Find("TimerDisplay");
            timer.anchorMin=new Vector2(0,1);timer.anchorMax=Vector2.one;timer.pivot=new Vector2(.5f,1);timer.sizeDelta=new Vector2(-64,104);timer.anchoredPosition=new Vector2(0,-168);
            timer.GetComponent<Image>().color=Color.clear;
            var shadow=timer.GetComponent<Shadow>();if(shadow!=null)UnityEngine.Object.DestroyImmediate(shadow);
            var timerText=timer.Find("TimerLabel").GetComponent<TMP_Text>();
            Place(timerText.rectTransform,new Vector2(202,76),new Vector2(0,-25),new Vector2(1,1),new Vector2(1,.5f));
            timerText.fontSize=60;timerText.fontSizeMin=48;timerText.fontSizeMax=60;timerText.enableAutoSizing=true;timerText.alignment=TextAlignmentOptions.Center;
            Transform old=timer.Find("TimeTrack");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            var track=Card("TimeTrack",timer,Vector2.zero,Vector2.zero,new Vector2(0,1),new Vector2(0,1),Navy);
            track.anchorMax=Vector2.one;track.sizeDelta=new Vector2(-224,40);track.anchoredPosition=Vector2.zero;
            var fillRect=Rect("TimeFill",track,new Vector2(-10,-10),Vector2.zero);fillRect.anchorMin=Vector2.zero;fillRect.anchorMax=Vector2.one;
            var fill=fillRect.gameObject.AddComponent<Image>();fill.sprite=Rounded;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.raycastTarget=false;
            var barStars=new HudIconGraphic[3];float[] marks={.1f,.5f,.7f};
            for(int i=0;i<3;i++)
            {
                var tick=Card("Threshold"+i,track,new Vector2(4,16),new Vector2(0,-8),new Vector2(marks[i],0),new Vector2(.5f,1),Navy);
                barStars[i]=Icon("TimeStar"+i,track,HudIconKind.Star,new Vector2(44,44),new Vector2(0,-28));
                barStars[i].rectTransform.anchorMin=barStars[i].rectTransform.anchorMax=new Vector2(marks[i],0);
            }
            ((RectTransform)footer).sizeDelta=new Vector2(0,216);
            TMP_Text brand=header.Find("Brand")?.GetComponent<TMP_Text>()??badge.Find("Brand").GetComponent<TMP_Text>();
            brand.transform.SetParent(badge,false);Place(brand.rectTransform,new Vector2(280,38),new Vector2(0,-34),new Vector2(.5f,.5f),new Vector2(.5f,.5f));
            brand.fontSize=24;brand.fontSizeMin=20;brand.fontSizeMax=24;brand.enableAutoSizing=true;brand.color=Cream;brand.alignment=TextAlignmentOptions.Center;
            brand.rectTransform.anchorMin=new Vector2(0,.5f);brand.rectTransform.anchorMax=new Vector2(1,.5f);brand.rectTransform.sizeDelta=new Vector2(-16,38);
            var tray=Rect("BoosterTray",footer,new Vector2(-48,140),new Vector2(32,28));tray.anchorMin=Vector2.zero;tray.anchorMax=new Vector2(.42f,0);tray.pivot=Vector2.zero;
            var layout=tray.gameObject.AddComponent<HorizontalLayoutGroup>();layout.spacing=12;layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandWidth=layout.childForceExpandHeight=true;
            for(int i=0;i<3;i++)
            {
                var slot=Card("LockedBooster"+(i+1),tray,new Vector2(110,140),Vector2.zero,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Color32(203,215,218,255));
                slot.gameObject.AddComponent<LayoutElement>().flexibleWidth=1f;
                var button=slot.gameObject.AddComponent<Button>();button.targetGraphic=slot.GetComponent<Image>();button.interactable=false;button.navigation=new Navigation{mode=Navigation.Mode.None};
                Icon("Lock",slot,HudIconKind.Lock,new Vector2(62,62),Vector2.zero);
            }
            var run=(RectTransform)footer.Find("RunButton");Place(run,new Vector2(600,140),new Vector2(-32,28),new Vector2(1,0),new Vector2(1,0));
            run.anchorMin=new Vector2(.42f,0);run.anchorMax=new Vector2(1,0);run.pivot=new Vector2(1,0);run.sizeDelta=new Vector2(-48,140);
            run.GetComponent<Image>().color=Mint;
            var runText=run.GetComponentInChildren<TMP_Text>(true);runText.fontSize=48;runText.fontSizeMax=48;runText.fontSizeMin=30;runText.enableAutoSizing=true;
            runText.text="RUN";
            runText.rectTransform.offsetMin=new Vector2(96,6);runText.rectTransform.offsetMax=new Vector2(-16,-6);
            var play=Icon("PlayIcon",run,HudIconKind.Play,new Vector2(54,54),new Vector2(54,0));play.color=Cream;play.rectTransform.anchorMin=play.rectTransform.anchorMax=new Vector2(0,.5f);
            Transform shine=run.Find("TopEdge");if(shine!=null){var sr=(RectTransform)shine;sr.anchorMin=new Vector2(0,.5f);sr.anchorMax=new Vector2(1,.5f);sr.sizeDelta=new Vector2(-96,4);}
            var win=canvas.transform.Find("Win/WinCard");
            Transform seal=win.Find("VictorySeal");if(seal!=null)seal.gameObject.SetActive(false);
            var winStars=new HudIconGraphic[3];
            for(int i=0;i<3;i++)winStars[i]=Icon("ResultStar"+i,win,HudIconKind.Star,new Vector2(124,124),new Vector2((i-1)*154,218+(i==1?16:0)));
            var polish=canvas.GetComponent<GameplayPolish>();Set(polish,"arrivals",count);Set(polish,"timerFill",fill);Set(polish,"timerFace",timerText.rectTransform);
            Array(polish,"timeStars",barStars);Array(polish,"winStars",winStars);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            CarJamHudRefineSetup.Apply();
            Debug.Log("[CarJam][HUD] Target/level/settings, full time bar and 70/50/10 remaining-time stars applied; 0 stars never blocks victory.");
        }
        static void Place(RectTransform rect,Vector2 size,Vector2 position,Vector2 anchor,Vector2 pivot)
        {rect.anchorMin=rect.anchorMax=anchor;rect.pivot=pivot;rect.sizeDelta=size;rect.anchoredPosition=position;}
        static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {
            Transform old=parent.Find(name);if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.gameObject.layer=parent.gameObject.layer;r.SetParent(parent,false);r.sizeDelta=size;r.anchoredPosition=position;return r;
        }
        static RectTransform Card(string name,Transform parent,Vector2 size,Vector2 position,Vector2 anchor,Vector2 pivot,Color color)
        {var r=Rect(name,parent,size,position);Place(r,size,position,anchor,pivot);var image=r.gameObject.AddComponent<Image>();image.sprite=Rounded;image.type=Image.Type.Sliced;image.color=color;image.raycastTarget=false;return r;}
        static HudIconGraphic Icon(string name,Transform parent,HudIconKind kind,Vector2 size,Vector2 position)
        {var graphic=Rect(name,parent,size,position).gameObject.AddComponent<HudIconGraphic>();graphic.raycastTarget=false;var data=new SerializedObject(graphic);data.FindProperty("kind").enumValueIndex=(int)kind;data.ApplyModifiedPropertiesWithoutUndo();return graphic;}
        static TMP_Text Text(string name,Transform parent,string value,float fontSize,Vector2 size,Vector2 position)
        {var t=Rect(name,parent,size,position).gameObject.AddComponent<TextMeshProUGUI>();t.text=value;t.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");t.fontSize=fontSize;t.color=Navy;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
        static void Set(UnityEngine.Object target,string field,UnityEngine.Object value)
        {var data=new SerializedObject(target);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
        static void Array(UnityEngine.Object target,string field,HudIconGraphic[] value)
        {var data=new SerializedObject(target);var a=data.FindProperty(field);a.arraySize=value.Length;for(int i=0;i<value.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=value[i];data.ApplyModifiedPropertiesWithoutUndo();}
    }
}
#endif

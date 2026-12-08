#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJamEditor
{
    public static class CarJamPolishSetup
    {
        private const string HomePath="Assets/Game/Scenes/HomeScreen.unity",MainPath="Assets/Game/Scenes/MainGame.unity";
        private static readonly Color Background=new Color32(226,240,238,255),Navy=new Color32(28,58,87,255);

        [MenuItem("CarJam/Polish/Apply Vivid Game Feel")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            CarJamPastelArtSetup.ApplyModelsOnly();
            foreach(string path in new[]{HomePath,MainPath})
            {
                Scene scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                Canvas canvas=Find<Canvas>(scene);
                Recolor(canvas);
                AttachFeedback(scene,canvas);
                if(path==HomePath)BuildShowcase(scene,canvas);else EnhanceGameplay(scene,canvas);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(HomePath);
            Debug.Log("[CarJam][Polish] Vivid art, curved L roads, Home showcase, UI motion and FMOD feedback applied. All JSON and tutorial assets preserved.");
        }
        private static bool IsTutorial(Transform transform)
        {
            for(Transform p=transform;p!=null;p=p.parent)if(p.name.StartsWith("Tutorial"))return true;
            return false;
        }
        private static void Recolor(Canvas canvas)
        {
            foreach(Image image in canvas.GetComponentsInChildren<Image>(true))
            {
                if(IsTutorial(image.transform))continue;
                Color c=image.color;
                if(Near(c,new Color32(227,243,237,255)))image.color=Background;
                else if(Near(c,new Color32(255,186,165,255)))image.color=new Color32(255,174,63,255);
                else if(Near(c,new Color32(188,231,215,255)))image.color=new Color32(38,195,160,255);
                else if(Near(c,new Color32(221,211,244,255)))image.color=new Color32(186,157,240,255);
                else if(Near(c,new Color32(255,227,160,255)))image.color=new Color32(255,207,65,255);
                else if(Near(c,new Color32(255,249,239,255)))image.color=new Color32(255,251,239,255);
            }
            foreach(TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
                if(!IsTutorial(text.transform)&&Near(text.color,new Color32(52,83,107,255)))text.color=Navy;
            foreach(Button button in canvas.GetComponentsInChildren<Button>(true))
                if(!IsTutorial(button.transform)&&button.GetComponent<ButtonFeedback>()==null)button.gameObject.AddComponent<ButtonFeedback>();
            foreach(RectTransform rect in canvas.GetComponentsInChildren<RectTransform>(true))
                if(!IsTutorial(rect)&&new List<string>{"WinCard","LoseCard","SettingsCard","ResetProgressCard"}.Contains(rect.name)&&rect.GetComponent<PanelEntrance>()==null)
                    rect.gameObject.AddComponent<PanelEntrance>();
            Camera main=Find<Camera>(canvas.gameObject.scene);
            if(main!=null)main.backgroundColor=Background;
            var backdrop=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Materials/UiBoardBackdrop.mat");
            if(backdrop!=null){backdrop.SetColor("_BaseColor",Background);EditorUtility.SetDirty(backdrop);}
        }
        private static bool Near(Color a,Color b)=>Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)+Mathf.Abs(a.a-b.a)<.015f;
        private static void AttachFeedback(Scene scene,Canvas canvas)
        {
            var manager=Find<FMODAudioManager>(scene);
            var audio=manager.GetComponent<FeedbackAudio>();if(audio==null)audio=manager.gameObject.AddComponent<FeedbackAudio>();
            FMODUnity.EventManager.RefreshBanks();
            CarJamMechanicFeedbackSetup.BindEvents(audio);
        }
        private static void BuildShowcase(Scene scene,Canvas canvas)
        {
            Transform safe=canvas.transform.Find("SafeArea"),main=safe.Find("MainPanel");
            Transform old=safe.Find("HomeShowcase");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            foreach(GameObject item in scene.GetRootGameObjects())if(item.name=="HomePreviewStage")UnityEngine.Object.DestroyImmediate(item);
            var ui=new GameObject("HomeShowcase",typeof(RectTransform),typeof(RawImage));ui.layer=safe.gameObject.layer;ui.transform.SetParent(safe,false);ui.transform.SetAsFirstSibling();
            var rect=(RectTransform)ui.transform;rect.sizeDelta=new Vector2(900,900);rect.anchoredPosition=Vector2.zero;
            var image=ui.GetComponent<RawImage>();image.raycastTarget=false;
            var root=new GameObject("HomePreviewStage");root.transform.position=new Vector3(1000,1000,1000);
            int mask=1<<30;
            var cameraObject=new GameObject("PreviewCamera");cameraObject.transform.SetParent(root.transform,false);
            Camera camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.30f;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=mask;
            camera.nearClipPlane=.1f;camera.farClipPlane=20f;camera.allowHDR=false;camera.enabled=false;
            camera.transform.localPosition=new Vector3(2.6f,3.3f,4.6f);camera.transform.LookAt(root.transform.position+new Vector3(0,.12f,0));
            var lighting=new GameObject("PreviewLight");lighting.transform.SetParent(root.transform,false);
            var light=lighting.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;light.cullingMask=mask;
            light.color=new Color(1,.96f,.86f);lighting.transform.rotation=Quaternion.Euler(50,-30,0);
            var car=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Prefabs/Car.prefab");
            var source=car.transform.Find("VehicleVisuals");
            var wheels=new List<Transform>();
            Transform hero=PreviewCar(source,root.transform,"HeroCar",new Vector3(.18f,.16f,.18f),1.9f,0,wheels);
            Transform companion=PreviewCar(source,root.transform,"CompanionCar",new Vector3(-.54f,.09f,-.5f),1.5f,1,wheels);
            Material road=CarJamVehicleArtSetup.Material("ShowcaseRoad",new Color32(61,102,140,255),.15f);
            Material rim=CarJamVehicleArtSetup.Material("ShowcaseRim",new Color32(255,251,239,255),.1f);
            var baseMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Art/Models/PastelTileBase.asset");
            var pedestal=CarJamVehicleArtSetup.MeshPart("RoadPlinth",root.transform,baseMesh,rim,new Vector3(-.04f,-.17f,-.10f));
            pedestal.transform.localScale=new Vector3(1.95f,.8f,1.75f);
            var top=CarJamVehicleArtSetup.MeshPart("RoadTop",root.transform,baseMesh,road,new Vector3(-.04f,-.11f,-.10f));
            top.transform.localScale=new Vector3(1.85f,.5f,1.65f);
            for(int i=0;i<5;i++)CarJamVehicleArtSetup.Cube("LaneDash",root.transform,rim,new Vector3(-.74f+i*.35f,-.069f,-.10f),new Vector3(.17f,.006f,.025f));
            foreach(Transform t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
            var owner=ui.AddComponent<HomeShowcase>();
            Set(owner,"previewCamera",camera);Set(owner,"previewImage",image);Set(owner,"heroCar",hero);Set(owner,"companionCar",companion);
            Set(owner,"settings",canvas.GetComponent<AudioSettingsPanel>());Set(owner,"safeArea",safe);Set(owner,"brand",main.Find("Brand"));Set(owner,"playButton",main.Find("LevelButton"));
            var data=new SerializedObject(owner);var arr=data.FindProperty("wheels");arr.arraySize=wheels.Count;
            for(int i=0;i<wheels.Count;i++)arr.GetArrayElementAtIndex(i).objectReferenceValue=wheels[i];data.ApplyModifiedPropertiesWithoutUndo();
            var title=main.Find("Brand").GetComponent<TMP_Text>();title.fontSize=112;title.characterSpacing=7f;title.color=Navy;
            ((RectTransform)title.transform).anchoredPosition=new Vector2(0,560);
            ((RectTransform)main.Find("LevelButton")).anchoredPosition=new Vector2(0,-560);
            ((RectTransform)main.Find("LevelButton")).sizeDelta=new Vector2(780,148);
            Find<Camera>(scene).cullingMask&=~mask;
        }
        private static Transform PreviewCar(Transform source,Transform parent,string name,Vector3 position,float scale,int palette,List<Transform> wheels)
        {
            GameObject car=UnityEngine.Object.Instantiate(source.gameObject,parent);car.name=name;
            car.transform.localPosition=position;car.transform.localScale=Vector3.one*scale;
            var smoke=car.GetComponentInChildren<ParticleSystem>();if(smoke!=null)UnityEngine.Object.DestroyImmediate(smoke.gameObject);
            Transform arrow=car.transform.Find("StartDirection");if(arrow!=null)UnityEngine.Object.DestroyImmediate(arrow.gameObject);
            Material paint=CarJamVehicleArtSetup.Material(palette==0?"ShowcaseMint":"ShowcaseYellow",CarVisualController.PaletteColor(palette),.22f);
            foreach(Renderer r in car.GetComponentsInChildren<Renderer>())if(r.sharedMaterial!=null&&r.sharedMaterial.name=="VehiclePaint")r.sharedMaterial=paint;
            foreach(Transform t in car.GetComponentsInChildren<Transform>())if(t.name=="FrontWheel"||t.name=="RearWheel")wheels.Add(t);
            return car.transform;
        }
        private static void EnhanceGameplay(Scene scene,Canvas canvas)
        {
            Transform header=canvas.transform.Find("SafeArea/GameplayHUD/Header"),win=canvas.transform.Find("Win/WinCard");
            var counter=Label(header,"ArrivalCount","0 / 1 HOME",22,new Vector2(260,28),new Vector2(48,-174));
            counter.rectTransform.anchorMin=counter.rectTransform.anchorMax=new Vector2(0,1);counter.rectTransform.pivot=new Vector2(0,.5f);
            var track=Rect("TimeTrack",header.Find("TimerDisplay"),new Vector2(196,7),new Vector2(0,-42));
            var background=track.gameObject.AddComponent<Image>();background.color=new Color32(234,173,36,255);background.raycastTarget=false;
            var fill=Rect("TimeFill",track,new Vector2(196,7),Vector2.zero).gameObject.AddComponent<Image>();
            fill.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/UI/PanelRounded.png");fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.raycastTarget=false;
            ((RectTransform)win).sizeDelta=new Vector2(820,700);
            ((RectTransform)win.Find("ProgressionButton")).anchoredPosition=new Vector2(0,-44);
            ((RectTransform)win.Find("ReturnHomeButton")).anchoredPosition=new Vector2(0,-226);
            var detail=win.Find("WinDetail").GetComponent<TMP_Text>();detail.rectTransform.anchoredPosition=new Vector2(0,90);
            var seal=Rect("VictorySeal",win,new Vector2(150,150),new Vector2(0,220)).gameObject.AddComponent<CelebrationGraphic>();seal.raycastTarget=false;
            var sd=new SerializedObject(seal);sd.FindProperty("victorySeal").boolValue=true;sd.ApplyModifiedPropertiesWithoutUndo();
            var confetti=Rect("Confetti",canvas.transform,Vector2.zero,Vector2.zero);
            confetti.anchorMin=Vector2.zero;confetti.anchorMax=Vector2.one;confetti.sizeDelta=Vector2.zero;
            var celebration=confetti.gameObject.AddComponent<CelebrationGraphic>();celebration.raycastTarget=false;
            // Keep every interactive modal above the purely visual particles.
            confetti.SetSiblingIndex(canvas.transform.Find("Win").GetSiblingIndex()+1);
            var polish=canvas.GetComponent<GameplayPolish>();if(polish==null)polish=canvas.gameObject.AddComponent<GameplayPolish>();
            Set(polish,"game",Find<GameManager>(scene));Set(polish,"loader",Find<LevelLoader>(scene));
            Set(polish,"settings",canvas.GetComponent<AudioSettingsPanel>());Set(polish,"arrivals",counter);Set(polish,"winDetail",detail);
            Set(polish,"timerFill",fill);Set(polish,"timerFace",header.Find("TimerDisplay"));Set(polish,"confetti",celebration);
            var timer=header.Find("TimerDisplay").GetComponent<GameplayTimerView>();
            var data=new SerializedObject(timer);data.FindProperty("normalColor").colorValue=Navy;data.FindProperty("warningColor").colorValue=new Color32(169,54,38,255);data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {
            Transform previous=parent.Find(name);if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.gameObject.layer=parent.gameObject.layer;rect.SetParent(parent,false);rect.sizeDelta=size;rect.anchoredPosition=position;return rect;
        }
        private static TMP_Text Label(Transform parent,string name,string value,float size,Vector2 dimensions,Vector2 position)
        {
            var label=Rect(name,parent,dimensions,position).gameObject.AddComponent<TextMeshProUGUI>();label.text=value;
            label.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");
            label.fontSize=size;label.color=Navy;label.alignment=TextAlignmentOptions.Left;label.raycastTarget=false;return label;
        }
        private static T Find<T>(Scene scene) where T:Component
        {
            foreach(GameObject root in scene.GetRootGameObjects()){var item=root.GetComponentInChildren<T>(true);if(item!=null)return item;}return null;
        }
        private static void Set(UnityEngine.Object target,string name,UnityEngine.Object value)
        {var data=new SerializedObject(target);data.FindProperty(name).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
    }
}
#endif

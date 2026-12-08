#if UNITY_EDITOR
using System;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJamEditor
{
    public static class CarJamHudRefineSetup
    {
        static readonly Color Sky=new Color32(119,190,235,255),Ivory=new Color32(255,251,239,255),Navy=new Color32(28,58,87,255),Green=new Color32(105,197,78,255),Blue=new Color32(50,109,211,255);
        static Material smooth;
        [MenuItem("CarJam/UI/Refine Smooth HUD")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            CarJamCloudSetup.EnsureAssets();
            Shader shader=Shader.Find("CarJam/UI/Smooth HUD");
            if(shader==null||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Smooth HUD shader must import without errors first.");
            const string path="Assets/Game/Art/Materials/SmoothHud.mat";
            smooth=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(smooth==null){smooth=new Material(shader);AssetDatabase.CreateAsset(smooth,path);}else smooth.shader=shader;
            foreach(string scenePath in new[]{"Assets/Game/Scenes/HomeScreen.unity","Assets/Game/Scenes/MainGame.unity"})
            {
                Scene scene=EditorSceneManager.OpenScene(scenePath);
                Canvas canvas=UnityEngine.Object.FindFirstObjectByType<Canvas>();
                canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
                foreach(Camera camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(camera.CompareTag("MainCamera"))
                {
                    camera.backgroundColor=Sky;
                    camera.cullingMask|=1<<2;
                    var sky=camera.GetComponent<SkyBackdrop>();if(sky==null)sky=camera.gameObject.AddComponent<SkyBackdrop>();
                    var skyData=new SerializedObject(sky);skyData.FindProperty("sourceMaterial").objectReferenceValue=smooth;skyData.ApplyModifiedPropertiesWithoutUndo();
                    CarJamCloudSetup.Configure(sky);
                }
                foreach(Image image in canvas.GetComponentsInChildren<Image>(true))
                {
                    if(!InTutorial(image.transform))
                    {
                        Color c=image.color;
                        if(Vector3.Distance(new Vector3(c.r,c.g,c.b),new Vector3(38/255f,195/255f,160/255f))<.025f)image.color=InSettings(image.transform)?Blue:Green;
                    }
                    if(image.name=="Background"||image.name=="Header"||image.name=="Footer")
                    {image.sprite=null;image.type=Image.Type.Simple;image.color=image.name=="Background"?Color.clear:new Color(Sky.r,Sky.g,Sky.b,.94f);}
                }
                foreach(Button button in canvas.GetComponentsInChildren<Button>(true))
                {
                    if(InTutorial(button.transform))continue;
                    bool locked=button.name.StartsWith("LockedBooster"),isHome=button.name=="ReturnHomeButton",inSettings=InSettings(button.transform);
                    bool gameplayPrimary=button.name=="RunButton"||button.name=="ProgressionButton"||button.name=="RetryButton";
                    Color color=locked?new Color32(208,218,226,255):isHome?Ivory:inSettings?Blue:gameplayPrimary?Green:Ivory;
                    var face=Round(button.gameObject,30,color);face.raycastTarget=true;button.targetGraphic=face;
                    if(button.name.StartsWith("LockedBooster")){var colors=button.colors;colors.disabledColor=Color.white;button.colors=colors;}
                    Remove(button.transform,"TopEdge");
                    Shadow old=button.GetComponent<Shadow>();if(old!=null)UnityEngine.Object.DestroyImmediate(old);
                    var shadow=button.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(Navy.r,Navy.g,Navy.b,.12f);shadow.effectDistance=new Vector2(0,-6);
                    foreach(TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))text.color=inSettings&&!isHome?Ivory:Navy;
                    if(button.name=="SettingsButton")
                    {
                        var rect=(RectTransform)button.transform;Place(rect,new Vector2(112,112),new Vector2(-32,-24),new Vector2(1,1),new Vector2(1,1));
                        foreach(TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))label.gameObject.SetActive(false);
                        Icon("Gear",button.transform,HudIconKind.Gear,new Vector2(82,82),Vector2.zero);
                    }
                    if(button.name=="RunButton")
                    {
                        var text=button.GetComponentInChildren<TMP_Text>(true);text.fontSize=68;text.fontSizeMax=68;text.fontSizeMin=50;text.text="RUN";text.color=Navy;
                        text.rectTransform.offsetMin=new Vector2(94,6);text.rectTransform.offsetMax=new Vector2(-12,-6);
                        var play=button.transform.Find("PlayIcon")?.GetComponent<HudIconGraphic>();if(play!=null)play.color=Navy;
                    }
                    if(button.name=="ReturnHomeButton")
                    {
                        Remove(button.transform,"HomeIcon");
                        var text=button.GetComponentInChildren<TMP_Text>(true);
                        var resume=canvas.transform.Find("SettingsOverlay/SettingsCard/ResumeButton")?.GetComponentInChildren<TMP_Text>(true);
                        if(text!=null)
                        {
                            text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;
                            text.rectTransform.offsetMin=new Vector2(12,6);text.rectTransform.offsetMax=new Vector2(-12,-6);
                            text.alignment=TextAlignmentOptions.Center;
                            if(resume!=null){text.fontSize=resume.fontSize;text.enableAutoSizing=resume.enableAutoSizing;text.fontSizeMin=resume.fontSizeMin;text.fontSizeMax=resume.fontSizeMax;text.fontStyle=resume.fontStyle;text.margin=resume.margin;}
                        }
                    }
                }
                foreach(RectTransform card in canvas.GetComponentsInChildren<RectTransform>(true))
                {
                    if(InTutorial(card))continue;
                    if(card.name=="SettingsCard"||card.name=="ResetProgressCard"||card.name=="WinCard"||card.name=="LoseCard")
                    {Round(card.gameObject,44,Ivory);var shadow=card.GetComponent<Shadow>();if(shadow!=null)shadow.effectColor=new Color(Navy.r,Navy.g,Navy.b,.12f);}
                }
                RefineAudio(canvas);
                if(scenePath.EndsWith("MainGame.unity")){RefineMain(canvas);RefineTutorial(canvas);}
                foreach(HudIconGraphic icon in canvas.GetComponentsInChildren<HudIconGraphic>(true)){icon.material=smooth;icon.raycastTarget=false;}
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            foreach(string materialName in new[]{"VehiclePaint","ShowcaseMint"})SetMaterialColor(materialName,new Color32(54,117,221,255));
            foreach(string materialName in new[]{"UiBoardBackdrop","PastelGround"})SetMaterialColor(materialName,Sky);
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            Debug.Log("[CarJam][HUD Smooth] Analytic AA icons/capsules, rounded large stars, icon-only square Settings, large RUN, sky/ivory/green palette. No APK build.");
        }
        static void RefineMain(Canvas canvas)
        {
            Transform header=canvas.transform.Find("SafeArea/GameplayHUD/Header"),footer=canvas.transform.Find("SafeArea/GameplayHUD/Footer");
            ((RectTransform)header).sizeDelta=new Vector2(0,320);
            Round(header.Find("FinishedTarget").gameObject,32,Ivory);
            Round(header.Find("LevelBadge").gameObject,30,Navy);
            var car=header.Find("FinishedTarget/CarCheck").GetComponent<HudIconGraphic>();car.rectTransform.sizeDelta=new Vector2(108,108);
            Transform timer=header.Find("TimerDisplay"),track=timer.Find("TimeTrack");
            ((RectTransform)timer).sizeDelta=new Vector2(-64,140);
            ((RectTransform)track).sizeDelta=new Vector2(-224,56);
            Round(track.gameObject,28,new Color32(172,199,220,255));
            var fill=Round(track.Find("TimeFill").gameObject,24,new Color32(105,197,78,255));fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;
            ((RectTransform)fill.transform).sizeDelta=new Vector2(-8,-8);
            var fillData=new SerializedObject(canvas.GetComponent<GameplayPolish>());fillData.FindProperty("timerFill").objectReferenceValue=fill;fillData.ApplyModifiedPropertiesWithoutUndo();
            for(int i=0;i<3;i++)
            {
                var star=track.Find("TimeStar"+i) as RectTransform;star.sizeDelta=new Vector2(76,76);star.anchoredPosition=new Vector2(0,-43);
                Transform tick=track.Find("Threshold"+i);if(tick!=null)Round(tick.gameObject,2,new Color32(172,199,220,255));
                var result=canvas.transform.Find("Win/WinCard/ResultStar"+i) as RectTransform;result.sizeDelta=new Vector2(164,164);result.anchoredPosition=new Vector2((i-1)*174,218+(i==1?12:0));
            }
            Transform run=footer.Find("RunButton");run.GetComponentInChildren<TMP_Text>(true).fontStyle=FontStyles.Bold;
            CarJamBigRoadSetup.Configure(canvas);
            CarJamShowLineSetup.Configure(canvas);
        }
        static void RefineAudio(Canvas canvas)
        {
            var audio=canvas.GetComponent<AudioSettingsPanel>();if(audio==null)return;
            var data=new SerializedObject(audio);
            foreach(string field in new[]{"sfxSlider","musicSlider"})
            {
                var slider=data.FindProperty(field).objectReferenceValue as Slider;if(slider==null)continue;
                var sliderTrack=slider.transform.Find("Track");if(sliderTrack!=null)Round(sliderTrack.gameObject,9,new Color32(202,215,231,255));
                Round(slider.fillRect.gameObject,9,new Color32(75,141,232,255));
                var handle=Round(slider.handleRect.gameObject,28,Blue);slider.targetGraphic=handle;
                foreach(BaseMeshEffect effect in handle.GetComponents<BaseMeshEffect>())UnityEngine.Object.DestroyImmediate(effect);
                var shadow=handle.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(0,-4);shadow.effectColor=new Color(Navy.r,Navy.g,Navy.b,.25f);
                var grip=handle.transform.Find("Grip");if(grip!=null)Round(grip.gameObject,14,Ivory);
            }
            var toggle=data.FindProperty("soundToggle").objectReferenceValue as Toggle;
            if(toggle!=null)toggle.targetGraphic=Round(toggle.gameObject,22,Blue);
            foreach(Image image in canvas.GetComponentsInChildren<Image>(true))
            {
                if(image.name=="SoundRow")Round(image.gameObject,28,new Color32(220,237,249,255));
                else if(image.name=="ValueBadge")Round(image.gameObject,18,new Color32(220,237,249,255));
            }
        }
        static void RefineTutorial(Canvas canvas)
        {
            var view=canvas.GetComponent<TutorialView>();if(view==null)return;
            var serialized=new SerializedObject(view);
            var border=serialized.FindProperty("spotlightBorder").objectReferenceValue as RectTransform;
            if(border!=null)
            {
                for(int i=border.childCount-1;i>=0;i--)UnityEngine.Object.DestroyImmediate(border.GetChild(i).gameObject);
                if(border.GetComponent<CanvasRenderer>()==null)border.gameObject.AddComponent<CanvasRenderer>();
                var focus=border.GetComponent<TutorialFocusGraphic>();if(focus==null)focus=border.gameObject.AddComponent<TutorialFocusGraphic>();
                focus.material=smooth;focus.color=Color.white;focus.raycastTarget=false;
            }
            var pointer=serialized.FindProperty("pointer").objectReferenceValue as RectTransform;
            if(pointer!=null){var arrow=pointer.GetComponent<TutorialArrowGraphic>();arrow.material=smooth;arrow.raycastTarget=false;arrow.color=new Color32(246,120,73,255);}
            var prompt=serialized.FindProperty("promptCard").objectReferenceValue as RectTransform;
            if(prompt!=null)Round(prompt.gameObject,36,Ivory);
            var next=serialized.FindProperty("continueButton").objectReferenceValue as Button;
            if(next!=null)
            {
                next.targetGraphic=Round(next.gameObject,28,Green);
                Remove(next.transform,"TopEdge");
                var shadow=next.GetComponent<Shadow>();if(shadow!=null){shadow.effectColor=new Color(Navy.r,Navy.g,Navy.b,.12f);shadow.effectDistance=new Vector2(0,-6);}
                foreach(TMP_Text text in next.GetComponentsInChildren<TMP_Text>(true))text.color=Navy;
                if(next.GetComponent<ButtonFeedback>()==null)next.gameObject.AddComponent<ButtonFeedback>();
            }
        }
        static RoundedHudImage Round(GameObject target,float radius,Color color)
        {
            var rounded=target.GetComponent<RoundedHudImage>();
            if(rounded==null)
            {
                Image old=target.GetComponent<Image>();bool raycast=old!=null&&old.raycastTarget;
                if(old!=null)UnityEngine.Object.DestroyImmediate(old);
                rounded=target.AddComponent<RoundedHudImage>();rounded.raycastTarget=raycast;
            }
            rounded.material=smooth;rounded.color=color;rounded.SetRadius(radius);return rounded;
        }
        static HudIconGraphic Icon(string name,Transform parent,HudIconKind kind,Vector2 size,Vector2 position)
        {
            Remove(parent,name);var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.gameObject.layer=parent.gameObject.layer;rect.SetParent(parent,false);
            Place(rect,size,position,new Vector2(.5f,.5f),new Vector2(.5f,.5f));var icon=rect.gameObject.AddComponent<HudIconGraphic>();icon.material=smooth;icon.color=Navy;icon.raycastTarget=false;
            var data=new SerializedObject(icon);data.FindProperty("kind").enumValueIndex=(int)kind;data.ApplyModifiedPropertiesWithoutUndo();return icon;
        }
        static void SetMaterialColor(string name,Color color)
        {var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Materials/"+name+".mat");if(material!=null){material.SetColor("_BaseColor",color);EditorUtility.SetDirty(material);}}
        static void Remove(Transform parent,string name){Transform child=parent.Find(name);if(child!=null)UnityEngine.Object.DestroyImmediate(child.gameObject);}
        static bool InSettings(Transform transform){for(var p=transform;p!=null;p=p.parent)if(p.name=="SettingsOverlay"||p.name=="ResetProgressOverlay")return true;return false;}
        static bool InTutorial(Transform transform){for(var p=transform;p!=null;p=p.parent)if(p.name.StartsWith("Tutorial"))return true;return false;}
        static void Place(RectTransform rect,Vector2 size,Vector2 position,Vector2 anchor,Vector2 pivot){rect.anchorMin=rect.anchorMax=anchor;rect.pivot=pivot;rect.sizeDelta=size;rect.anchoredPosition=position;}
    }
}
#endif

using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class HomeHeroView : MonoBehaviour
    {
        private const float CarWidthFraction=.60f;
        private const float TireBottomFraction=.40f;

        [SerializeField] private Image backgroundImage;
        [SerializeField] private RectTransform heroCar;
        [SerializeField] private RectTransform groundShadow;
        [SerializeField] private HomeMenuView menu;
        [SerializeField] private AudioSettingsPanel settings;

        private readonly System.Random random=new System.Random();
        private RectTransform capturedCar;
        private Image carImage;
        private Vector2 carPosition;
        private Vector3 carScale=Vector3.one;
        private Quaternion carRotation=Quaternion.identity;
        private float clock,nextHornAt,hornAge=1f;
        private bool positioned,applicationPaused,applicationFocused=true;

        public float MotionClock=>clock;
        public bool PresentationReady=>positioned&&backgroundImage!=null&&backgroundImage.sprite!=null&&heroCar!=null&&carImage!=null&&carImage.sprite!=null;
        public float RestingBottom=>heroCar!=null?carPosition.y-heroCar.rect.height*TireBottomFraction:carPosition.y;

        private void OnEnable()
        {
            applicationFocused=Application.isFocused;
            applicationPaused=false;
            nextHornAt=clock+NextHornDelay();
            CaptureCar();
        }

        public void RefreshPresentation(Rect screenBounds,float minimumCarBottom=float.NegativeInfinity)
        {
            if(backgroundImage==null||heroCar==null||screenBounds.width<=0||screenBounds.height<=0)
            {
                positioned=false;
                return;
            }
            CaptureCar();

            // The supplied phone composition is shown in full. Only the car
            // keeps a square frame; its position is relative to the entire image.
            bool tablet=GetComponent<HomeSkinLayout>()?.IsTablet==true;
            float backgroundWidth=tablet?Mathf.Max(screenBounds.width,screenBounds.height*934f/1684):screenBounds.width;
            float backgroundHeight=tablet?backgroundWidth*1684f/934:screenBounds.height;
            Vector2 backgroundCenter=screenBounds.center;
            float width=backgroundWidth*CarWidthFraction;
            float carY=backgroundCenter.y-.04f*backgroundHeight;

            // Keep the supplied background composition fixed and place the
            // foreground car just above the requested Play clearance.
            // The same placement also supports the temporary tablet cover art.
            if(!float.IsNaN(minimumCarBottom)&&!float.IsInfinity(minimumCarBottom))
                carY=minimumCarBottom+5+width*(TireBottomFraction+.004f);
            Place(backgroundImage.rectTransform,backgroundCenter,new Vector2(backgroundWidth,backgroundHeight));
            backgroundImage.preserveAspect=false;
            backgroundImage.raycastTarget=false;
            carPosition=new Vector2(backgroundCenter.x,carY);
            Place(heroCar,carPosition,new Vector2(width,width));
            if(groundShadow!=null)
            {
                Place(groundShadow,carPosition+Vector2.down*(width*.37f),new Vector2(width*.80f,width*.12f));
                groundShadow.localScale=Vector3.one;
                groundShadow.localRotation=Quaternion.identity;
            }
            if(carImage!=null){carImage.preserveAspect=true;carImage.raycastTarget=false;}
            positioned=true;
            ApplyPose();
        }

        private void CaptureCar()
        {
            if(heroCar==null||capturedCar==heroCar)return;
            capturedCar=heroCar;
            carImage=heroCar.GetComponent<Image>();
            carScale=heroCar.localScale;
            carRotation=heroCar.localRotation;
        }

        private static void Place(RectTransform rect,Vector2 position,Vector2 size)
        {
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
            rect.anchoredPosition=position;
            rect.sizeDelta=size;
        }

        private bool Covered=>applicationPaused||!applicationFocused||
            (settings!=null&&settings.IsOpen)||
            (menu!=null&&(menu.IsEditing||menu.IsProfileOpen||menu.IsNoticeOpen))||
            CheatMenuController.IsModalOpen;

        private void LateUpdate()
        {
            if(!Application.isPlaying||!PresentationReady||Covered)return;
            float delta=Mathf.Min(Time.unscaledDeltaTime,.05f);
            clock+=delta;
            hornAge+=delta;
            if(clock>=nextHornAt)
            {
                FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Horn,.25f);
                hornAge=0;
                // Schedule from the active clock; a covered or unfocused Home
                // never catches up missed horns when it becomes visible again.
                nextHornAt=clock+NextHornDelay();
            }
            ApplyPose();
        }

        private float NextHornDelay()=>14f+(float)random.NextDouble()*12f;

        private void ApplyPose()
        {
            if(heroCar==null)return;
            float hornBump=hornAge<.42f?Mathf.Sin(hornAge/.42f*Mathf.PI)*1.8f:0;
            heroCar.anchoredPosition=carPosition+Vector2.up*(Mathf.Sin(clock*1.45f)*3f+hornBump);
            heroCar.localRotation=carRotation;
            heroCar.localScale=carScale*(1f+Mathf.Sin(clock*.75f)*.01f);
        }

        private void OnApplicationFocus(bool focused)=>applicationFocused=focused;
        private void OnApplicationPause(bool paused)=>applicationPaused=paused;

        private void OnDisable()
        {
            if(heroCar==null||!positioned)return;
            heroCar.anchoredPosition=carPosition;
            heroCar.localRotation=carRotation;
            heroCar.localScale=carScale;
        }
    }
}

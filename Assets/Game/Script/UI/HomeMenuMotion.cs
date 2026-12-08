using System.Collections.Generic;
using UnityEngine;
namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class HomeMenuMotion : MonoBehaviour
    {
        private struct Item { public RectTransform rect;public CanvasGroup group;public Vector2 rest;public float delay; }
        private readonly List<Item> items=new List<Item>();
        private HomeMenuView menu;private HomeHeroView hero;private HomeSkinLayout layout;
        private readonly RectTransform[] clouds=new RectTransform[3];
        public float CloudClock=>hero!=null?hero.MotionClock:0;
        private float time,selectedTime,inactiveIconY=63;private string lastNavigation;
        private static readonly string[] Tabs={"Shop","Rank","Home","Garage","Cards"};
        private readonly RectTransform[] contents=new RectTransform[5],icons=new RectTransform[5],plates=new RectTransform[5],labels=new RectTransform[5];
        private readonly CanvasGroup[] fades=new CanvasGroup[5];private readonly HomeUiAccent[] effects=new HomeUiAccent[5];
        public bool IntroComplete=>time>=1.2f;
        public void SetFooterInset(float inset){inactiveIconY=(HomeSkinLayout.NavigationBarHeight-inset)*.5f;}
        private void Start()
        {
            menu=GetComponent<HomeMenuView>();
            CacheReferences();
            Add("Header/ProfileButton",0);Add("Header/Coins",.04f);Add("Header/Hearts",.08f);Add("Header/SettingsButton",.12f);
            Add("Hero2D",.1f);Add("PlayButton/Content",.24f);Add("PlayButton/LevelLabel",.24f);
            Add("PlayButton/ReferenceArt",.24f);
            foreach(string name in Tabs)Add("Navigation/"+name+"/Content",.32f+items.Count*.008f);
        }
        private void CacheReferences()
        {
            if(contents[0]==null)for(int i=0;i<Tabs.Length;i++)
            {
                contents[i]=transform.Find("Navigation/"+Tabs[i]+"/Content") as RectTransform;if(contents[i]==null)continue;
                icons[i]=contents[i].Find("Icon") as RectTransform;plates[i]=contents[i].Find("Selection") as RectTransform;labels[i]=contents[i].Find("Label") as RectTransform;
                if(icons[i]!=null){icons[i].anchorMin=icons[i].anchorMax=icons[i].pivot=new Vector2(.5f,.5f);icons[i].anchorMin=icons[i].anchorMax=new Vector2(.5f,0);}
                if(labels[i]!=null){labels[i].anchorMin=labels[i].anchorMax=new Vector2(.5f,0);labels[i].pivot=new Vector2(.5f,.5f);labels[i].anchoredPosition=new Vector2(0,28);labels[i].sizeDelta=new Vector2(190,44);fades[i]=labels[i].GetComponent<CanvasGroup>();if(fades[i]==null)fades[i]=labels[i].gameObject.AddComponent<CanvasGroup>();}
                var fx=contents[i].Find("SelectionFX");if(fx!=null)effects[i]=fx.GetComponent<HomeUiAccent>();
            }
        }
        private void Add(string path,float delay)
        {
            var r=transform.Find(path) as RectTransform;if(r==null)return;var group=r.GetComponent<CanvasGroup>();if(group==null)group=r.gameObject.AddComponent<CanvasGroup>();items.Add(new Item{rect=r,group=group,rest=r.anchoredPosition,delay=delay});
        }
        private static float Ease(float t){float u=t-1;return 1+2.25f*u*u*u+1.25f*u*u;}
        private void LateUpdate()
        {
            time+=Mathf.Min(Time.unscaledDeltaTime,.05f);
            foreach(var item in items){if(item.rect==null||item.group==null)continue;float t=Mathf.Clamp01((time-item.delay)/.5f),e=Ease(t);item.group.alpha=Mathf.SmoothStep(0,1,t);if(item.rect.name!="Hero2D")item.rect.anchoredPosition=item.rest+Vector2.down*(1-e)*26;}
            selectedTime+=Mathf.Min(Time.unscaledDeltaTime,.05f);RefreshNavigation();RefreshClouds();
        }
        public void RefreshNavigation()
        {
            if(menu==null)menu=GetComponent<HomeMenuView>();string selected=menu!=null?menu.ActiveNavigation:"Home";
            CacheReferences();bool changed=selected!=lastNavigation;if(changed){lastNavigation=selected;selectedTime=0;}float pop=Ease(Mathf.Clamp01(selectedTime/.32f));
            for(int i=0;i<Tabs.Length;i++)
            {
                if(contents[i]==null)continue;bool active=Tabs[i]==selected;
                if(changed&&active&&effects[i]!=null)effects[i].Burst();
                if(labels[i]!=null){labels[i].gameObject.SetActive(active);if(active){labels[i].localScale=Vector3.one*Mathf.LerpUnclamped(.88f,1,pop);fades[i].alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.30f,selectedTime));}}
                if(plates[i]!=null){plates[i].gameObject.SetActive(active);if(active)plates[i].localScale=Vector3.one*Mathf.LerpUnclamped(.90f,1,pop);}
                if(icons[i]!=null){float blend=1-Mathf.Exp(-Time.unscaledDeltaTime*18),y=active?Mathf.LerpUnclamped(inactiveIconY,136,pop):Mathf.Lerp(icons[i].anchoredPosition.y,inactiveIconY,blend);icons[i].anchoredPosition=new Vector2(0,y);icons[i].localScale=active?Vector3.one*Mathf.LerpUnclamped(1,1.5f,pop):Vector3.Lerp(icons[i].localScale,Vector3.one,blend);}
            }
        }
        public void RefreshClouds()
        {
            if(layout==null)layout=GetComponent<HomeSkinLayout>();if(hero==null)hero=GetComponent<HomeHeroView>();if(layout==null)return;
            Rect bounds=layout.ScreenBounds;if(bounds.width<=0||bounds.height<=0)return;
            float clock=CloudClock;
            for(int i=0;i<clouds.Length;i++)
            {
                if(clouds[i]==null)clouds[i]=transform.Find("UpperClouds/Cloud"+i) as RectTransform;
                var cloud=clouds[i];if(cloud==null)continue;var picture=cloud.GetComponent<UnityEngine.UI.Image>();if(picture==null||picture.sprite==null)continue;
                float width=bounds.width*(i==0?.28f:i==1?.22f:.19f),height=width*picture.sprite.rect.height/picture.sprite.rect.width;
                float phase=clock/(i==0?70f:i==1?90f:110f)+(i==0?.15f:i==1?.65f:.38f);
                float sweep=.5f-.5f*Mathf.Cos(phase*Mathf.PI*2);
                float x=Mathf.Lerp(bounds.xMin-width*.55f,bounds.xMax+width*.55f,sweep);
                float y=bounds.yMax-bounds.height*(i==0?.16f:i==1?.23f:.30f)+Mathf.Sin(clock*.3f+i)*3;
                cloud.anchorMin=cloud.anchorMax=cloud.pivot=new Vector2(.5f,.5f);cloud.anchoredPosition=new Vector2(x,y);cloud.sizeDelta=new Vector2(width,height);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
namespace CarJam
{
    [ExecuteAlways,DisallowMultipleComponent]
    public sealed class HomeSkinLayout : MonoBehaviour
    {
        public const float HeaderTopInset=14,NavigationHeight=228,NavigationBarHeight=126;
        [SerializeField] private Image left,right,top,bottom;
        [SerializeField] private RectTransform sky,header,navigation;
        private readonly Vector3[] corners=new Vector3[4];
        public Rect ScreenBounds { get; private set; }
        public Rect SafeBounds { get; private set; }
        private float brightness=-1;
        private Vector2 parentSize,canvasSize;private Vector3 parentPosition;private bool measured;
        public bool IsTablet { get; private set; }
        public void TintEdges(float value)
        {
            if(Mathf.Approximately(brightness,value))return;brightness=value;
            foreach(var image in new[]{left,right,top,bottom})if(image!=null)image.color=new Color(value,value,value,1);
            if(sky!=null)sky.GetComponent<Graphic>().color=new Color(value,value,value,1);
        }
        private Rect RelativeBounds(RectTransform target)
        {
            target.GetWorldCorners(corners);Vector2 lo=transform.InverseTransformPoint(corners[0]),hi=transform.InverseTransformPoint(corners[2]);return Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
        }
        private static void Place(RectTransform rect,Vector2 position,Vector2 size,Vector2 pivot)
        {rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=pivot;rect.anchoredPosition=position;rect.sizeDelta=size;}
        public void Refresh()
        {
            var rect=(RectTransform)transform;var parent=rect.parent as RectTransform;if(parent==null)return;
            var canvas=GetComponentInParent<Canvas>().rootCanvas;var canvasRect=(RectTransform)canvas.transform;
            parentSize=parent.rect.size;canvasSize=canvasRect.rect.size;parentPosition=parent.position;measured=true;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(853,1844);
            float scale=Mathf.Min(parent.rect.width/853f,parent.rect.height/1844f);if(scale<=0)return;rect.localScale=Vector3.one*scale;
            SafeBounds=RelativeBounds(parent);ScreenBounds=RelativeBounds(canvasRect);IsTablet=SafeBounds.width/SafeBounds.height>=.65f;
            if(sky!=null)Place(sky,ScreenBounds.center,ScreenBounds.size,new Vector2(.5f,.5f));
            if(header!=null)
            {
                float margin=27,headerScale=Mathf.Min(1.18f,(SafeBounds.width-margin*2)/800f);header.localScale=Vector3.one*headerScale;
                Place(header,new Vector2(SafeBounds.xMin+margin,SafeBounds.yMax-HeaderTopInset*headerScale),new Vector2((SafeBounds.width-margin*2)/headerScale,158),new Vector2(0,1));
            }
            if(navigation!=null)
            {
                float navWidth=IsTablet?Mathf.Min(SafeBounds.width*.94f,SafeBounds.height*.70f):SafeBounds.width;
                float navScale=navWidth/853f,lift=Mathf.Max(0,SafeBounds.yMin-ScreenBounds.yMin),height=NavigationHeight*navScale+lift;
                float navBottom=ScreenBounds.yMin;
                Place(navigation,new Vector2(ScreenBounds.center.x,navBottom),new Vector2(IsTablet?navWidth:ScreenBounds.width,height),new Vector2(.5f,0));
                var bar=(RectTransform)navigation.Find("Bar");bar.anchorMin=Vector2.zero;bar.anchorMax=Vector2.one;bar.offsetMin=new Vector2(0,-45*navScale);bar.offsetMax=new Vector2(0,-(NavigationHeight-NavigationBarHeight)*navScale);bar.GetComponent<HomeSurfaceGraphic>().Configure(HomeSurfaceGraphic.Surface.Navigation,35*navScale);
                string[] names={"Shop","Rank","Home","Garage","Cards"};float slot=navWidth/5f;
                for(int i=0;i<5;i++)
                {
                    var button=(RectTransform)navigation.Find(names[i]);button.anchorMin=button.anchorMax=new Vector2(.5f,0);button.pivot=new Vector2(.5f,0);
                    button.sizeDelta=new Vector2(slot,NavigationHeight*navScale);button.anchoredPosition=new Vector2(-navWidth*.5f+(i+.5f)*slot,lift);
                    var content=(RectTransform)button.Find("Content");content.localScale=Vector3.one*navScale;
                    var plate=(RectTransform)content.Find("Selection");plate.anchorMin=plate.anchorMax=new Vector2(.5f,0);plate.pivot=new Vector2(.5f,0);plate.anchoredPosition=new Vector2(0,-lift/navScale);plate.sizeDelta=new Vector2(194,228+lift/navScale);
                }
                var footerMotion=GetComponent<HomeMenuMotion>();if(footerMotion!=null)footerMotion.SetFooterInset(lift/navScale);
                float shift=Mathf.Max(0,height-198-lift);
                var play=transform.Find("PlayButton") as RectTransform;
                if(play!=null){play.localScale=Vector3.one;play.anchoredPosition=new Vector2(120,-1380+shift);}
                GetComponent<HomeHeroView>()?.RefreshPresentation(ScreenBounds,rect.rect.yMax-1380+shift+30);

            }
            foreach(string path in new[]{"ProfileModal","EditModal","NoticeModal"})
            {
                var modal=transform.Find(path);if(modal==null)continue;var dim=modal.Find("ViewportDim") as RectTransform;if(dim!=null)Place(dim,ScreenBounds.center,ScreenBounds.size,new Vector2(.5f,.5f));
            }
            if(navigation==null)GetComponent<HomeHeroView>()?.RefreshPresentation(ScreenBounds);
            GetComponent<HomeMenuMotion>()?.RefreshClouds();
        }
        private void OnEnable()=>Refresh();
        private void LateUpdate()
        {
            var parent=transform.parent as RectTransform;var canvas=GetComponentInParent<Canvas>();if(parent==null||canvas==null)return;
            if(!measured||parent.rect.size!=parentSize||((RectTransform)canvas.rootCanvas.transform).rect.size!=canvasSize||parent.position!=parentPosition)Refresh();
        }
    }
}

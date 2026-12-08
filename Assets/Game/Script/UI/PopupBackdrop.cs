using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CarJam
{
    [DefaultExecutionOrder(1500),DisallowMultipleComponent]
    public sealed class PopupBackdrop:MonoBehaviour
    {
        public const float DisplayOpacity=.8f;
        [SerializeField] private Image backdrop;
        private static readonly List<PopupBackdrop> open=new List<PopupBackdrop>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetRegistry()=>open.Clear();
        private void OnEnable(){if(!Application.isPlaying)return;if(!open.Contains(this))open.Add(this);Refresh();}
        private void OnDisable(){open.Remove(this);if(Application.isPlaying)Refresh();}
        private void LateUpdate()=>Refresh();
        public static float RenderedOpacity(float displayOpacity)
        {
            displayOpacity=Mathf.Clamp01(displayOpacity);
            // UI blends in linear light in this project. Preserve the designer's display-space
            // dimming intent: ordinary alpha .8 would still show about .48 sRGB over white.
            return QualitySettings.activeColorSpace==ColorSpace.Linear?
                1f-Mathf.GammaToLinearSpace(1f-displayOpacity):displayOpacity;
        }
        private static void Refresh()
        {
            PopupBackdrop top=null;
            for(int i=open.Count-1;i>=0;i--){var p=open[i];if(p==null||!p.isActiveAndEnabled){open.RemoveAt(i);continue;}if(top==null||Above(p,top))top=p;}
            float alpha=RenderedOpacity(DisplayOpacity);
            foreach(var p in open)if(p.backdrop!=null){p.backdrop.color=new Color(0,0,0,p==top?alpha:0);p.backdrop.raycastTarget=true;}
        }
        private static bool Above(PopupBackdrop a,PopupBackdrop b)
        {
            var ac=a.GetComponentInParent<Canvas>();var bc=b.GetComponentInParent<Canvas>();int ca=ac!=null?ac.sortingOrder:0,cb=bc!=null?bc.sortingOrder:0;if(ca!=cb)return ca>cb;
            var x=new List<Transform>();var y=new List<Transform>();for(var t=a.transform;t!=null;t=t.parent)x.Insert(0,t);for(var t=b.transform;t!=null;t=t.parent)y.Insert(0,t);
            int n=Mathf.Min(x.Count,y.Count),i=0;while(i<n&&x[i]==y[i])i++;return i==n?x.Count>y.Count:x[i].GetSiblingIndex()>y[i].GetSiblingIndex();
        }
    }
}

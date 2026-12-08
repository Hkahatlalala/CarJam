using UnityEngine;

namespace CarJam
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class IngameSettingsLayout : MonoBehaviour
    {
        public const float DesignWidth=1160,DesignHeight=1355;
        public const float PresentationScale=.85f;
        private CanvasGroup group;
        private float elapsed;
        private readonly Vector3[] corners=new Vector3[4];
        private void OnEnable(){elapsed=0;group=GetComponent<CanvasGroup>();Refresh();}
        private void LateUpdate(){if(Application.isPlaying)elapsed+=Time.unscaledDeltaTime;Refresh();}
        public void Refresh()
        {
            var canvas=GetComponentInParent<Canvas>();var parent=transform.parent as RectTransform;
            if(canvas==null||parent==null)return;
            var root=(RectTransform)canvas.rootCanvas.transform;root.GetWorldCorners(corners);
            Vector2 low=parent.InverseTransformPoint(corners[0]),high=parent.InverseTransformPoint(corners[2]);
            if(canvas.rootCanvas.renderMode!=RenderMode.WorldSpace&&Screen.width>0&&Screen.height>0)
            {
                Rect safe=Screen.safeArea;Vector2 span=high-low;
                high=low+Vector2.Scale(span,new Vector2(safe.xMax/Screen.width,safe.yMax/Screen.height));
                low+=Vector2.Scale(span,new Vector2(safe.xMin/Screen.width,safe.yMin/Screen.height));
            }
            float fit=Mathf.Min((high.x-low.x)*.94f/DesignWidth,(high.y-low.y)*.90f/DesignHeight)*PresentationScale;
            if(fit<=0)return;
            var rect=(RectTransform)transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
            rect.sizeDelta=new Vector2(DesignWidth,DesignHeight);rect.anchoredPosition=(low+high)*.5f;
            float t=Application.isPlaying?Mathf.Clamp01(elapsed/.28f):1f;
            float ease=1-Mathf.Pow(1-t,3);
            rect.localScale=Vector3.one*fit*Mathf.Lerp(.94f,1,ease);
            if(group!=null)group.alpha=Application.isPlaying?Mathf.Clamp01(elapsed/.15f):1;
        }
    }
}

using UnityEngine;
namespace CarJam
{
    [ExecuteAlways] public sealed class EditProfileLayout : MonoBehaviour
    {
        private readonly Vector3[] corners=new Vector3[4];private CanvasGroup group;private float elapsed;
        private void OnEnable(){group=GetComponent<CanvasGroup>();elapsed=0;Refresh();}
        private void LateUpdate(){if(Application.isPlaying)elapsed+=Time.unscaledDeltaTime;Refresh();}
        public void Refresh()
        {
            var canvas=GetComponentInParent<Canvas>();if(canvas==null)return;var parent=(RectTransform)transform.parent;var root=(RectTransform)canvas.rootCanvas.transform;
            root.GetWorldCorners(corners);Vector2 low=parent.InverseTransformPoint(corners[0]),high=parent.InverseTransformPoint(corners[2]);
            Vector2 span=high-low;Rect safe=Screen.safeArea;
            if(Screen.width>0&&Screen.height>0){high=low+Vector2.Scale(span,new Vector2(safe.xMax/Screen.width,safe.yMax/Screen.height));low+=Vector2.Scale(span,new Vector2(safe.xMin/Screen.width,safe.yMin/Screen.height));}
            Vector2 size=high-low;float width=Mathf.Min(size.x*.89f,size.y*.60f);float scale=Mathf.Min(width/731f,size.y*.84f/1248f);
            var rect=(RectTransform)transform;rect.anchorMin=rect.anchorMax=parent.pivot;rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(731,1188);rect.localScale=Vector3.one*scale;rect.anchoredPosition=(low+high)*.5f+Vector2.down*30*scale;
            if(group!=null)group.alpha=Application.isPlaying?Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.18f)):1;
        }
    }
}

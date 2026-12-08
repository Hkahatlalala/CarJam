using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class PanelEntrance : MonoBehaviour
    {
        private CanvasGroup group;
        private Vector3 rest;
        private float elapsed;
        private void Awake()
        {
            rest=transform.localScale;
            group=GetComponent<CanvasGroup>();
            if(group==null)group=gameObject.AddComponent<CanvasGroup>();
        }
        private void OnEnable() { elapsed=0f;group.alpha=0f;transform.localScale=rest*.90f; }
        private void Update()
        {
            elapsed+=Time.unscaledDeltaTime;
            float t=Mathf.Clamp01(elapsed/.32f),s=t-1f;
            float pop=1f+2.2f*s*s*s+1.2f*s*s;
            transform.localScale=rest*Mathf.LerpUnclamped(.90f,1f,pop);
            group.alpha=Mathf.Clamp01(elapsed/.15f);
            // The modal blocker remains opaque to raycasts during the whole entrance.
        }
        private void OnDisable() { transform.localScale=rest;if(group!=null)group.alpha=1f; }
    }
}

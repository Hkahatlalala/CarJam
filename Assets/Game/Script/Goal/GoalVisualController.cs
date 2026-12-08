using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class GoalVisualController : MonoBehaviour
    {
        [SerializeField] private Transform art;
        [SerializeField] private Transform door;
        private Vector3 rest,doorRest;
        private GameManager game;
        private float elapsed=5f;
        private void Awake() { game=FindFirstObjectByType<GameManager>();if(art!=null)rest=art.localScale;if(door!=null)doorRest=door.localPosition; }
        public void CelebrateArrival() { elapsed=0f; }
        private void LateUpdate()
        {
            if(elapsed>=1.1f)return;
            // Result panels freeze core time; the last home still completes its visual beat.
            float dt=game!=null&&game.State==GameState.Won ? Time.unscaledDeltaTime : Time.deltaTime;
            elapsed+=dt;
            float t=Mathf.Clamp01(elapsed/1.1f);
            float bounce=Mathf.Sin(t*Mathf.PI*3f)*Mathf.Exp(-t*4f)*.09f;
            if(art!=null)art.localScale=Vector3.Scale(rest,new Vector3(1-bounce*.4f,1+bounce,1-bounce*.4f));
            if(door!=null)door.localPosition=doorRest+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.09f);
            if(t>=1f){if(art!=null)art.localScale=rest;if(door!=null)door.localPosition=doorRest;}
        }
        private void OnDisable() { if(art!=null)art.localScale=rest;if(door!=null)door.localPosition=doorRest;elapsed=5f; }
    }
}

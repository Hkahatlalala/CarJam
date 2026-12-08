using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent, RequireComponent(typeof(RoadTile))]
    public sealed class TileVisualFeedback : MonoBehaviour
    {
        [SerializeField] private Transform art;
        private RoadTile tile;
        private Vector3 position;
        private float age=1f;
        private float upgradeAge=1f;
        public void SetArt(Transform value, bool upgraded)
        {
            Restore();art=value;if(art!=null)position=art.localPosition;
            upgradeAge=upgraded?0f:1f;
        }
        private void Awake() { tile=GetComponent<RoadTile>();if(art!=null)position=art.localPosition; }
        private void OnEnable() { if(tile==null)tile=GetComponent<RoadTile>();tile.RotationStarted+=OnRotate; }
        private void OnDisable() { if(tile!=null)tile.RotationStarted-=OnRotate;Restore(); }
        private void OnRotate(RoadTile source,float duration) { age=0f; }
        private void LateUpdate()
        {
            if(upgradeAge<.36f && art!=null)
            {
                upgradeAge+=Time.deltaTime;
                float bounce=Mathf.Sin(Mathf.Clamp01(upgradeAge/.36f)*Mathf.PI);
                art.localPosition=position+Vector3.up*(bounce*.06f);
                art.localScale=Vector3.one*(1f+bounce*.12f);
                if(upgradeAge>=.36f)Restore();
                return;
            }
            if(age>=.24f||art==null)return;
            age+=Time.deltaTime;float lift=Mathf.Sin(Mathf.Clamp01(age/.24f)*Mathf.PI);
            art.localPosition=position+Vector3.up*(lift*.025f);
            art.localScale=Vector3.one*(1f-lift*.018f);
            if(age>=.24f)Restore();
        }
        private void Restore() { if(art!=null){art.localPosition=position;art.localScale=Vector3.one;}age=1f;upgradeAge=1f; }
    }
}

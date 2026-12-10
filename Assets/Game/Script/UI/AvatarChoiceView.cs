using UnityEngine;
using UnityEngine.UI;
namespace CarJam
{
    public sealed class AvatarChoiceView : MonoBehaviour
    {
        [SerializeField] private Image portrait,rim;
        [SerializeField] private AvatarBackdropGraphic background;
        [SerializeField] private GameObject selected,locked;
        private Vector2 origin;private float started=-1;
        public bool IsShaking => started>=0;
        public const float ShakeDuration=.42f;
        public static float ShakeOffset(float progress)=>Mathf.Sin(Mathf.Clamp01(progress)*Mathf.PI*4f)*8f*(1-.35f*Mathf.Clamp01(progress));
        public void Configure(Image art,Image border,AvatarBackdropGraphic fill,GameObject selection,GameObject lockLayer)
        {portrait=art;rim=border;background=fill;selected=selection;locked=lockLayer;}
        public void Refresh(int index,bool isSelected)
        {
            bool unavailable=LocalPlayerProfile.IsAvatarLocked(index);background.SetAvatar(index);
            portrait.color=unavailable?new Color(.42f,.42f,.42f,1):Color.white;
            rim.color=unavailable?new Color(.65f,.65f,.65f,1):Color.white;background.color=unavailable?new Color(.46f,.46f,.46f,1):Color.white;
            selected.SetActive(isSelected&&!unavailable);locked.SetActive(unavailable);
        }
        public void Deny()
        {
            if(IsShaking)return;origin=((RectTransform)transform).anchoredPosition;started=Time.unscaledTime;
            FMODAudioManager.Instance?.PlayDenied();
        }
        private void Update()
        {
            if(!IsShaking)return;float p=(Time.unscaledTime-started)/ShakeDuration;
            ((RectTransform)transform).anchoredPosition=origin+Vector2.right*ShakeOffset(p);
            if(p>=1){((RectTransform)transform).anchoredPosition=origin;started=-1;}
        }
        private void OnDisable(){if(IsShaking)((RectTransform)transform).anchoredPosition=origin;started=-1;}
    }
}

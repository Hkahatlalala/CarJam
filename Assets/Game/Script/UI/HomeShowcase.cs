using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class HomeShowcase : MonoBehaviour
    {
        [SerializeField] private Camera previewCamera;
        [SerializeField] private RawImage previewImage;
        [SerializeField] private Transform heroCar;
        [SerializeField] private Transform companionCar;
        [SerializeField] private Transform[] wheels;
        [SerializeField] private AudioSettingsPanel settings;
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private RectTransform brand;
        [SerializeField] private RectTransform playButton;
        private RenderTexture texture;
        private float clock,nextRender;
        private Vector3 heroPosition,companionPosition;
        private void Awake()
        {
            heroPosition=heroCar.localPosition;companionPosition=companionCar.localPosition;
            texture=new RenderTexture(768,768,24,RenderTextureFormat.ARGB32) { name="CarJam Home Preview",antiAliasing=4 };
            texture.Create();previewCamera.targetTexture=texture;previewImage.texture=texture;
            previewCamera.enabled=false;
        }
        private void LateUpdate()
        {
            if(safeArea!=null)
            {
                float h=safeArea.rect.height,w=safeArea.rect.width;
                brand.anchoredPosition=new Vector2(0,h*.32f);
                playButton.anchoredPosition=new Vector2(0,-h*.32f);
                float size=Mathf.Min(w*.98f,h*.58f);
                previewImage.rectTransform.sizeDelta=new Vector2(size,size);
            }
            if(previewCamera==null || settings!=null&&settings.IsOpen)return;
            clock+=Mathf.Min(Time.unscaledDeltaTime,.05f);
            heroCar.localPosition=heroPosition+Vector3.up*(Mathf.Sin(clock*1.7f)*.012f);
            companionCar.localPosition=companionPosition+Vector3.up*(Mathf.Sin(clock*1.7f+1.5f)*.009f);
            heroCar.localRotation=Quaternion.Euler(0,12f+Mathf.Sin(clock*.45f)*7f,0);
            companionCar.localRotation=Quaternion.Euler(0,-78f+Mathf.Sin(clock*.45f)*4f,0);
            if(wheels!=null)for(int i=0;i<wheels.Length;i++)
                if(wheels[i]!=null)wheels[i].localRotation=Quaternion.AngleAxis(clock*24f,Vector3.right);
            if(Time.unscaledTime>=nextRender){nextRender=Time.unscaledTime+1f/30f;previewCamera.Render();}
        }
        private void OnDestroy()
        {
            if(previewCamera!=null)previewCamera.targetTexture=null;
            if(previewImage!=null)previewImage.texture=null;
            if(texture!=null){texture.Release();Destroy(texture);}
        }
    }
}

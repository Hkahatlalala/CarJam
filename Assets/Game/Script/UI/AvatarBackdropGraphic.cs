using UnityEngine;
using UnityEngine.UI;
namespace CarJam
{
    [RequireComponent(typeof(CanvasRenderer)),DisallowMultipleComponent]
    public sealed class AvatarBackdropGraphic : MaskableGraphic
    {
        [SerializeField] private int avatarIndex;
        public int AvatarIndex => avatarIndex;
        public void SetAvatar(int index) { index=Mathf.Clamp(index,0,8); if(avatarIndex==index)return;avatarIndex=index;SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();uint[] palettes={0x14c7f2,0xffa3ab,0x55d6ee,0xb0edb9,0xc4a0ed,0xffc56c,0x65b7fa,0xffe077,0xf2a4c3};
            uint hex=palettes[Mathf.Clamp(avatarIndex,0,8)];Color high=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            var mesh=new ProfileMesh(vh,color);Rect r=rectTransform.rect;
            mesh.Shape(ProfileMesh.Round(r,Mathf.Min(r.width,r.height)*.19f),Color.Lerp(high,Color.white,.12f),Color.Lerp(high,Color.black,.08f),.08f);
        }
    }
}

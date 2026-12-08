using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    public enum HudIconKind { Car, Gear, Play, Star, Lock, Home, BigRoad, ShowLine }
    [RequireComponent(typeof(CanvasRenderer)),DisallowMultipleComponent]
    public sealed class HudIconGraphic : MaskableGraphic
    {
        [SerializeField] private HudIconKind kind;
        [SerializeField] private bool lit=true;
        public bool IsLit=>lit;
        public void SetLit(bool value) { if(lit==value)return;lit=value;SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();Rect r=rectTransform.rect;var data=new Vector4((int)kind,lit?1:0,r.width,r.height);
            Add(r.xMin,r.yMin,0,0);Add(r.xMin,r.yMax,0,1);Add(r.xMax,r.yMax,1,1);Add(r.xMax,r.yMin,1,0);
            mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);
            void Add(float x,float y,float u,float v)
            {
                UIVertex vertex=UIVertex.simpleVert;vertex.position=new Vector3(x,y);vertex.color=color;
                vertex.uv0=new Vector4(u,v,1,0);vertex.uv1=data;mesh.AddVert(vertex);
            }
        }
    }
}

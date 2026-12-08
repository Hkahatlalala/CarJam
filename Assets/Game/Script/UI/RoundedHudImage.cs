using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class RoundedHudImage : Image
    {
        [SerializeField,Min(0f)] private float cornerRadius=28f;
        public void SetRadius(float radius) { cornerRadius=radius;SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();Rect r=rectTransform.rect;float fill=type==Type.Filled?fillAmount:1f;
            var data=new Vector4(10f,Mathf.Min(cornerRadius,Mathf.Min(r.width,r.height)*.5f),r.width,r.height);
            Add(r.xMin,r.yMin,0,0);Add(r.xMin,r.yMax,0,1);Add(r.xMax,r.yMax,1,1);Add(r.xMax,r.yMin,1,0);
            mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);
            void Add(float x,float y,float u,float v)
            {
                UIVertex vertex=UIVertex.simpleVert;vertex.position=new Vector3(x,y);vertex.color=color;
                vertex.uv0=new Vector4(u,v,fill,0);vertex.uv1=data;mesh.AddVert(vertex);
            }
        }
    }
}

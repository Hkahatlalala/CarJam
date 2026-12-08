using UnityEngine;
using UnityEngine.UI;
namespace CarJam
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HomePlayArrowGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=rectTransform.rect;var points=new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.center.y),new Vector2(r.xMin,r.yMax)};
            Layer(-4,new Color(.25f,.39f,0,.28f));Layer(0,new Color32(255,247,222,255));
            void Layer(float offset,Color tint)
            {
                int first=mesh.currentVertCount;mesh.AddVert(new Vector3(r.center.x,r.center.y+offset),tint*color,Vector2.zero);
                for(int corner=0;corner<3;corner++)
                {
                    Vector2 v=points[corner],a=Vector2.Lerp(v,points[(corner+2)%3],.13f),b=Vector2.Lerp(v,points[(corner+1)%3],.13f);
                    for(int i=0;i<12;i++){float t=i/11f;Vector2 p=(1-t)*(1-t)*a+2*(1-t)*t*v+t*t*b;p.y+=offset;mesh.AddVert(p,tint*color,Vector2.zero);}
                }
                for(int i=0;i<36;i++)mesh.AddTriangle(first,first+1+(i+1)%36,first+1+i);
            }
        }
    }
}

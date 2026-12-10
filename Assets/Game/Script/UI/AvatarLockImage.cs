using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;
namespace CarJam
{
    // Selects only the golden padlock silhouette from the supplied locked tile, leaving the shackle opening transparent.
    public sealed class AvatarLockImage : Image
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(sprite==null)return;Rect r=GetPixelAdjustedRect();float scale=Mathf.Min(r.width/234,r.height/291);
            Vector2 origin=r.center-new Vector2(117,145.5f)*scale;Vector4 uv=DataUtility.GetOuterUV(sprite);
            void Add(Vector2 p){mesh.AddVert(origin+new Vector2(p.x,291-p.y)*scale,color,new Vector2(Mathf.Lerp(uv.x,uv.z,p.x/234),Mathf.Lerp(uv.y,uv.w,1-p.y/291)));}
            for(int i=0;i<=48;i++)
            {
                float a=i*Mathf.PI/48;Add(new Vector2(118+82*Mathf.Cos(a),86-82*Mathf.Sin(a)));Add(new Vector2(118+49*Mathf.Cos(a),86-49*Mathf.Sin(a)));
                if(i>0){int n=i*2;mesh.AddTriangle(n-2,n,n+1);mesh.AddTriangle(n-2,n+1,n-1);}
            }
            void Quad(float x,float y,float w,float h){int n=mesh.currentVertCount;Add(new Vector2(x,y));Add(new Vector2(x+w,y));Add(new Vector2(x+w,y+h));Add(new Vector2(x,y+h));mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);}
            Quad(36,86,33,45);Quad(167,86,33,45);
            var points=ProfileMesh.Round(new Rect(2,112,230,176),39);int first=mesh.currentVertCount;Add(new Vector2(117,200));foreach(var p in points)Add(p);
            for(int i=0;i<points.Count;i++)mesh.AddTriangle(first,first+1+i,first+1+(i+1)%points.Count);
        }
    }
}

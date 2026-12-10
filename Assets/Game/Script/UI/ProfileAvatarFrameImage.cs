using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;
namespace CarJam
{
    // Keeps the supplied frame artwork, with a real opening for any selected avatar.
    public sealed class ProfileAvatarFrameImage : Image
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if(sprite==null){base.OnPopulateMesh(mesh);return;}
            mesh.Clear();Rect r=GetPixelAdjustedRect();Vector4 uv=DataUtility.GetOuterUV(sprite);
            const int count=128;
            Vector2 Point(int i,Rect box,float radius)
            {
                int c=i/32;float a=(c*90+(i%32)*90f/31)*Mathf.Deg2Rad;
                return new Vector2(c==0||c==3?box.xMax-radius:box.xMin+radius,c<2?box.yMax-radius:box.yMin+radius)+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
            }
            void Add(Vector2 p){Vector2 t=new Vector2((p.x-r.xMin)/r.width,(p.y-r.yMin)/r.height);mesh.AddVert(p,color,new Vector2(Mathf.Lerp(uv.x,uv.z,t.x),Mathf.Lerp(uv.y,uv.w,t.y)));}
            Rect inner=new Rect(r.xMin+r.width*.12f,r.yMin+r.height*.14f,r.width*.76f,r.height*.73f);
            for(int i=0;i<count;i++){Add(Point(i,r,Mathf.Min(r.width,r.height)*.23f));Add(Point(i,inner,Mathf.Min(r.width,r.height)*.15f));}
            for(int i=0;i<count;i++){int j=(i+1)%count;mesh.AddTriangle(i*2,j*2,j*2+1);mesh.AddTriangle(i*2,j*2+1,i*2+1);}
        }
    }
}

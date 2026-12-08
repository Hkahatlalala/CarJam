using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;
namespace CarJam
{
    [AddComponentMenu("CarJam/UI/Clipped Sprite Image")]
    public sealed class ClippedSpriteImage : Image
    {
        public enum Shape { Circle,Heart,Rounded,Capsule,Shield }
        [SerializeField] private Shape clipShape;
        public void SetShape(Shape value){clipShape=value;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if(sprite==null||sprite.name=="InfiniteHeart"){base.OnPopulateMesh(mesh);return;}
            mesh.Clear();Rect r=GetPixelAdjustedRect();
            if(preserveAspect&&sprite.rect.height>0&&r.height>0)
            {
                float aspect=sprite.rect.width/sprite.rect.height;
                if(aspect>r.width/r.height){float h=r.width/aspect;r.y+=(r.height-h)*.5f;r.height=h;}
                else{float w=r.height*aspect;r.x+=(r.width-w)*.5f;r.width=w;}
            }
            Vector4 uv=DataUtility.GetOuterUV(sprite);Rect boundary=r;
            float inset=clipShape==Shape.Capsule?Mathf.Min(3,r.height*.025f):0;
            boundary.xMin+=inset;boundary.xMax-=inset;boundary.yMin+=inset;boundary.yMax-=inset;
            int count=clipShape==Shape.Shield?5:64;Vector2 center=boundary.center;
            if(clipShape==Shape.Heart)center.y-=boundary.height*.1f;
            Add(center,color);
            for(int i=0;i<count;i++)Add(Point(i),color);
            for(int i=0;i<count;i++)mesh.AddTriangle(0,i+1,(i+1)%count+1);
            for(int i=0;i<count;i++){Vector2 p=Point(i),edge=p+(p-boundary.center).normalized*.9f;Color c=color;c.a=0;Add(edge,c);}
            for(int i=0;i<count;i++){int n=(i+1)%count;mesh.AddTriangle(1+i,1+count+i,1+count+n);mesh.AddTriangle(1+i,1+count+n,1+n);}
            Vector2 Point(int i)
            {
                float angle=i*Mathf.PI*2/count;
                if(clipShape==Shape.Circle)return boundary.center+new Vector2(Mathf.Cos(angle)*boundary.width*.5f,Mathf.Sin(angle)*boundary.height*.5f);
                if(clipShape==Shape.Heart){float x=16*Mathf.Pow(Mathf.Sin(angle),3),y=13*Mathf.Cos(angle)-5*Mathf.Cos(2*angle)-2*Mathf.Cos(3*angle)-Mathf.Cos(4*angle);return boundary.center+new Vector2(x/32*boundary.width*.9f,(y+2.5f)/29*boundary.height*.88f);}
                if(clipShape==Shape.Shield){Vector2[] points={new Vector2(.1f,.95f),new Vector2(.9f,.95f),new Vector2(.9f,.35f),new Vector2(.5f,.03f),new Vector2(.1f,.35f)};return new Vector2(boundary.xMin+points[i].x*boundary.width,boundary.yMin+points[i].y*boundary.height);}
                float radius=clipShape==Shape.Capsule?boundary.height*.5f:Mathf.Min(boundary.width,boundary.height)*.17f;radius=Mathf.Min(radius,boundary.width*.5f);
                int corner=i/16;float a=(corner*90+i%16*90f/15)*Mathf.Deg2Rad;Vector2 c=new Vector2(corner==0||corner==3?boundary.xMax-radius:boundary.xMin+radius,corner<2?boundary.yMax-radius:boundary.yMin+radius);return c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
            }
            void Add(Vector2 p,Color c){Vector2 tex=new Vector2(Mathf.Lerp(uv.x,uv.z,(p.x-r.xMin)/Mathf.Max(.001f,r.width)),Mathf.Lerp(uv.y,uv.w,(p.y-r.yMin)/Mathf.Max(.001f,r.height)));mesh.AddVert(new Vector3(p.x,p.y,0),c,tex);}
        }
    }
}

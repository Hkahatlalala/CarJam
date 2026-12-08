using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CarJam
{
    [RequireComponent(typeof(CanvasRenderer)),DisallowMultipleComponent]
    public sealed class HomeUiAccent : MaskableGraphic
    {
        public enum Effect { Sheen, Sparkles }
        [SerializeField] private Effect effect;
        private float elapsed=10,nextFrame;private bool visible;
        public void Configure(Effect value){effect=value;raycastTarget=false;SetVerticesDirty();}
        public void Burst(){elapsed=0;visible=true;SetVerticesDirty();}
        private void Update()
        {
            elapsed+=Time.unscaledDeltaTime;float phase=Mathf.Repeat(elapsed,6);bool active=effect==Effect.Sheen?phase<1.1f:elapsed<.55f;
            if(Time.unscaledTime<nextFrame)return;nextFrame=Time.unscaledTime+1f/24;
            if(active||visible){visible=active;SetVerticesDirty();}
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();Rect r=rectTransform.rect;
            if(effect==Effect.Sparkles)
            {
                float t=Mathf.Clamp01(elapsed/.55f),alpha=Mathf.Sin(t*Mathf.PI)*.75f;if(alpha<=0)return;
                for(int i=0;i<5;i++)
                {
                    float a=(i*.2f+.08f)*Mathf.PI*2;Vector2 p=r.center+new Vector2(Mathf.Cos(a)*r.width*.44f,Mathf.Sin(a)*r.height*.40f)*(1+t*.12f);float size=(3+Mathf.Sin(t*Mathf.PI)*5)*Mathf.Min(r.width,r.height)/170;
                    int first=mesh.currentVertCount;Add(p,new Color(1,.97f,.70f,alpha));Add(p+Vector2.up*size,Color.clear);Add(p+Vector2.right*size*.6f,Color.clear);Add(p+Vector2.down*size,Color.clear);Add(p+Vector2.left*size*.6f,Color.clear);for(int j=0;j<4;j++)mesh.AddTriangle(first,first+1+j,first+1+(j+1)%4);
                }
                return;
            }
            float phase=Mathf.Repeat(elapsed,6)/1.1f;if(phase>1)return;
            r=new Rect(r.x+18,r.y+18,r.width-36,r.height-36);float radius=r.height*.5f,center=Mathf.Lerp(r.xMin-r.height,r.xMax+r.height,phase),alphaSheen=Mathf.Sin(phase*Mathf.PI)*.18f;
            var polygon=new List<Vector2>(64);for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;polygon.Add(r.center+new Vector2(Mathf.Sign(Mathf.Cos(a))*(r.width*.5f-radius)+Mathf.Cos(a)*radius,Mathf.Sin(a)*radius));}
            polygon=Clip(polygon,center-r.width*.035f,true);polygon=Clip(polygon,center+r.width*.035f,false);if(polygon.Count<3)return;
            int start=mesh.currentVertCount;foreach(var p in polygon)Add(p,new Color(1,1,1,alphaSheen));for(int i=1;i<polygon.Count-1;i++)mesh.AddTriangle(start,start+i,start+i+1);
            void Add(Vector2 p,Color tint){mesh.AddVert(p,tint*color,Vector2.zero);}
        }
        private static List<Vector2> Clip(List<Vector2> input,float bound,bool keepGreater)
        {
            var result=new List<Vector2>();if(input.Count==0)return result;Vector2 a=input[input.Count-1];float va=a.x+a.y*.26f-bound;
            foreach(var b in input){float vb=b.x+b.y*.26f-bound;bool insideA=keepGreater?va>=0:va<=0,insideB=keepGreater?vb>=0:vb<=0;if(insideA!=insideB)result.Add(Vector2.LerpUnclamped(a,b,va/(va-vb)));if(insideB)result.Add(b);a=b;va=vb;}return result;
        }
    }
}

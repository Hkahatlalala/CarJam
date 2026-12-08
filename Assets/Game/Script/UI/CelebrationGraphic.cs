using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class CelebrationGraphic : MaskableGraphic
    {
        [SerializeField] private bool victorySeal;
        private float age=10f;
        public void Burst() { age=0f;SetVerticesDirty(); }
        protected override void OnEnable() { base.OnEnable();raycastTarget=false;age=10f; }
        private void Update()
        {
            if(victorySeal||age>=2.8f)return;
            age+=Time.unscaledDeltaTime;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(victorySeal)
            {
                Disk(vh,Vector2.zero,70f,new Color32(31,177,139,255));
                Stroke(vh,new Vector2(-30,-1),new Vector2(-7,-23),12,Color.white);
                Stroke(vh,new Vector2(-7,-23),new Vector2(34,24),12,Color.white);
                return;
            }
            if(age>=2.8f)return;
            Rect rect=rectTransform.rect;
            float alpha=Mathf.Clamp01((2.8f-age)/.7f);
            for(int i=0;i<44;i++)
            {
                float seed=(i*.61803399f)%1f;
                float angle=(20f+seed*140f)*Mathf.Deg2Rad;
                float speed=270f+(i%7)*55f;
                Vector2 p=new Vector2(Mathf.Cos(angle)*speed*age,
                    rect.height*.16f+Mathf.Sin(angle)*speed*age-330f*age*age);
                p.x*=Mathf.Min(1f,rect.width/900f);
                Color c=CarVisualController.PaletteColor(i);c.a=alpha;
                float spin=i*37f+age*(i%2==0?150f:-180f);
                Vector2 a=new Vector2(Mathf.Cos(spin*Mathf.Deg2Rad),Mathf.Sin(spin*Mathf.Deg2Rad));
                Vector2 b=new Vector2(-a.y,a.x);
                Quad(vh,p-a*5-b*10,p-a*5+b*10,p+a*5+b*10,p+a*5-b*10,c);
            }
        }
        private static void Disk(VertexHelper vh,Vector2 center,float radius,Color color)
        {
            for(int i=0;i<40;i++)
            {
                float a=i*Mathf.PI*2/40,b=(i+1)*Mathf.PI*2/40;
                int n=vh.currentVertCount;vh.AddVert(center,color,Vector2.zero);
                vh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,color,Vector2.zero);
                vh.AddVert(center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);
            }
        }
        private static void Stroke(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color)
        {
            Vector2 d=(b-a).normalized,p=new Vector2(-d.y,d.x)*width*.5f;
            Quad(vh,a-p,a+p,b+p,b-p,color);
        }
        private static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int n=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);
            vh.AddVert(c,color,Vector2.zero);vh.AddVert(d,color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}

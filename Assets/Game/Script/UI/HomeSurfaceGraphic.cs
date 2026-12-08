using UnityEngine;
using UnityEngine.UI;
namespace CarJam
{
    [RequireComponent(typeof(CanvasRenderer)),DisallowMultipleComponent]
    public sealed class HomeSurfaceGraphic : MaskableGraphic
    {
        public enum Surface { Cream,Silver,Blue,Green,Orange,Gold,Dark,Sign,Purple,Charcoal,Red,Ribbon,Navigation,Selected,CarShadow,SettingsHeader,SettingsSilver }
        [SerializeField] private Surface surface;
        [SerializeField] private float radius=45;
        [SerializeField] private bool creamRim;
        public void Configure(Surface value,float corners,bool rim=false){if(surface==value&&Mathf.Approximately(radius,corners)&&creamRim==rim)return;surface=value;radius=corners;creamRim=rim;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();Rect rect=rectTransform.rect;
            if(surface==Surface.CarShadow)
            {
                const int segments=48;var shade=new Color(.06f,.12f,.20f,.14f)*color;
                mesh.AddVert(rect.center,shade,Vector2.zero);
                for(int ring=1;ring<=2;ring++)for(int i=0;i<segments;i++)
                {
                    float angle=i*Mathf.PI*2/segments,extent=ring==1?.48f:1;var tint=shade;tint.a=ring==1?shade.a*.45f:0;
                    mesh.AddVert(rect.center+new Vector2(Mathf.Cos(angle)*rect.width*.5f,Mathf.Sin(angle)*rect.height*.5f)*extent,tint,Vector2.zero);
                }
                for(int i=0;i<segments;i++){int j=(i+1)%segments;mesh.AddTriangle(0,1+i,1+j);mesh.AddTriangle(1+i,1+segments+i,1+segments+j);mesh.AddTriangle(1+i,1+segments+j,1+j);}return;
            }
            Color top,bottom,edge;
            switch(surface)
            {
                case Surface.SettingsHeader:top=Hex(0x184ec5);bottom=Hex(0x083798);edge=Hex(0x032574);break;
                case Surface.SettingsSilver:top=Hex(0xd4d9df);bottom=Hex(0xa6aebb);edge=Hex(0x8993a3);break;
                case Surface.Navigation:top=Hex(0x204878);bottom=Hex(0x10264e);edge=Hex(0x466794);break;
                case Surface.Selected:top=Hex(0x76e5ff);bottom=Hex(0x10b6f4);edge=Hex(0x008ed1);break;
                case Surface.Silver:top=Hex(0xf4f2ef);bottom=Hex(0xb6b5b5);edge=Hex(0x878988);break;
                case Surface.Blue:top=Hex(0x1178fa);bottom=Hex(0x0044ba);edge=Hex(0x073a86);break;
                case Surface.Green:top=Hex(0x7fe700);bottom=Hex(0x1ba600);edge=Hex(0x176c00);break;
                case Surface.Orange:top=Hex(0xffa311);bottom=Hex(0xf26b00);edge=Hex(0xe98d00);break;
                case Surface.Gold:top=Hex(0xffd63b);bottom=Hex(0xffa900);edge=Hex(0xb97d00);break;
                case Surface.Red:top=Hex(0xff665e);bottom=Hex(0xd71a32);edge=Hex(0x970019);break;
                case Surface.Purple:top=Hex(0xbb3ef9);bottom=Hex(0x6400cf);edge=Hex(0x450075);break;
                case Surface.Charcoal:top=Hex(0x494951);bottom=Hex(0x101218);edge=Hex(0x080a0e);break;
                case Surface.Dark:top=Hex(0x8f9295);bottom=Hex(0x6b6d70);edge=Hex(0xa0a1a3);break;
                default:top=Hex(0xfff8e9);bottom=Hex(0xf1d9b5);edge=Hex(0xd4b58c);break;
            }
            bool sign=surface==Surface.Sign,ribbon=surface==Surface.Ribbon;
            if(surface==Surface.SettingsHeader)
            {
                // One continuous white outline, open at the top. Only the bottom corners
                // are rounded; the blue face continues above the device safe area.
                HeaderShape(rect,radius,Color.white,Color.white);
                HeaderShape(new Rect(rect.xMin+5,rect.yMin+5,rect.width-10,rect.height-5),Mathf.Max(0,radius-5),top,bottom);
                return;
            }
            Rect drop=Inset(rect,-2);drop.y-=7;Shape(drop,radius+2,new Color(0,.13f,.21f,.04f),new Color(0,.10f,.16f,.09f),sign);drop=Inset(rect,-1);drop.y-=5;Shape(drop,radius+1,new Color(0,.13f,.21f,.09f),new Color(0,.10f,.16f,.17f),sign);drop=rect;drop.y-=4;Shape(drop,radius,new Color(0,.13f,.21f,.09f),new Color(0,.10f,.16f,.16f),sign);
            if(ribbon){Shape(rect,radius,Hex(0xffd338),Hex(0xc58b00),false);Shape(Inset(rect,10),radius-10,Hex(0xc90035),Hex(0xa7002b),false);return;}
            if(surface==Surface.Navigation){Shape(rect,radius,edge,Hex(0x0d1d3f),false);Shape(Inset(rect,3),radius-3,top,bottom,false);return;}
            if(creamRim){Shape(rect,radius,Hex(0xfff8e9),Hex(0xcaaa7f),sign);Shape(Inset(rect,4),radius-4,Color.white,Hex(0xf6dfba),sign);Shape(Inset(rect,14),radius-13,top,bottom,sign);return;}
            Shape(rect,radius,Color.Lerp(edge,Color.white,.3f),edge,sign);
            Shape(Inset(rect,3),radius-3,Color.white,Color.Lerp(top,bottom,.65f),sign);
            Shape(Inset(rect,10),radius-9,top,bottom,sign);
            if(sign){Shape(Inset(rect,17),radius-14,Hex(0x40b8ed),Hex(0x167cc1),true);Shape(Inset(rect,24),radius-20,top,bottom,true);}
            void Shape(Rect r,float rad,Color high,Color low,bool hex)
            {
                if(r.width<=0||r.height<=0)return;int first=mesh.currentVertCount;Add(r.center,Color.Lerp(low,high,.5f));
                int count=ribbon?22:hex?48:64;
                for(int i=0;i<count;i++)
                {
                    Vector2 point;
                    if(ribbon){if(i==0)point=new Vector2(r.xMin,r.yMax);else if(i==1)point=new Vector2(r.xMax,r.yMax);else{float t=(i-2)*Mathf.PI/19;point=new Vector2(r.center.x+Mathf.Cos(t)*r.width*.5f,r.yMin+r.height*.32f-Mathf.Sin(t)*r.height*.32f);}}
                    else if(hex){Vector2[] points={new Vector2(r.xMin,r.center.y),new Vector2(r.xMin+r.width*.18f,r.yMax),new Vector2(r.xMax-r.width*.18f,r.yMax),new Vector2(r.xMax,r.center.y),new Vector2(r.xMax-r.width*.18f,r.yMin),new Vector2(r.xMin+r.width*.18f,r.yMin)};int corner=i/8;float t=(i%8)/7f,cut=Mathf.Min(rad,Mathf.Min(r.width,r.height)*.1f);Vector2 v=points[corner],a=v+(points[(corner+5)%6]-v).normalized*cut,b=v+(points[(corner+1)%6]-v).normalized*cut;point=(1-t)*(1-t)*a+2*(1-t)*t*v+t*t*b;}
                    else{float rr=Mathf.Clamp(rad,0,Mathf.Min(r.width,r.height)*.5f);int corner=i/16;float a=(corner*90+(i%16)*90f/15)*Mathf.Deg2Rad;Vector2 center=new Vector2(corner==0||corner==3?r.xMax-rr:r.xMin+rr,corner<2?r.yMax-rr:r.yMin+rr);point=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*rr;}
                    Add(point,Color.Lerp(low,high,Mathf.InverseLerp(r.yMin,r.yMax,point.y)));
                }
                for(int i=0;i<count;i++)mesh.AddTriangle(first,first+1+i,first+1+(i+1)%count);
                for(int i=0;i<count;i++){UIVertex vertex=UIVertex.simpleVert;mesh.PopulateUIVertex(ref vertex,first+1+i);Vector2 p=vertex.position;Vector2 outward=(p-r.center).normalized;Color32 c=vertex.color;c.a=0;vertex.color=c;vertex.position+=(Vector3)(outward*1.25f);mesh.AddVert(vertex);}
                int outer=first+1+count;for(int i=0;i<count;i++){int n=(i+1)%count;mesh.AddTriangle(first+1+i,outer+i,outer+n);mesh.AddTriangle(first+1+i,outer+n,first+1+n);}
            }
            void Add(Vector2 p,Color c){c*=color;mesh.AddVert(new Vector3(p.x,p.y,0),c,Vector2.zero);}
            void HeaderShape(Rect r,float rad,Color high,Color low)
            {
                if(r.width<=0||r.height<=0)return;
                rad=Mathf.Clamp(rad,0,Mathf.Min(r.width*.5f,r.height));
                const int count=36;int first=mesh.currentVertCount;
                Add(r.center,Color.Lerp(low,high,.5f));
                for(int i=0;i<count;i++)
                {
                    Vector2 p;
                    if(i==0)p=new Vector2(r.xMax,r.yMax);
                    else if(i==1)p=new Vector2(r.xMin,r.yMax);
                    else
                    {
                        bool left=i<19;int step=left?i-2:i-19;
                        float angle=((left?180:270)+step*90f/16)*Mathf.Deg2Rad;
                        p=new Vector2(left?r.xMin+rad:r.xMax-rad,r.yMin+rad)+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*rad;
                    }
                    Add(p,Color.Lerp(low,high,Mathf.InverseLerp(r.yMin,r.yMax,p.y)));
                }
                for(int i=0;i<count;i++)mesh.AddTriangle(first,first+1+i,first+1+(i+1)%count);
                // Antialias the silhouette without adding a second border or a drop line.
                int outer=mesh.currentVertCount;
                for(int i=0;i<count;i++)
                {
                    UIVertex vertex=UIVertex.simpleVert;mesh.PopulateUIVertex(ref vertex,first+1+i);
                    Vector2 outward=((Vector2)vertex.position-r.center).normalized;
                    vertex.position+=(Vector3)(outward*1.25f);Color32 tint=vertex.color;tint.a=0;vertex.color=tint;mesh.AddVert(vertex);
                }
                for(int i=0;i<count;i++){int next=(i+1)%count;mesh.AddTriangle(first+1+i,outer+i,outer+next);mesh.AddTriangle(first+1+i,outer+next,first+1+next);}
            }
        }
        private static Rect Inset(Rect r,float n)=>new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        private static Color Hex(int value)=>new Color32((byte)(value>>16),(byte)(value>>8),(byte)value,255);
    }
}

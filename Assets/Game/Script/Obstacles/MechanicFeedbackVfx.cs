using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarJam
{
    public enum FeedbackEffect { Button, Barrier, PortalIn, PortalOut, Oil, Bomb, Lose }

    [DisallowMultipleComponent, RequireComponent(typeof(GameManager))]
    public sealed class MechanicFeedbackVfx : MonoBehaviour
    {
        [SerializeField] private Material effectMaterial;
        private const int Capacity=16;
        private GameManager game;
        private readonly List<Effect> effects=new List<Effect>(Capacity);
        private readonly List<Vector3> vertices=new List<Vector3>(512);
        private readonly List<Color> colors=new List<Color>(512);
        private readonly List<int> triangles=new List<int>(768);
        private sealed class Effect
        {
            public Transform Root;public Mesh Mesh;public FeedbackEffect Kind;public Color Color;
            public float Age,Duration;public bool Active;
        }
        public int ActiveCount { get { int count=0;foreach(var e in effects)if(e.Active)count++;return count; } }
        private void Awake()=>game=GetComponent<GameManager>();
        private void OnEnable(){if(game==null)game=GetComponent<GameManager>();game.StateChanged+=HandleState;}
        private void OnDisable(){if(game!=null)game.StateChanged-=HandleState;Clear();}
        private void OnDestroy(){foreach(var e in effects)if(e.Mesh!=null)Destroy(e.Mesh);}
        private void HandleState(GameState state)
        {
            if(state==GameState.Planning||state==GameState.Won)Clear();
            if(state==GameState.Lost)
            {
                Clear();foreach(var car in game.Cars)if(car!=null&&!car.IsFinished)
                    Emit(FeedbackEffect.Lose,car.transform.position,new Color32(246,116,99,255));
            }
        }
        public void Clear(){foreach(var e in effects){e.Active=false;if(e.Root!=null)e.Root.gameObject.SetActive(false);}}
        public void Emit(FeedbackEffect kind,Vector3 position,Color color)
        {
            if(!isActiveAndEnabled||effectMaterial==null||game==null||game.IsPaused)return;
            Effect slot=null;
            foreach(var candidate in effects)if(!candidate.Active){slot=candidate;break;}
            if(slot==null&&effects.Count<Capacity)
            {
                var root=new GameObject("MechanicFeedback",typeof(MeshFilter),typeof(MeshRenderer));root.transform.SetParent(transform,false);
                var mesh=new Mesh{name="Pooled Mechanic Feedback"};mesh.MarkDynamic();root.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=root.GetComponent<MeshRenderer>();renderer.sharedMaterial=effectMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                slot=new Effect{Root=root.transform,Mesh=mesh};effects.Add(slot);
            }
            if(slot==null)
            {
                slot=effects[0];foreach(var candidate in effects)if(candidate.Age/candidate.Duration>slot.Age/slot.Duration)slot=candidate;
            }
            slot.Kind=kind;slot.Color=color;slot.Age=0;slot.Duration=kind==FeedbackEffect.Lose?.75f:kind==FeedbackEffect.Bomb?.52f:kind==FeedbackEffect.Button?.30f:.38f;
            slot.Root.position=position;slot.Root.rotation=Quaternion.identity;slot.Active=true;slot.Root.gameObject.SetActive(true);Build(slot);
        }
        private void Update()
        {
            foreach(var e in effects)
            {
                if(!e.Active)continue;
                if(game.IsPaused)continue;
                e.Age+=e.Kind==FeedbackEffect.Lose?Time.unscaledDeltaTime:Time.deltaTime;
                if(e.Age>=e.Duration){e.Active=false;e.Root.gameObject.SetActive(false);continue;}
                Build(e);
            }
        }
        private void Build(Effect effect)
        {
            vertices.Clear();colors.Clear();triangles.Clear();
            float t=Mathf.Clamp01(effect.Age/effect.Duration),fade=Mathf.Sin(Mathf.PI*Mathf.Min(1,t*1.4f))*(1-t);
            bool inward=effect.Kind==FeedbackEffect.PortalIn;
            float start=.055f,end=.34f,width=.014f;
            if(effect.Kind==FeedbackEffect.Button){start=.07f;end=.16f;width=.011f;}
            if(effect.Kind==FeedbackEffect.Barrier){start=.035f;end=.14f;}
            if(effect.Kind==FeedbackEffect.Oil){start=.07f;end=.23f;width=.024f;}
            if(effect.Kind==FeedbackEffect.Bomb){start=.08f;end=.65f;width=.025f;}
            if(effect.Kind==FeedbackEffect.Lose){start=.12f;end=.43f;width=.018f;}
            float radius=Mathf.Lerp(inward?end:start,inward?start:end,Mathf.SmoothStep(0,1,t));
            Color core=Color.Lerp(effect.Color,Color.white,.3f);core.a=fade*.85f;
            Ring(radius,width,core);
            if(effect.Kind==FeedbackEffect.PortalIn||effect.Kind==FeedbackEffect.PortalOut||effect.Kind==FeedbackEffect.Bomb)
            {var second=effect.Color;second.a=fade*.38f;Ring(radius*.76f,width*.65f,second);}
            int count=effect.Kind==FeedbackEffect.Bomb?12:8;
            for(int i=0;i<count;i++)
            {
                float angle=(i*360f/count+(inward?-1:1)*t*26)*Mathf.Deg2Rad;
                float distance=radius*(.85f+(i%3)*.07f);
                float lift=Mathf.Sin(Mathf.PI*t)*(effect.Kind==FeedbackEffect.Bomb?.36f:effect.Kind==FeedbackEffect.Barrier?.18f:.07f);
                Vector3 centre=new Vector3(Mathf.Cos(angle)*distance,lift*(.6f+(i%3)*.2f),Mathf.Sin(angle)*distance);
                float size=(effect.Kind==FeedbackEffect.Bomb?.032f:.014f)*Mathf.Sin(Mathf.PI*t);
                var bright=Color.Lerp(effect.Color,Color.white,.6f);bright.a=fade;
                Quad(centre+new Vector3(-size,0,0),centre+new Vector3(0,size*1.7f,0),centre+new Vector3(size,0,0),centre+new Vector3(0,-size*1.7f,0),bright,bright,bright,bright);
            }
            effect.Mesh.Clear();effect.Mesh.SetVertices(vertices);effect.Mesh.SetColors(colors);effect.Mesh.SetTriangles(triangles,0);effect.Mesh.RecalculateBounds();
        }
        private void Ring(float radius,float width,Color core)
        {
            var transparent=core;transparent.a=0;
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;
                Vector3 P(float angle,float r)=>new Vector3(Mathf.Cos(angle)*r,.006f,Mathf.Sin(angle)*r);
                Quad(P(a,radius-width),P(b,radius-width),P(b,radius),P(a,radius),transparent,transparent,core,core);
                Quad(P(a,radius),P(b,radius),P(b,radius+width),P(a,radius+width),core,core,transparent,transparent);
            }
        }
        private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color ca,Color cb,Color cc,Color cd)
        {
            int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);colors.Add(ca);colors.Add(cb);colors.Add(cc);colors.Add(cd);
            triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
        }
    }
}

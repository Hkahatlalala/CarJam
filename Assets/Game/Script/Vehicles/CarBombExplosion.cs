using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarJam
{
    [DisallowMultipleComponent, RequireComponent(typeof(CarController))]
    public sealed class CarBombExplosion : MonoBehaviour
    {
        private CarController car;
        private Transform visual;
        private Vector3 restPosition, restScale;
        private Quaternion restRotation;
        private Coroutine routine;
        private readonly List<Part> parts = new List<Part>();
        private readonly Dictionary<Material, Material> transparent = new Dictionary<Material, Material>();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private sealed class Part
        {
            public Renderer Renderer;
            public Material[] Original, Faded;
            public readonly MaterialPropertyBlock OriginalProperties = new MaterialPropertyBlock();
            public readonly MaterialPropertyBlock Properties = new MaterialPropertyBlock();
            public Color Color;
        }
        private void Awake()
        {
            car = GetComponent<CarController>(); visual = transform.Find("VehicleVisuals");
            if (visual != null) { restPosition = visual.localPosition; restRotation = visual.localRotation; restScale = visual.localScale; }
        }
        private void OnEnable() { if(car==null)car=GetComponent<CarController>();car.BombExploded+=Launch; }
        private void OnDisable() { if(car!=null)car.BombExploded-=Launch;ResetPose(); }
        private void OnDestroy() { foreach(Material material in transparent.Values)if(material!=null)Destroy(material); }
        private void Launch()
        {
            if (visual == null) return;
            ResetPose();
            foreach(ParticleSystem particles in visual.GetComponentsInChildren<ParticleSystem>(true))
                particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            if(parts.Count==0)
            {
                foreach(MeshRenderer renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material[] originals=renderer.sharedMaterials;
                    if(originals.Length==0||originals[0]==null||!originals[0].HasProperty(BaseColor))continue;
                    var part=new Part {Renderer=renderer,Original=originals,Faded=new Material[originals.Length]};
                    for(int i=0;i<originals.Length;i++)
                    {
                        Material source=originals[i];
                        if(source==null){part.Faded[i]=source;continue;}
                        if(!transparent.TryGetValue(source,out Material faded))
                        {
                            faded=new Material(source) {name=source.name+" Bomb Fade",renderQueue=3000};
                            faded.SetOverrideTag("RenderType","Transparent");
                            faded.SetFloat("_Surface",1);faded.SetFloat("_ZWrite",0);
                            faded.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);faded.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                            if(faded.HasProperty("_SrcBlendAlpha"))faded.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);
                            if(faded.HasProperty("_DstBlendAlpha"))faded.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
                            faded.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");faded.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                            faded.SetShaderPassEnabled("ShadowCaster",false);faded.SetShaderPassEnabled("DepthOnly",false);
                            transparent.Add(source,faded);
                        }
                        part.Faded[i]=faded;
                    }
                    parts.Add(part);
                }
            }
            foreach(Part part in parts)
            {
                part.Renderer.GetPropertyBlock(part.OriginalProperties);part.Renderer.GetPropertyBlock(part.Properties);
                part.Color=part.Properties.HasColor(BaseColor)?part.Properties.GetColor(BaseColor):part.Original[0].GetColor(BaseColor);
                part.Renderer.sharedMaterials=part.Faded;
            }
            routine=StartCoroutine(Animate());
        }
        private IEnumerator Animate()
        {
            float elapsed=0;
            while(elapsed<.45f)
            {
                elapsed+=Time.deltaTime;float t=Mathf.Clamp01(elapsed/.45f);
                visual.localPosition=restPosition+Vector3.up*(Mathf.Sin(t*Mathf.PI*.7f)*.7f)+Vector3.back*(.13f*t);
                visual.localRotation=restRotation*Quaternion.Euler(-35*t,0,65*t);
                float alpha=1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,1f,t));
                foreach(Part part in parts)
                {
                    Color color=part.Color;color.a=alpha;part.Properties.SetColor(BaseColor,color);part.Renderer.SetPropertyBlock(part.Properties);
                }
                yield return null;
            }
            routine=null;
        }
        public void ResetPose()
        {
            if(routine!=null){StopCoroutine(routine);routine=null;}
            if(visual!=null){visual.localPosition=restPosition;visual.localRotation=restRotation;visual.localScale=restScale;}
            foreach(Part part in parts)if(part.Renderer!=null){part.Renderer.sharedMaterials=part.Original;part.Renderer.SetPropertyBlock(part.OriginalProperties);}
        }
    }
}

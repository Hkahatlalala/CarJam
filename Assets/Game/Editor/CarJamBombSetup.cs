#if UNITY_EDITOR
using System;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarJamEditor
{
    public static class CarJamBombSetup
    {
        const string Art = "Assets/Game/Art/";
        [MenuItem("CarJam/Mechanics/Apply Step Bomb")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            string path=Art+"Prefabs/Car.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try{ConfigureVehicle(root);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();Debug.Log("[CarJam][Bomb] Sphere cargo, visible step counter and burst configured.");
        }
        internal static void ConfigureVehicle(GameObject root)
        {
            Material black=Mat("BombShell",new Color32(37,43,53,255)),red=Mat("BombBand",new Color32(230,71,62,255)),gold=Mat("BombFuse",new Color32(255,194,64,255));
            Transform body=root.transform.Find("VehicleVisuals/BodyPivot");
            if(body==null)throw new InvalidOperationException("Vehicle BodyPivot missing.");
            Remove(body,"BombCargo");Remove(root.transform,"BombBurst");
            var cargo=new GameObject("BombCargo");cargo.transform.SetParent(body,false);cargo.transform.localPosition=new Vector3(0,.31f,-.025f);
            Primitive("BombSphere",cargo.transform,PrimitiveType.Sphere,black,Vector3.zero,new Vector3(.22f,.22f,.22f));
            Primitive("RedBase",cargo.transform,PrimitiveType.Cylinder,red,new Vector3(0,-.085f,0),new Vector3(.18f,.016f,.18f));
            Primitive("FuseNeck",cargo.transform,PrimitiveType.Cylinder,gold,new Vector3(0,.11f,0),new Vector3(.046f,.018f,.046f));
            var fuse=Primitive("Fuse",cargo.transform,PrimitiveType.Capsule,gold,new Vector3(.025f,.147f,0),new Vector3(.014f,.029f,.014f));fuse.localRotation=Quaternion.Euler(0,0,-45);
            Primitive("FuseTip",cargo.transform,PrimitiveType.Sphere,red,new Vector3(.045f,.168f,0),Vector3.one*.024f);
            var face=new GameObject("CounterFace");face.transform.SetParent(cargo.transform,false);
            var text=new GameObject("Steps",typeof(TextMeshPro)).GetComponent<TextMeshPro>();text.transform.SetParent(face.transform,false);
            text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Art+"Fonts/Fredoka-Bold SDF.asset");text.text="3";text.alignment=TextAlignmentOptions.Center;
            text.fontSize=1.35f;text.enableAutoSizing=true;text.fontSizeMax=1.35f;text.fontSizeMin=.55f;
            text.rectTransform.sizeDelta=new Vector2(.15f,.14f);text.rectTransform.localPosition=Vector3.zero;
            text.color=new Color32(255,236,168,255);text.fontStyle=FontStyles.Bold;text.textWrappingMode=TextWrappingModes.NoWrap;
            var burst=new GameObject("BombBurst");burst.transform.SetParent(root.transform,false);
            var particles=burst.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=particles.main;main.playOnAwake=false;main.loop=false;main.duration=.3f;main.startLifetime=new ParticleSystem.MinMaxCurve(.22f,.38f);main.startSpeed=new ParticleSystem.MinMaxCurve(.4f,.85f);main.startSize=new ParticleSystem.MinMaxCurve(.025f,.055f);main.maxParticles=24;main.gravityModifier=.3f;main.simulationSpace=ParticleSystemSimulationSpace.World;main.useUnscaledTime=false;
            var emission=particles.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,20)});
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.025f;
            var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/OilBead.asset");renderer.sharedMaterial=gold;
            foreach(Renderer part in cargo.GetComponentsInChildren<Renderer>()){part.shadowCastingMode=ShadowCastingMode.Off;part.receiveShadows=false;}
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;cargo.SetActive(false);
            var view=root.GetComponent<CarBombView>()??root.AddComponent<CarBombView>();var data=new SerializedObject(view);
            if(root.GetComponent<CarBombExplosion>()==null)root.AddComponent<CarBombExplosion>();
            data.FindProperty("cargo").objectReferenceValue=cargo;data.FindProperty("counterFace").objectReferenceValue=face.transform;
            data.FindProperty("count").objectReferenceValue=text;data.FindProperty("explosion").objectReferenceValue=particles;data.ApplyModifiedPropertiesWithoutUndo();
            var car=new SerializedObject(root.GetComponent<CarController>());var array=car.FindProperty("carRenderers");var parts=root.GetComponentsInChildren<Renderer>(true);array.arraySize=parts.Length;
            for(int i=0;i<parts.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=parts[i];car.ApplyModifiedPropertiesWithoutUndo();
        }
        static void Remove(Transform parent,string name){var old=parent.Find(name);if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);}
        static Transform Primitive(string name,Transform parent,PrimitiveType type,Material material,Vector3 position,Vector3 scale)
        {
            var item=GameObject.CreatePrimitive(type);item.name=name;item.transform.SetParent(parent,false);item.transform.localPosition=position;item.transform.localScale=scale;
            UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());item.GetComponent<Renderer>().sharedMaterial=material;return item.transform;
        }
        static Material Mat(string name,Color color)
        {
            string path=Art+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.35f);EditorUtility.SetDirty(m);return m;
        }
    }
}
#endif

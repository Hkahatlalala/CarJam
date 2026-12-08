#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CarJam;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarJamEditor
{
    public static class CarJamVehicleArtSetup
    {
        private const string Art = "Assets/Game/Art";
        private const string PrefabPath = Art + "/Prefabs/Car.prefab";

        [MenuItem("CarJam/Build Vehicle Model and Exhaust")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before rebuilding the vehicle.");
            Folder(Art + "/Models"); Folder(Art + "/Materials");
            Material paint = Material("VehiclePaint", new Color32(54,117,221,255), .22f);
            Material glass = Material("VehicleGlass", new Color32(42,117,158,255), .48f);
            Material rubber = Material("VehicleRubber", new Color32(65,84,107,255), .08f);
            Material chrome = Material("VehicleTrim", new Color32(211,223,220,255), .45f);
            Material white = Material("VehicleIvory", new Color32(255,249,222,255), .25f);
            Material red = Material("VehicleTailLight", new Color32(231,78,64,255), .30f);
            Material arrow = Material("VehicleDirection", new Color32(255,249,222,255), 0f, true);
            Material arrowOutline = Material("VehicleDirectionOutline", new Color32(29,62,68,255), 0f, true);
            Material smoke = AssetDatabase.LoadAssetAtPath<Material>(Art + "/Materials/VehicleExhaust.mat");
            Shader smokeShader = Shader.Find("CarJam/Soft Exhaust");
            if (smokeShader == null) throw new InvalidOperationException("CarJam exhaust shader has not imported.");
            if (smoke == null) { smoke = new Material(smokeShader); AssetDatabase.CreateAsset(smoke, Art + "/Materials/VehicleExhaust.mat"); }
            smoke.shader = smokeShader;
            smoke.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(smoke);

            Mesh chassis = SaveMesh(BeveledBox(.31f,.12f,.51f,.032f), "VehicleBody");
            Mesh cabin = SaveMesh(Cabin(), "VehicleCabin");
            Mesh roof = SaveMesh(BeveledBox(.238f,.025f,.18f,.008f), "VehicleRoof");
            Mesh marker = SaveMesh(Arrow(), "VehicleDirection");
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                // Retain the original prefab GUID, behaviour and world collision footprint.
                if (root.TryGetComponent(out MeshRenderer oldRenderer)) UnityEngine.Object.DestroyImmediate(oldRenderer);
                if (root.TryGetComponent(out MeshFilter oldFilter)) UnityEngine.Object.DestroyImmediate(oldFilter);
                Transform previous = root.transform.Find("VehicleVisuals");
                if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                root.transform.localScale = Vector3.one;
                BoxCollider collider = root.GetComponent<BoxCollider>();
                collider.size = new Vector3(.3f,.2f,.5f); collider.center = Vector3.zero;
                Transform visual = Empty("VehicleVisuals",root.transform,Vector3.zero);
                Transform body = Empty("BodyPivot",visual,Vector3.zero);
                var painted = new List<Renderer>();
                painted.Add(MeshPart("Body",body,chassis,paint,new Vector3(0,-.015f,0)));
                MeshPart("GlassCabin",body,cabin,glass,Vector3.zero);
                painted.Add(MeshPart("Roof",body,roof,paint,new Vector3(0,.177f,-.025f)));
                Cube("Chassis",body,rubber,new Vector3(0,-.070f,0),new Vector3(.285f,.035f,.44f));
                // A ground arrow can sit behind the car in the tilted camera view.
                // Keep a contrasting heading on the highest roof surface for all four directions.
                Renderer roofHeading=MeshPart("RoofHeading",body,marker,arrowOutline,new Vector3(0,.195f,-.025f));
                roofHeading.transform.localScale=new Vector3(.67f,1f,.67f);
                roofHeading.shadowCastingMode=ShadowCastingMode.Off;roofHeading.receiveShadows=false;
                Cube("FrontBumper",body,chrome,new Vector3(0,-.035f,.255f),new Vector3(.255f,.032f,.024f));
                Cube("RearBumper",body,rubber,new Vector3(0,-.035f,-.255f),new Vector3(.25f,.027f,.022f));
                for (int side=-1;side<=1;side+=2)
                {
                    Cube("Headlight",body,white,new Vector3(side*.099f,.015f,.255f),new Vector3(.067f,.031f,.012f));
                    Cube("TailLight",body,red,new Vector3(side*.106f,.008f,-.255f),new Vector3(.050f,.025f,.012f));
                    Cube("Mirror",body,paint,new Vector3(side*.168f,.082f,.059f),new Vector3(.033f,.023f,.047f));
                    Cube("DoorPillar",body,paint,new Vector3(side*.121f,.106f,-.036f),new Vector3(.008f,.116f,.018f));
                }
                Cube("HoodAccent",body,white,new Vector3(0,.049f,.19f),new Vector3(.048f,.008f,.088f));
                Cube("RearWindowTrim",body,chrome,new Vector3(0,.071f,-.16f),new Vector3(.22f,.012f,.012f));
                Cube("FrontGrille",body,rubber,new Vector3(0,-.002f,.262f),new Vector3(.078f,.020f,.006f));
                Cube("ExhaustPipe",body,chrome,new Vector3(.09f,-.065f,-.267f),new Vector3(.026f,.025f,.038f));
                Transform[] wheels = new Transform[4];
                for (int i=0;i<4;i++)
                {
                    float x=(i%2==0?-1:1)*.153f, z=i<2?.159f:-.159f;
                    Transform wheel=Empty(i<2?"FrontWheel":"RearWheel",visual,new Vector3(x,-.048f,z));
                    wheels[i]=wheel;
                    Primitive("Tire",wheel,PrimitiveType.Cylinder,rubber,Vector3.zero,new Vector3(.13f,.018f,.13f),Quaternion.Euler(0,0,90));
                    Primitive("WheelHub",wheel,PrimitiveType.Cylinder,chrome,Vector3.zero,new Vector3(.064f,.019f,.064f),Quaternion.Euler(0,0,90));
                }
                Renderer direction = MeshPart("StartDirection",visual,marker,arrowOutline,new Vector3(0,-.100f,.388f));
                direction.shadowCastingMode=ShadowCastingMode.Off;direction.receiveShadows=false;
                Renderer directionFill = MeshPart("DirectionFill",direction.transform,marker,arrow,new Vector3(0,.001f,0));
                directionFill.transform.localScale = new Vector3(.72f,1f,.72f);
                directionFill.shadowCastingMode=ShadowCastingMode.Off;directionFill.receiveShadows=false;
                ParticleSystem exhaust = BuildExhaust(visual,smoke);
                CarVisualController presentation=root.GetComponent<CarVisualController>();
                if(presentation==null)presentation=root.AddComponent<CarVisualController>();
                foreach(Renderer part in body.GetComponentsInChildren<Renderer>(true))
                    if(part.sharedMaterial==paint && !painted.Contains(part))painted.Add(part);
                Set(presentation,"bodyPivot",body); SetArray(presentation,"wheels",wheels);
                SetArray(presentation,"paintedParts",painted.ToArray()); Set(presentation,"directionMarker",direction);Set(presentation,"exhaust",exhaust);
                CarJamOilLeakSetup.ConfigureVehicle(root);
                CarJamBombSetup.ConfigureVehicle(root);
                SetArray(root.GetComponent<CarController>(),"carRenderers",root.GetComponentsInChildren<Renderer>(true));
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][Vehicle] Low-poly model, start arrow, rolling wheels and movement-only exhaust built. Collision footprint remains 0.3 x 0.2 x 0.5.");
        }

        private static ParticleSystem BuildExhaust(Transform parent,Material material)
        {
            Transform anchor=Empty("Exhaust",parent,new Vector3(.09f,-.063f,-.282f));
            anchor.localRotation=Quaternion.Euler(-12f,180f,0f);
            ParticleSystem particles=anchor.gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=particles.main;
            main.playOnAwake=false;main.loop=true;main.duration=2;main.maxParticles=32;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.useUnscaledTime=false;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.65f,.95f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.035f,.075f);
            main.startSize=new ParticleSystem.MinMaxCurve(.075f,.115f);
            main.startColor=new Color(.55f,.60f,.57f,.65f);
            var emission=particles.emission;emission.rateOverTime=12f;
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=12f;shape.radius=.008f;
            var velocity=particles.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.y=.06f;
            var size=particles.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0,.45f,1,2.1f));
            var colors=particles.colorOverLifetime;colors.enabled=true;
            Gradient gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.85f,.12f),new GradientAlphaKey(0,1)});
            colors.color=gradient;
            ParticleSystemRenderer renderer=particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            return particles;
        }

        private static void Folder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            int slash=path.LastIndexOf('/');Folder(path.Substring(0,slash));
            AssetDatabase.CreateFolder(path.Substring(0,slash),path.Substring(slash+1));
        }
        internal static Material Material(string name,Color color,float smoothness,bool unlit=false)
        {
            string path=Art+"/Materials/"+name+".mat";
            Material result=AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader=Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit");
            if(shader==null)throw new InvalidOperationException("Required URP shader is missing.");
            if(result==null){result=new Material(shader);AssetDatabase.CreateAsset(result,path);}
            result.shader=shader;result.SetColor("_BaseColor",color);
            if(result.HasProperty("_Smoothness"))result.SetFloat("_Smoothness",smoothness);
            EditorUtility.SetDirty(result);return result;
        }
        internal static Transform Empty(string name,Transform parent,Vector3 position)
        {
            var result=new GameObject(name).transform;result.SetParent(parent,false);result.localPosition=position;return result;
        }
        internal static Renderer MeshPart(string name,Transform parent,Mesh mesh,Material material,Vector3 position)
        {
            Transform part=Empty(name,parent,position);part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;return renderer;
        }
        internal static void Cube(string name,Transform parent,Material material,Vector3 position,Vector3 scale)
            =>Primitive(name,parent,PrimitiveType.Cube,material,position,scale,Quaternion.identity);
        private static void Primitive(string name,Transform parent,PrimitiveType type,Material material,Vector3 position,Vector3 scale,Quaternion rotation)
        {
            GameObject part=GameObject.CreatePrimitive(type);part.name=name;part.transform.SetParent(parent,false);
            part.transform.localPosition=position;part.transform.localRotation=rotation;part.transform.localScale=scale;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());part.GetComponent<Renderer>().sharedMaterial=material;
        }
        internal static Mesh SaveMesh(Mesh mesh,string name)
        {
            mesh.name=name;mesh.RecalculateNormals();mesh.RecalculateBounds();string path=Art+"/Models/"+name+".asset";
            Mesh asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(asset==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            EditorUtility.CopySerialized(mesh,asset);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(asset);return asset;
        }
        private static void Set(UnityEngine.Object target,string field,UnityEngine.Object value)
        {
            var data=new SerializedObject(target);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetArray<T>(UnityEngine.Object target,string field,T[] values) where T:UnityEngine.Object
        {
            var data=new SerializedObject(target);var array=data.FindProperty(field);array.arraySize=values.Length;
            for(int i=0;i<values.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=values[i];data.ApplyModifiedPropertiesWithoutUndo();
        }
        private sealed class MeshData
        {
            readonly List<Vector3> vertices=new List<Vector3>();readonly List<int> triangles=new List<int>();
            public void Triangle(Vector3 a,Vector3 b,Vector3 c){int n=vertices.Count;vertices.AddRange(new[]{a,b,c});triangles.AddRange(new[]{n,n+1,n+2});}
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){Triangle(a,b,c);Triangle(a,c,d);}
            public Mesh Mesh(){var result=new Mesh();result.SetVertices(vertices);result.SetTriangles(triangles,0);return result;}
        }
        internal static Mesh BeveledBox(float width,float height,float length,float bevel)
        {
            var data=new MeshData();var rings=new Vector3[4][];
            for(int r=0;r<4;r++)
            {
                float inset=r==0||r==3?bevel:0, x=width*.5f-inset,z=length*.5f-inset;
                float corner=Mathf.Min(bevel,Mathf.Min(x,z)*.4f);
                float y=r==0?-height*.5f:r==1?-height*.5f+bevel:r==2?height*.5f-bevel:height*.5f;
                rings[r]=new[]{new Vector3(-x+corner,y,-z),new Vector3(-x,y,-z+corner),new Vector3(-x,y,z-corner),new Vector3(-x+corner,y,z),new Vector3(x-corner,y,z),new Vector3(x,y,z-corner),new Vector3(x,y,-z+corner),new Vector3(x-corner,y,-z)};
            }
            for(int r=0;r<3;r++)for(int i=0;i<8;i++){int j=(i+1)%8;data.Quad(rings[r][i],rings[r][j],rings[r+1][j],rings[r+1][i]);}
            for(int i=0;i<8;i++){int j=(i+1)%8;data.Triangle(new Vector3(0,height*.5f,0),rings[3][i],rings[3][j]);data.Triangle(new Vector3(0,-height*.5f,0),rings[0][j],rings[0][i]);}
            return data.Mesh();
        }
        private static Mesh Cabin()
        {
            var m=new MeshData();float x=.12f, y=.044f,top=.174f;
            Vector3 a=new Vector3(-x,y,-.165f),b=new Vector3(-x,y,.128f),c=new Vector3(x,y,.128f),d=new Vector3(x,y,-.165f);
            Vector3 e=new Vector3(-.111f,top,-.112f),f=new Vector3(-.111f,top,.060f),g=new Vector3(.111f,top,.060f),h=new Vector3(.111f,top,-.112f);
            m.Quad(e,f,g,h);m.Quad(d,c,b,a);m.Quad(b,c,g,f);m.Quad(d,a,e,h);m.Quad(a,b,f,e);m.Quad(c,d,h,g);return m.Mesh();
        }
        private static Mesh Arrow()
        {
            var m=new MeshData();m.Triangle(new Vector3(-.095f,0,0),new Vector3(0,0,.125f),new Vector3(.095f,0,0));
            m.Quad(new Vector3(-.035f,0,-.11f),new Vector3(-.035f,0,.015f),new Vector3(.035f,0,.015f),new Vector3(.035f,0,-.11f));return m.Mesh();
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CarJam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CarJamEditor
{
    [InitializeOnLoad]
    public static class CarJamDoorSetup
    {
        const string Art = "Assets/Game/Art/";
        const string CatalogPath = "Assets/Game/Data/LevelCatalog.asset";
        const string TestKey = "CarJam.RoadMechanicTest";
        static CarJamDoorSetup() => EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            int number = SessionState.GetInt(TestKey, 0); SessionState.EraseInt(TestKey);
            if (number == 0) return;
            LevelProgress.BeginGameplayAtLevelNumber(number, AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath).Count);
            SceneManager.LoadScene("MainGame");
        };
        [MenuItem("CarJam/Play Test Levels/Level 19 - Locked Road")]
        public static void PlayLock() => Play(19);
        [MenuItem("CarJam/Play Test Levels/Level 20 - Door And Button")]
        public static void PlayDoor() => Play(20);
        static void Play(int number)
        {
            if (EditorApplication.isPlaying)
            {
                Time.timeScale = 1;
                LevelProgress.BeginGameplayAtLevelNumber(number, AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath).Count);
                SceneManager.LoadScene("MainGame"); return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetInt(TestKey, number);
            EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity"); EditorApplication.EnterPlaymode();
        }
        [MenuItem("CarJam/Mechanics/Apply Locked Road And Door Button")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play first.");
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog.Count != 18 && catalog.Count != 20) throw new InvalidOperationException("Expected 18 previous levels or 20 with tests appended.");
            Material body = MaterialAt("MechanicNavy", new Color32(45, 56, 79, 255));
            Material accent = BarrierPairMaterial(); EnsureBarrierAssets();
            Material lockHazard = HazardMaterial();
            Material cream = MaterialAt("MechanicIvory", new Color32(255, 247, 218, 255));
            Build("LockedRoad", DoorButtonKind.Lock, body, lockHazard, cream);
            Build("RoadButton", DoorButtonKind.Button, body, accent, cream);
            Build("Door", DoorButtonKind.Door, body, accent, cream);
            var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            var loader = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<LevelLoader>());
            foreach (var entry in new[]{("lockedRoadPrefab","LockedRoad"),("roadButtonPrefab","RoadButton"),("doorPrefab","Door")})
                loader.FindProperty(entry.Item1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Prefabs/" + entry.Item2 + ".prefab");
            loader.ApplyModifiedPropertiesWithoutUndo(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            var serialized = new SerializedObject(catalog); var levels = serialized.FindProperty("levels"); levels.arraySize = 20;
            for (int number = 19; number <= 20; number++)
            {
                string path = "Assets/Game/Data/Levels/Level_" + number.ToString("000") + ".json";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (json == null || !LevelLoader.TryParseLevelJson(json.text, out _, out string error))
                    throw new InvalidOperationException("Invalid test level " + number);
                levels.GetArrayElementAtIndex(number - 1).objectReferenceValue = json;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][DoorSetup] Locked roads, door/button prefabs and appended tests 19–20 configured; slots 1–18 preserved.");
        }
        [MenuItem("CarJam/Mechanics/Refresh Hazard Lock Base")]
        public static void ApplyLockMark()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play first.");
            Material hazard = HazardMaterial();
            Build("LockedRoad", DoorButtonKind.Lock, hazard, hazard, hazard);
            AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][LockBase] Yellow/black hazard stripes on the rounded base; road surface preserved.");
        }
        [MenuItem("CarJam/Mechanics/Refresh Barrier And Button Visuals")]
        public static void RefreshBarrierVisuals()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play first.");
            Material body=MaterialAt("MechanicNavy",new Color32(45,56,79,255));
            Material cream=MaterialAt("MechanicIvory",new Color32(255,247,218,255));
            Material accent=BarrierPairMaterial();EnsureBarrierAssets();
            Build("RoadButton",DoorButtonKind.Button,body,accent,cream);Build("Door",DoorButtonKind.Door,body,accent,cream);
            AssetDatabase.SaveAssets();Debug.Log("[CarJam][Barrier] Hinged white/red arm raises upright; matching glowing circular button depresses and turns dark gray. No scene/level/catalog changes.");
        }
        static Material BarrierPairMaterial()
        {
            const string path=Art+"Materials/BarrierPair.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",new Color32(73,146,255,255));material.SetFloat("_Smoothness",.3f);material.SetFloat("_Metallic",.05f);
            material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.black);EditorUtility.SetDirty(material);return material;
        }
        static void EnsureBarrierAssets()
        {
            var metal=MaterialAt("BarrierMetal",new Color32(181,191,201,255));metal.SetFloat("_Cull",0);EditorUtility.SetDirty(metal);MaterialAt("BarrierWhite",new Color32(255,252,240,255));MaterialAt("BarrierRed",new Color32(233,62,59,255));
            Shader shader=Shader.Find("CarJam/Button Halo");if(shader==null||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Button halo shader missing or invalid.");
            const string materialPath=Art+"Materials/ButtonHalo.mat";var halo=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(halo==null){halo=new Material(shader);AssetDatabase.CreateAsset(halo,materialPath);}halo.shader=shader;EditorUtility.SetDirty(halo);
            var mesh=new Mesh{name="ButtonHaloQuad"};mesh.vertices=new[]{new Vector3(-.17f,0,-.17f),new Vector3(.17f,0,-.17f),new Vector3(.17f,0,.17f),new Vector3(-.17f,0,.17f)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();
            var verts=new List<Vector3>();var indices=new List<int>();
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=verts.Count;
                foreach(var polar in new[]{new Vector2(a,.148f),new Vector2(b,.148f),new Vector2(b,.127f),new Vector2(a,.127f)})verts.Add(new Vector3(Mathf.Cos(polar.x)*polar.y,.169f,Mathf.Sin(polar.x)*polar.y));
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                // Hollow riser: keep the depressed centre visible instead of covering it with a solid cylinder.
                foreach(float radius in new[]{.148f,.127f})
                {
                    int k=verts.Count;verts.AddRange(new[]{new Vector3(Mathf.Cos(a)*radius,.114f,Mathf.Sin(a)*radius),new Vector3(Mathf.Cos(b)*radius,.114f,Mathf.Sin(b)*radius),new Vector3(Mathf.Cos(b)*radius,.169f,Mathf.Sin(b)*radius),new Vector3(Mathf.Cos(a)*radius,.169f,Mathf.Sin(a)*radius)});
                    indices.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                }
            }
            var bezel=new Mesh{name="ButtonBezel"};bezel.SetVertices(verts);bezel.SetTriangles(indices,0);bezel.RecalculateNormals();bezel.RecalculateBounds();
            const string bezelPath=Art+"Models/ButtonBezel.asset";var oldBezel=AssetDatabase.LoadAssetAtPath<Mesh>(bezelPath);
            if(oldBezel==null)AssetDatabase.CreateAsset(bezel,bezelPath);else{EditorUtility.CopySerialized(bezel,oldBezel);EditorUtility.SetDirty(oldBezel);UnityEngine.Object.DestroyImmediate(bezel);}
            const string meshPath=Art+"Models/ButtonHaloQuad.asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(previous==null)AssetDatabase.CreateAsset(mesh,meshPath);else{EditorUtility.CopySerialized(mesh,previous);EditorUtility.SetDirty(previous);UnityEngine.Object.DestroyImmediate(mesh);}
        }

        static Material HazardMaterial()
        {
            const string path = Art + "Materials/MechanicLockHazard.mat";
            Shader shader = Shader.Find("CarJam/HazardLockBase");
            if (shader == null) throw new InvalidOperationException("Missing hazard lock shader.");
            var value = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (value == null) { value = new Material(shader); AssetDatabase.CreateAsset(value, path); }
            value.shader = shader;
            value.SetColor("_Yellow", new Color(1, .77f, .08f, 1));
            value.SetColor("_Black", new Color(.09f, .115f, .14f, 1));
            value.SetFloat("_Pitch", .255f);
            EditorUtility.SetDirty(value); return value;
        }
        static void Build(string name, DoorButtonKind kind, Material body, Material accent, Material cream)
        {
            var root = new GameObject(name); var tinted = new List<Renderer>(); var glows=new List<Renderer>(); Renderer status=null;
            Material metal=null,white=null,red=null;
            if(kind!=DoorButtonKind.Lock){EnsureBarrierAssets();metal=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/BarrierMetal.mat");white=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/BarrierWhite.mat");red=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/BarrierRed.mat");}
            try
            {
                var mechanic = root.AddComponent<DoorButtonTile>(); Transform moving = null;
                if (kind == DoorButtonKind.Lock)
                {
                    // The lock prefab carries the base material, with no overlay geometry.
                    var lockData = new SerializedObject(mechanic);
                    lockData.FindProperty("lockBaseMaterial").objectReferenceValue = accent;
                    lockData.ApplyModifiedPropertiesWithoutUndo();
                }
                else if (kind == DoorButtonKind.Button)
                {
                    Part(root.transform,"ButtonBase",PrimitiveType.Cylinder,body,new Vector3(0,.101f,0),new Vector3(.32f,.015f,.32f));
                    var bezel=new GameObject("SilverBezel",typeof(MeshFilter),typeof(MeshRenderer));bezel.transform.SetParent(root.transform,false);
                    bezel.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/ButtonBezel.asset");bezel.GetComponent<MeshRenderer>().sharedMaterial=metal;
                    moving=new GameObject("PressAssembly").transform;moving.SetParent(root.transform,false);moving.localPosition=new Vector3(0,.184f,0);
                    tinted.Add(Part(moving,"PressPlate",PrimitiveType.Cylinder,accent,Vector3.zero,new Vector3(.248f,.012f,.248f)));
                    var halo=new GameObject("ButtonGlow",typeof(MeshFilter),typeof(MeshRenderer));halo.transform.SetParent(root.transform,false);halo.transform.localPosition=Vector3.up*.171f;
                    halo.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/ButtonHaloQuad.asset");
                    var haloRenderer=halo.GetComponent<MeshRenderer>();haloRenderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/ButtonHalo.mat");glows.Add(haloRenderer);
                }
                else
                {
                    Part(root.transform,"CabinetFoot",PrimitiveType.Cube,metal,new Vector3(-.35f,.103f,0),new Vector3(.225f,.035f,.225f));
                    tinted.Add(Part(root.transform,"ChannelCabinet",PrimitiveType.Cube,accent,new Vector3(-.35f,.272f,0),new Vector3(.18f,.31f,.18f)));
                    Part(root.transform,"CabinetCap",PrimitiveType.Cube,metal,new Vector3(-.35f,.438f,0),new Vector3(.205f,.045f,.205f));
                    foreach(float offset in new[]{-.067f,.067f})
                        Part(root.transform,"SilverTrim",PrimitiveType.Cube,metal,new Vector3(-.35f+offset,.27f,-.093f),new Vector3(.012f,.29f,.008f));
                    var hinge=Part(root.transform,"Hinge",PrimitiveType.Cylinder,body,new Vector3(-.35f,.404f,-.052f),new Vector3(.115f,.022f,.115f));hinge.transform.localRotation=Quaternion.Euler(90,0,0);
                    var hingeCap=Part(root.transform,"HingeCap",PrimitiveType.Cylinder,metal,new Vector3(-.35f,.404f,-.078f),new Vector3(.066f,.006f,.066f));hingeCap.transform.localRotation=Quaternion.Euler(90,0,0);
                    moving=new GameObject("BarrierPivot").transform;moving.SetParent(root.transform,false);moving.localPosition=new Vector3(-.35f,.404f,0);
                    Part(moving,"BarrierArm",PrimitiveType.Cube,white,new Vector3(.353f,0,0),new Vector3(.706f,.105f,.09f));
                    Part(moving,"BlackEndCap",PrimitiveType.Cube,body,new Vector3(.704f,0,0),new Vector3(.035f,.113f,.10f));
                    foreach(float side in new[]{-.046f,.046f})for(int i=0;i<3;i++)
                        Part(moving,"RedReflector",PrimitiveType.Cube,red,new Vector3(.17f+i*.185f,0,side),new Vector3(.115f,.073f,.005f));
                    for(int i=0;i<3;i++)Part(moving,"TopRedReflector",PrimitiveType.Cube,red,new Vector3(.17f+i*.185f,.054f,0),new Vector3(.115f,.005f,.073f));
                    status=Part(root.transform,"StateLamp",PrimitiveType.Cylinder,white,new Vector3(-.35f,.466f,0),new Vector3(.065f,.004f,.065f));
                }
                var data=new SerializedObject(mechanic);data.FindProperty("movingPart").objectReferenceValue=moving;
                var colors=data.FindProperty("tintedParts");colors.arraySize=tinted.Count;
                for(int i=0;i<tinted.Count;i++)colors.GetArrayElementAtIndex(i).objectReferenceValue=tinted[i];
                data.FindProperty("statusLight").objectReferenceValue=status;var glowData=data.FindProperty("glowParts");glowData.arraySize=glows.Count;for(int i=0;i<glows.Count;i++)glowData.GetArrayElementAtIndex(i).objectReferenceValue=glows[i];
                data.ApplyModifiedPropertiesWithoutUndo();
                foreach(Renderer renderer in root.GetComponentsInChildren<Renderer>()){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
                PrefabUtility.SaveAsPrefabAsset(root,Art+"Prefabs/"+name+".prefab");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        static Renderer Part(Transform parent,string name,PrimitiveType type,Material material,Vector3 position,Vector3 scale)
        {
            var item=GameObject.CreatePrimitive(type);item.name=name;item.transform.SetParent(parent,false);item.transform.localPosition=position;item.transform.localScale=scale;
            UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());var renderer=item.GetComponent<Renderer>();renderer.sharedMaterial=material;return renderer;
        }
        static Material MaterialAt(string name,Color color)
        {
            string path=Art+"Materials/"+name+".mat";var value=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(value==null){value=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(value,path);}
            value.SetColor("_BaseColor",color);EditorUtility.SetDirty(value);return value;
        }
    }
}
#endif

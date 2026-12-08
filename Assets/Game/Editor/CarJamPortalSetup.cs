#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CarJamEditor
{
    [InitializeOnLoad]
    public static class CarJamPortalSetup
    {
        const string Art = "Assets/Game/Art/";
        const string TestKey = "CarJam.RequestedMechanicTest";
        static int CatalogCount => AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/LevelCatalog.asset").Count;
        static CarJamPortalSetup() => EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            int level = SessionState.GetInt(TestKey, 0); SessionState.EraseInt(TestKey);
            if (level == 0) return;
            LevelProgress.BeginGameplayAtLevelNumber(level, CatalogCount); SceneManager.LoadScene("MainGame");
        };
        [MenuItem("CarJam/Play Test Levels/Level 17 - Bomb")]
        static void PlayBomb() => Play(17);
        [MenuItem("CarJam/Play Test Levels/Level 18 - Portal")]
        static void PlayPortal() => Play(18);
        static void Play(int level)
        {
            if (EditorApplication.isPlaying)
            { Time.timeScale = 1; LevelProgress.BeginGameplayAtLevelNumber(level, CatalogCount); SceneManager.LoadScene("MainGame"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetInt(TestKey, level);
            EditorSceneManager.OpenScene("Assets/Game/Scenes/HomeScreen.unity"); EditorApplication.EnterPlaymode();
        }

        [MenuItem("CarJam/Mechanics/Apply Portal And Test Levels")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            RefreshVisual();
            var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            var loader = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<LevelLoader>());
            loader.FindProperty("portalPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Prefabs/Portal.prefab"); loader.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/Game/Data/LevelCatalog.asset");
            if (catalog.Count != 16 && catalog.Count < 18) throw new InvalidOperationException("Expected 16 original levels or at least 18 registered levels.");
            var serialized = new SerializedObject(catalog); var levels = serialized.FindProperty("levels"); levels.arraySize = Math.Max(levels.arraySize,18);
            for (int i = 17; i <= 18; i++)
            {
                string path = "Assets/Game/Data/Levels/Level_" + i.ToString("000") + ".json";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (json == null || !LevelLoader.TryParseLevelJson(json.text, out _, out string error)) throw new InvalidOperationException("Invalid test level " + i);
                levels.GetArrayElementAtIndex(i - 1).objectReferenceValue = json;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][Portal] Paired portal model configured; original 16 slots preserved, bomb 17 and portal 18 appended.");
        }
        [MenuItem("CarJam/Mechanics/Refresh Portal Arrow And Tag Visuals")]
        public static void RefreshVisual()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Material navy = MaterialAt("PortalBase", new Color32(40, 52, 83, 255));
            Material color = MaterialAt("PortalColor", new Color32(166, 97, 244, 255));
            Material white = MaterialAt("PortalTagWhite", new Color32(255, 249, 239, 255));
            Material arrowLight = MaterialAt("PortalLight", new Color32(255, 225, 139, 255));
            Save(Ring(),"PortalRing"); Save(Arrow(),"PortalFlowArrow"); Save(Disc(),"PortalTagDisc");
            Save(Make("PortalTagPin",new List<Vector3>{new Vector3(-.068f,-.065f,0),new Vector3(.068f,-.065f,0),new Vector3(0,-.17f,0)},new List<int>{0,1,2}),"PortalTagPin");
            Mesh MeshAt(string name)=>AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/"+name+".asset");
            var root = new GameObject("Portal");
            try
            {
                var portal = root.AddComponent<PortalTile>(); var tinted = new List<Renderer>(); var tagFills=new List<Renderer>(); var tagBorders=new List<Renderer>();
                Primitive(root.transform,"Base",PrimitiveType.Cylinder,navy,new Vector3(0,.115f,0),new Vector3(.74f,.018f,.74f));
                tinted.Add(Part(root.transform,"PortalRing",MeshAt("PortalRing"),color));
                Primitive(root.transform,"Centre",PrimitiveType.Cylinder,navy,new Vector3(0,.14f,0),new Vector3(.51f,.01f,.51f));
                var flow=new GameObject("SpinningSwirl");flow.transform.SetParent(root.transform,false);
                var arrows=new List<Transform>();
                for(int i=0;i<5;i++)
                {
                    var arrow=Part(flow.transform,"FlowArrow"+i,MeshAt("PortalFlowArrow"),arrowLight);arrows.Add(arrow.transform);
                    float angle=(90+i*72)*Mathf.Deg2Rad;var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    arrow.transform.localScale=Vector3.one*1.2f;arrow.transform.localPosition=radial*.16f+Vector3.up*.158f;arrow.transform.localRotation=Quaternion.LookRotation(-radial,Vector3.up);
                }
                Primitive(root.transform,"TagStem",PrimitiveType.Cylinder,navy,new Vector3(0,.30f,.22f),new Vector3(.014f,.12f,.014f));
                var face = new GameObject("Billboard"); face.transform.SetParent(root.transform,false); face.transform.localPosition=new Vector3(0,.53f,.22f);
                tagBorders.Add(Part(face.transform,"PinOutline",MeshAt("PortalTagPin"),white));
                var pin=Part(face.transform,"PinColor",MeshAt("PortalTagPin"),color); pin.transform.localScale=Vector3.one*.80f;pin.transform.localPosition=new Vector3(0,-.006f,-.003f);tagFills.Add(pin);
                tagBorders.Add(Part(face.transform,"TagOutline",MeshAt("PortalTagDisc"),white));
                var fill=Part(face.transform,"TagColor",MeshAt("PortalTagDisc"),color);fill.transform.localScale=Vector3.one*.81f;fill.transform.localPosition=new Vector3(0,0,-.006f);tagFills.Add(fill);
                var label=new GameObject("Label",typeof(TextMeshPro)).GetComponent<TextMeshPro>();label.transform.SetParent(face.transform,false);
                label.transform.localPosition=new Vector3(0,.002f,-.012f);label.rectTransform.sizeDelta=new Vector2(.18f,.18f);
                label.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Art+"Fonts/Fredoka-Bold SDF.asset");
                label.fontSize=2;label.fontSizeMin=.7f;label.fontSizeMax=2;label.enableAutoSizing=true;
                label.text="A";label.alignment=TextAlignmentOptions.Center;label.color=Color.white;label.raycastTarget=false;
                var data=new SerializedObject(portal);data.FindProperty("swirl").objectReferenceValue=flow.transform;
                var arrowData=data.FindProperty("flowArrows");arrowData.arraySize=arrows.Count;for(int i=0;i<arrows.Count;i++)arrowData.GetArrayElementAtIndex(i).objectReferenceValue=arrows[i];
                data.FindProperty("label").objectReferenceValue=label;var colors=data.FindProperty("tintedParts");colors.arraySize=tinted.Count;
                for(int i=0;i<tinted.Count;i++)colors.GetArrayElementAtIndex(i).objectReferenceValue=tinted[i];
                var fills=data.FindProperty("tagFillParts");fills.arraySize=tagFills.Count;for(int i=0;i<tagFills.Count;i++)fills.GetArrayElementAtIndex(i).objectReferenceValue=tagFills[i];
                var borders=data.FindProperty("tagBorderParts");borders.arraySize=tagBorders.Count;for(int i=0;i<tagBorders.Count;i++)borders.GetArrayElementAtIndex(i).objectReferenceValue=tagBorders[i];data.ApplyModifiedPropertiesWithoutUndo();
                foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
                PrefabUtility.SaveAsPrefabAsset(root,Art+"Prefabs/Portal.prefab");AssetDatabase.SaveAssets();
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("[CarJam][PortalVisual] Original portal body, arrows moving inward/outward and matching letter-pin tags rebuilt; levels/scenes untouched.");
        }
        static Mesh Ring()
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16;
                Vector3[] edge = { new Vector3(Mathf.Cos(a) * .34f, .17f, Mathf.Sin(a) * .34f), new Vector3(Mathf.Cos(b) * .34f, .17f, Mathf.Sin(b) * .34f), new Vector3(Mathf.Cos(b) * .27f, .17f, Mathf.Sin(b) * .27f), new Vector3(Mathf.Cos(a) * .27f, .17f, Mathf.Sin(a) * .27f) };
                Quad(edge[0], edge[1], edge[2], edge[3]); Quad(edge[0], edge[0] - Vector3.up * .035f, edge[1] - Vector3.up * .035f, edge[1]);
            }
            return Make("PortalRing", vertices, triangles);
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int n = vertices.Count; vertices.AddRange(new[] { a, b, c, d }); triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); }
        }
        static Mesh Arrow()
        {
            return Make("PortalFlowArrow",new List<Vector3>{
                new Vector3(-.015f,0,-.055f),new Vector3(.015f,0,-.055f),
                new Vector3(.015f,0,.004f),new Vector3(-.015f,0,.004f),
                new Vector3(-.041f,0,.004f),new Vector3(.041f,0,.004f),new Vector3(0,0,.054f)},
                new List<int>{0,1,2,0,2,3,4,5,6});
        }
        static Mesh Disc()
        {
            var vertices=new List<Vector3>{Vector3.zero};var triangles=new List<int>();
            for(int i=0;i<=48;i++){float a=i*Mathf.PI/24;vertices.Add(new Vector3(Mathf.Cos(a)*.12f,Mathf.Sin(a)*.12f,0));if(i>0)triangles.AddRange(new[]{0,i,i+1});}
            return Make("PortalTagDisc",vertices,triangles);
        }

        static Material MaterialAt(string name, Color color)
        {
            string path = Art + "Materials/" + name + ".mat"; var value = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (value == null) { value = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(value, path); }
            value.SetColor("_BaseColor", color); value.SetFloat("_Cull", 0); EditorUtility.SetDirty(value); return value;
        }
        static Renderer Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); item.transform.SetParent(parent, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh; var renderer = item.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; return renderer;
        }
        static Renderer Primitive(Transform parent, string name, PrimitiveType type, Material material, Vector3 position, Vector3 scale)
        {
            var item = GameObject.CreatePrimitive(type); item.name = name; item.transform.SetParent(parent, false); item.transform.localPosition = position; item.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>()); var renderer = item.GetComponent<Renderer>(); renderer.sharedMaterial = material; return renderer;
        }
        static void Save(Mesh mesh, string name)
        {
            string path = Art + "Models/" + name + ".asset"; Mesh previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (previous == null) AssetDatabase.CreateAsset(mesh, path); else { EditorUtility.CopySerialized(mesh, previous); EditorUtility.SetDirty(previous); UnityEngine.Object.DestroyImmediate(mesh); }
        }
        static Mesh Make(string name, List<Vector3> vertices, List<int> triangles)
        { var mesh = new Mesh { name = name }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh; }
    }
}
#endif

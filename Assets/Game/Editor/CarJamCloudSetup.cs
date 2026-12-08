#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CarJam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CarJamEditor
{
    public static class CarJamCloudSetup
    {
        const string Art = "Assets/Game/Art/";
        [MenuItem("CarJam/Art/Apply Low Poly Clouds")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            EnsureAssets();
            foreach (string name in new[] { "HomeScreen", "MainGame" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/" + name + ".unity");
                var sky = Camera.main.GetComponent<SkyBackdrop>();
                if (sky == null) throw new InvalidOperationException("Missing SkyBackdrop in " + name);
                Configure(sky); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][Clouds] Six low-poly 3D models in two bands; horizontal offscreen wrap, board stays in front. No APK.");
        }

        public static void Configure(SkyBackdrop sky)
        {
            var data = new SerializedObject(sky);
            data.FindProperty("cloudMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/CloudLowPoly.mat");
            var models = data.FindProperty("cloudModels"); models.arraySize = 3;
            for (int i = 0; i < 3; i++) models.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Models/CloudCluster" + i + ".asset");
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void EnsureAssets()
        {
            Shader shader = Shader.Find("CarJam/Cloud Low Poly");
            if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Cloud shader import failed.");
            string materialPath = Art + "Materials/CloudLowPoly.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
            else material.shader = shader;
            for (int i = 0; i < 3; i++)
            {
                string path = Art + "Models/CloudCluster" + i + ".asset";
                Mesh generated = BuildCloud(i), existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing == null) AssetDatabase.CreateAsset(generated, path);
                else { EditorUtility.CopySerialized(generated, existing); UnityEngine.Object.DestroyImmediate(generated); EditorUtility.SetDirty(existing); }
            }
            EditorUtility.SetDirty(material);
        }

        static Mesh BuildCloud(int variant)
        {
            var vertices = new List<Vector3>(); var normals = new List<Vector3>();
            var colors = new List<Color>(); var indices = new List<int>();
            Puff(new Vector3(-.035f + variant * .018f, .09f, .025f), new Vector3(.25f, .24f + variant * .01f, .24f));
            Puff(new Vector3(-.27f, -.01f, .005f), new Vector3(.22f, .19f + variant * .008f, .205f));
            Puff(new Vector3(.25f, .02f, .01f), new Vector3(.24f, .20f + variant * .008f, .21f));
            Puff(new Vector3(-.14f, -.055f, -.12f), new Vector3(.23f, .16f, .20f));
            Puff(new Vector3(.16f, -.045f, -.10f), new Vector3(.24f, .16f, .20f));
            var mesh = new Mesh { name = "CloudCluster" + variant };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetTriangles(indices, 0); mesh.RecalculateBounds();
            return mesh;

            void Puff(Vector3 center, Vector3 radius)
            {
                const int sides = 10, rings = 5;
                for (int ring = 0; ring < rings; ring++)
                for (int side = 0; side < sides; side++)
                {
                    Vector3 a = Point(ring, side), b = Point(ring + 1, side), c = Point(ring + 1, side + 1), d = Point(ring, side + 1);
                    if (ring != rings - 1) Face(a, b, c, center);
                    if (ring != 0) Face(a, c, d, center);
                }
                Vector3 Point(int ring, int side)
                {
                    float lat = Mathf.PI * ring / rings, lon = Mathf.PI * 2 * side / sides + variant * .17f;
                    return center + Vector3.Scale(radius, new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon)));
                }
            }
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 center)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(n, (a + b + c) / 3 - center) < 0) { var swap = b; b = c; c = swap; n = -n; }
                float light = Mathf.Clamp01(.50f + Vector3.Dot(n, new Vector3(-.35f, .75f, -.55f).normalized) * .50f);
                Color tint = Color.Lerp(new Color32(177, 211, 232, 255), new Color32(255, 254, 246, 255), light);
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                for (int k = 0; k < 3; k++) { normals.Add(n); colors.Add(tint); indices.Add(start + k); }
            }
        }
    }
}
#endif

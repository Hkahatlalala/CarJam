#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using CarJam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CarJamEditor
{
    [InitializeOnLoad]
    public static class CarJamLoadingSetup
    {
        public const string ScenePath = "Assets/Game/Scenes/Loading.unity";
        private const string Art = "Assets/Game/Art/UI/Loading/";

        static CarJamLoadingSetup()
        {
            EditorApplication.delayCall += () =>
            {
                string request = Path.Combine(Application.dataPath, "../Library/CarJamLoading.apply.request");
                if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(request);
                Apply();
            };
        }

        [MenuItem("CarJam/UI/Build Loading Screen")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play before building the loading scene.");
            Scene previous = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(previous.path)) throw new InvalidOperationException("Save the current scene before building Loading, so its unsaved contents stay intact.");
            Sprite background = Import("BackLoad");
            Sprite logo = Import("Logo");
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                foreach (GameObject item in scene.GetRootGameObjects()) Object.DestroyImmediate(item);
                var cameraObject = new GameObject("Loading Camera", typeof(Camera));
                cameraObject.tag = "MainCamera";
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(45, 185, 242, 255);
                camera.orthographic = true;
                camera.cullingMask = 0;
                cameraObject.transform.position = new Vector3(0, 0, -10);

                var root = new GameObject("LoadingRoot", typeof(CanvasGroup), typeof(LoadingScreenController));
                CanvasGroup group = root.GetComponent<CanvasGroup>();
                group.alpha = 1;
                group.blocksRaycasts = true;
                group.interactable = false;
                var canvasObject = new GameObject("LoadingCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(LoadingScreenLayout));
                canvasObject.layer = 5;
                canvasObject.transform.SetParent(root.transform, false);
                Canvas canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 30000;
                CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(852, 1846);
                scaler.matchWidthOrHeight = .5f;

                Image backdrop = Image(canvas.transform, "Background", background);
                backdrop.raycastTarget = true;
                Image title = Image(canvas.transform, "Logo", logo);
                title.raycastTarget = false;
                RectTransform barRect = Rect(canvas.transform, "LoadingBar");
                LoadingProgressGraphic bar = barRect.gameObject.AddComponent<LoadingProgressGraphic>();
                bar.raycastTarget = false;
                bar.SetProgress(.62f); // Editor composition preview; Awake starts the runtime bar at zero.
                LoadingScreenLayout layout = canvasObject.GetComponent<LoadingScreenLayout>();
                Set(layout, "backgroundImage", backdrop);
                Set(layout, "logoImage", title);
                Set(layout, "progressBar", barRect);
                LoadingScreenController controller = root.GetComponent<LoadingScreenController>();
                Set(controller, "loadingBar", bar);
                Set(controller, "canvasGroup", group);
                Set(controller, "levelCatalog", AssetDatabase.LoadAssetAtPath<LevelCatalog>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:LevelCatalog").First())));
                Canvas.ForceUpdateCanvases();
                layout.Refresh();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);

                var scenes = EditorBuildSettings.globalScenes.Where(item => item.path != ScenePath).ToList();
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.globalScenes = scenes.ToArray();
                EditorBuildSettings.scenes = scenes.ToArray();
                SaveBuildSceneList();
                Debug.Log("[CarJam][Loading] Loading scene saved as first build scene; supplied background/logo preserved; Home and MainGame untouched.");
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }

        internal static void SaveBuildSceneList()
        {
            string file = Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectSettings/EditorBuildSettings.asset"));
            string text = File.ReadAllText(file);
            const string pattern = @"(?ms)^  m_Scenes:.*?(?=^  m_configObjects:)";
            if (Regex.Matches(text, pattern).Count != 1)
                throw new InvalidOperationException("The build scene list could not be located for saving.");
            var block = new StringBuilder("  m_Scenes:\n");
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.globalScenes)
            {
                block.Append("  - enabled: ").Append(scene.enabled ? 1 : 0).Append('\n');
                block.Append("    path: ").Append(scene.path).Append('\n');
                block.Append("    guid: ").Append(AssetDatabase.AssetPathToGUID(scene.path)).Append('\n');
            }
            // Flush only this scene-list block. SaveAssets would also serialize unrelated
            // dirty artwork/fonts in a designer's open Home or gameplay scene.
            File.WriteAllText(file, Regex.Replace(text, pattern, block.ToString()));
        }

        private static Sprite Import(string name)
        {
            string path = Art + name + ".png";
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = name == "Logo";
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Image Image(Transform parent, string name, Sprite sprite)
        {
            Image image = Rect(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            return image;
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif

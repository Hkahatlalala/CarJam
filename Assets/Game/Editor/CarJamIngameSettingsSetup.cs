#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CarJamEditor
{
    [InitializeOnLoad]
    public static class CarJamIngameSettingsSetup
    {
        private const string Art = "Assets/Game/Art/UI/IngameSettingsGenerated/";
        private const float DesignHalfHeight = IngameSettingsLayout.DesignHeight * .5f;
        private struct Contour
        {
            public Vector4 bounds;
            public float radius;
            public Contour(float left, float bottom, float right, float top, float radius)
            { bounds = new Vector4(left, bottom, right, top); this.radius = radius; }
        }

        static CarJamIngameSettingsSetup()
        {
            EditorApplication.delayCall += () =>
            {
                string request = Path.Combine(Application.dataPath, "../Library/CarJamIngameSettings.apply.request");
                if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(request);
                Apply();
            };
        }

        [MenuItem("CarJam/UI/Apply Ingame Settings And Hide Hearts")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play first");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Game/Scenes/MainGame.unity")
                scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");
            Canvas canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            ApplyScene(canvas, canvas.GetComponent<AudioSettingsPanel>(),
                (RectTransform)canvas.transform.Find("SettingsOverlay/SettingsCard"));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][IngameSettings] Regenerated whole sprites, clean contours, padded Retry/Home and hidden gameplay hearts applied. Home scene untouched.");
        }

        public static void ApplyScene(Canvas canvas, AudioSettingsPanel settings, RectTransform card)
        {
            SettingsSkinAssets skin = Import();
            ImportMaterial();
            foreach (Transform child in card.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            foreach (Shadow shadow in card.GetComponents<Shadow>()) Object.DestroyImmediate(shadow);
            var old = card.GetComponent<SettingsPanelLayout>();
            if (old != null) Object.DestroyImmediate(old);
            var entrance = card.GetComponent<PanelEntrance>();
            if (entrance != null) Object.DestroyImmediate(entrance);
            Image cardImage = card.GetComponent<Image>();
            if (cardImage != null) { cardImage.color = Color.clear; cardImage.raycastTarget = false; }
            if (card.GetComponent<CanvasGroup>() == null) card.gameObject.AddComponent<CanvasGroup>();
            var layout = card.GetComponent<IngameSettingsLayout>() ?? card.gameObject.AddComponent<IngameSettingsLayout>();
            card.localScale = Vector3.one;

            ArtImage(card, "OuterFrame", skin.controls[0], "Body", new Vector2(1144, 1264), Center(0, 75, 1264));
            // Separate full sprites keep the reference inset and bottom spacing exact.
            ArtImage(card, "InnerPanel", skin.controls[1], "InnerPanel", new Vector2(1013, 1054), Center(0, 219, 1054));
            ArtImage(card, "Header", skin.controls[2], "Header", new Vector2(860, 218), Center(-10, 26, 218));
            Button close = ArtButton(card, "CloseButton", skin.controls[3], "Close", new Vector2(180, 180), Center(480, 55, 180));
            UnityEventTools.AddPersistentListener(close.onClick, settings.Close);

            string[] names = { "Music", "Sound", "Vibration" };
            float[] xs = { -320, 0, 320 };
            float[] labelWidths = { 230, 245, 310 };
            for (int i = 0; i < names.Length; i++)
            {
                Label(card, names[i] + "Label", names[i], new Vector2(labelWidths[i], 110), Center(xs[i], 270, 110));
                Vector2 visibleCenter = Center(xs[i], 380, 298);
                Button button = ArtButton(card, names[i] + "Button", skin.controls[7 + i], names[i] + "On", new Vector2(306, 298), visibleCenter);
                Vector2 offCenter = visibleCenter - ((RectTransform)button.transform).anchoredPosition;
                SettingsSpriteImage off = ArtImage(button.transform, "OffState", skin.offStates[i], names[i] + "Off", new Vector2(306, 298), offCenter);
                string field = names[i].ToLowerInvariant();
                Set(settings, field + "Button", button);
                Set(settings, field + "Off", off.gameObject);
            }
            Button retry = ArtButton(card, "RetryButton", skin.controls[10], "Retry", new Vector2(946, 230), Center(0, 726, 230));
            UnityEventTools.AddPersistentListener(retry.onClick, settings.RetryLevel);
            Button home = ArtButton(card, "HomeButton", skin.controls[11], "Home", new Vector2(946, 230), Center(0, 988, 230));
            UnityEventTools.AddPersistentListener(home.onClick, settings.ReturnHome);
            foreach (string field in new[] { "soundToggle", "sfxSlider", "musicSlider", "sfxValue", "musicValue", "resetConfirmationPanel", "notificationsButton", "saveButton", "notificationKnob", "notificationLabel" })
                Set(settings, field, null);
            Transform badge = canvas.transform.Find("CheatAndLives/SafeArea/HeartsStatus");
            if (badge != null) badge.gameObject.SetActive(false);
            Image backdrop = card.parent.GetComponent<Image>();
            if (backdrop != null)
            {
                backdrop.color = new Color(0, 0, 0, PopupBackdrop.RenderedOpacity(PopupBackdrop.DisplayOpacity));
                backdrop.raycastTarget = true;
            }
            layout.Refresh();
        }

        private static SettingsSkinAssets Import()
        {
            Sprite Load(string name)
            {
                string file = Art + name + ".png";
                AssetDatabase.ImportAsset(file);
                var importer = AssetImporter.GetAtPath(file) as TextureImporter;
                if (importer == null) throw new FileNotFoundException(file);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.sRGBTexture = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 4096;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                var textureSettings = new TextureImporterSettings();
                importer.ReadTextureSettings(textureSettings);
                textureSettings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(textureSettings);
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Sprite>(file);
            }
            string path = Art + "SettingsSkin.asset";
            SettingsSkinAssets skin = AssetDatabase.LoadAssetAtPath<SettingsSkinAssets>(path);
            if (skin == null) { skin = ScriptableObject.CreateInstance<SettingsSkinAssets>(); AssetDatabase.CreateAsset(skin, path); }
            skin.controls = new[] { Load("Body"), Load("InnerPanel"), Load("Header"), Load("Close"), null, null, null,
                Load("MusicOn"), Load("SoundOn"), Load("VibrationOn"), Load("Retry"), Load("Home") };
            skin.offStates = new[] { Load("MusicOff"), Load("SoundOff"), Load("VibrationOff") };
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
            return skin;
        }

        private static void ImportMaterial()
        {
            const string shaderPath = "Assets/Game/Art/Shaders/SettingsSprite.shader";
            AssetDatabase.ImportAsset(shaderPath);
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            if (shader == null) throw new FileNotFoundException(shaderPath);
            string materialPath = Art + "SettingsSprite.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "Settings Sprite" };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else material.shader = shader;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
        }

        private static SettingsSpriteImage ArtImage(Transform parent, string name, Sprite art, string asset, Vector2 visibleSize, Vector2 visibleCenter)
        {
            RectTransform rect = Rect(parent, name);
            var image = rect.gameObject.AddComponent<SettingsSpriteImage>();
            image.sprite = art;
            image.material = AssetDatabase.LoadAssetAtPath<Material>(Art + "SettingsSprite.mat");
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            Contour contour = Shape(asset);
            image.Configure(contour.bounds, contour.radius);
            Vector2 span = new Vector2(contour.bounds.z - contour.bounds.x, contour.bounds.w - contour.bounds.y);
            rect.sizeDelta = new Vector2(visibleSize.x / span.x, visibleSize.y / span.y);
            Vector2 center = new Vector2((contour.bounds.x + contour.bounds.z) * .5f, (contour.bounds.y + contour.bounds.w) * .5f);
            rect.anchoredPosition = visibleCenter - Vector2.Scale(center - Vector2.one * .5f, rect.sizeDelta);
            return image;
        }

        private static Button ArtButton(Transform parent, string name, Sprite sprite, string asset, Vector2 size, Vector2 center)
        {
            SettingsSpriteImage image = ArtImage(parent, name, sprite, asset, size, center);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            image.gameObject.AddComponent<ButtonFeedback>();
            return button;
        }

        private static void Label(Transform parent, string name, string value, Vector2 size, Vector2 center)
        {
            RectTransform rect = Rect(parent, name);
            rect.sizeDelta = size;
            rect.anchoredPosition = center;
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset");
            text.text = value;
            text.fontSize = 80;
            text.enableAutoSizing = true;
            text.fontSizeMin = 32;
            text.fontSizeMax = 80;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.color = new Color32(5, 23, 64, 255);
            text.raycastTarget = false;
        }

        private static Vector2 Center(float x, float top, float height) => new Vector2(x, DesignHalfHeight - top - height * .5f);
        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 5;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            return rect;
        }
        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static Contour Shape(string name)
        {
            // Authored silhouette in full-PNG UV coordinates; texture pixels are unchanged.
            switch (name)
            {
                case "Body": return new Contour(.031826f, .036446f, .966499f, .960516f, .14068f);
                case "InnerPanel": return new Contour(.048007f, .050000f, .946298f, .934375f, .11322f);
                case "Header": return new Contour(0.015193f, 0.142265f, 0.983886f, 0.849448f, 0.49219f);
                case "Close": return new Contour(0.106858f, 0.104466f, 0.872408f, 0.885965f, 0.5f);
                case "MusicOn": return new Contour(0.096491f, 0.093301f, 0.88756f, 0.888357f, 0.28931f);
                case "MusicOff": return new Contour(0.07177f, 0.064593f, 0.902711f, 0.910686f, 0.28887f);
                case "SoundOn": return new Contour(0.074163f, 0.07496f, 0.906699f, 0.91547f, 0.28927f);
                case "SoundOff": return new Contour(0.099681f, 0.094896f, 0.880383f, 0.88118f, 0.31256f);
                case "VibrationOn": return new Contour(0.080542f, 0.070973f, 0.903509f, 0.911483f, 0.29264f);
                case "VibrationOff": return new Contour(0.086922f, 0.078947f, 0.896332f, 0.898724f, 0.29754f);
                case "Retry": return new Contour(0.018416f, 0.109116f, 0.979282f, 0.904696f, 0.47917f);
                case "Home": return new Contour(0.024401f, 0.104972f, 0.971915f, 0.912983f, 0.48376f);
                default: throw new ArgumentOutOfRangeException(nameof(name), name, "Missing authored contour");
            }
        }
    }
}
#endif

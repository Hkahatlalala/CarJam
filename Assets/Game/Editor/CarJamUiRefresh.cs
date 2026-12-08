#if UNITY_EDITOR
using System;
using System.IO;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJamEditor
{
    public static class CarJamUiRefresh
    {
        private const string HomePath = "Assets/Game/Scenes/HomeScreen.unity";
        private const string MainPath = "Assets/Game/Scenes/MainGame.unity";
        private const string RoundedPath = "Assets/Game/Art/UI/PanelRounded.png";
        private static readonly Color Background = new Color32(226, 240, 238, 255);
        private static readonly Color Cream = new Color32(255, 251, 239, 255);
        private static readonly Color Navy = new Color32(28, 58, 87, 255);
        private static readonly Color Coral = new Color32(255, 174, 63, 255);
        private static readonly Color Mint = new Color32(38, 195, 160, 255);
        private static readonly Color Lilac = new Color32(186, 157, 240, 255);
        private static readonly Color Yellow = new Color32(255, 207, 65, 255);
        private static readonly Color Muted = new Color32(112, 134, 154, 255);
        private static readonly Color Line = new Color32(198, 221, 215, 255);
        private static Sprite roundedSprite;
        private static Sprite Rounded => roundedSprite != null ? roundedSprite : AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPath);
        private static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Game/Art/Fonts/Fredoka-Bold SDF.asset") ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        [MenuItem("CarJam/Refresh UI and Audio Settings")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before refreshing UI.");
            EnsureSkin();
            BuildMain();
            BuildHome();
            AssetDatabase.SaveAssets();
            Validate();
            EditorSceneManager.OpenScene(HomePath, OpenSceneMode.Single);
            Debug.Log("[CarJam][UI] Refreshed HomeScreen, MainGame HUD and audio settings.");
        }

        [MenuItem("CarJam/Setup Level 1 Tutorial")]
        public static void ApplyTutorialOnly()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before setting up tutorial.");
            EnsureSkin();
            Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
            Canvas canvas = Find<Canvas>(scene);
            GameManager game = Find<GameManager>(scene);
            LevelLoader loader = Find<LevelLoader>(scene);
            Require(canvas != null && game != null && loader != null, "MainGame tutorial systems are missing.");
            AudioSettingsPanel settings = canvas.GetComponent<AudioSettingsPanel>();
            GameplayTimerView timer = canvas.GetComponentInChildren<GameplayTimerView>(true);
            Button run = null;
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                if (button.name == "RunButton") { run = button; break; }
            Require(settings != null && timer != null && run != null, "MainGame tutorial needs Settings, Timer and Run UI.");
            BuildTutorial(canvas, game, loader, settings, run, timer.GetComponent<RectTransform>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][Tutorial] Level 1 tutorial attached; existing UI layout preserved.");
        }

        [MenuItem("CarJam/Setup Gameplay Retry")]
        public static void ApplyOutcomeOnly()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before setting up retry UI.");
            EnsureSkin();
            Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
            Canvas canvas = Find<Canvas>(scene);
            GameManager game = Find<GameManager>(scene);
            LevelLoader loader = Find<LevelLoader>(scene);
            Require(canvas != null && game != null && loader != null, "MainGame retry systems are missing.");
            BuildOutcome(canvas, game, loader);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][UI] Added timeout retry flow; existing Home, tutorial and settings layout preserved.");
        }

        private static void EnsureSkin()
        {
            string diskPath = Path.Combine(Application.dataPath, "Game/Art/UI/PanelRounded.png");
            string directory = Path.GetDirectoryName(diskPath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }
            const int size = 256;
            const float radius = 64f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float qx = Mathf.Abs(x + .5f - size * .5f) - (size * .5f - radius);
                float qy = Mathf.Abs(y + .5f - size * .5f) - (size * .5f - radius);
                float outsideX = Mathf.Max(qx, 0f), outsideY = Mathf.Max(qy, 0f);
                float distance = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) +
                    Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(.5f - distance));
            }
            texture.SetPixels(pixels); texture.Apply();
            byte[] encoded = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            byte[] existing = File.Exists(diskPath) ? File.ReadAllBytes(diskPath) : null;
            bool changed = existing == null || existing.Length != encoded.Length;
            if (!changed)
                for (int i = 0; i < encoded.Length; i++)
                    if (existing[i] != encoded[i]) { changed = true; break; }
            if (changed) File.WriteAllBytes(diskPath, encoded);
            AssetDatabase.ImportAsset(RoundedPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(RoundedPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(radius, radius, radius, radius);
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
            roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPath);
            Require(roundedSprite != null, "Failed to generate the rounded UI sprite.");
        }

        [MenuItem("CarJam/Validate Refreshed UI")]
        public static void Validate()
        {
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string path in new[] { HomePath, MainPath })
                {
                    Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    Canvas canvas = Find<Canvas>(scene);
                    Require(canvas != null, path + " missing Canvas");
                    Require(canvas.GetComponent<CanvasScaler>().uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize,
                        path + " needs responsive CanvasScaler");
                    Require(canvas.GetComponents<AudioSettingsPanel>().Length == 1, path + " needs one settings controller");
                    Require(canvas.GetComponentsInChildren<Slider>(true).Length == 2, path + " needs SFX and BFX sliders");
                    Require(canvas.GetComponentsInChildren<Toggle>(true).Length == 1, path + " needs one master Sound toggle");
                    foreach (TMP_Text label in canvas.GetComponentsInChildren<TMP_Text>(true))
                        Require(label.font != null, label.name + " missing TMP font");
                    Require(canvas.transform.Find("SettingsOverlay") != null, path + " missing settings blocker");
                    Require(!canvas.transform.Find("SettingsOverlay").gameObject.activeSelf, path + " settings should start closed");
                    if (path == MainPath)
                    {
                        Require(canvas.GetComponent<GameplayControlsView>() != null, "Missing gameplay controls view");
                        Require(canvas.GetComponentsInChildren<GameplayTimerView>(true).Length == 1, "Timer must be unique");
                        Require(canvas.transform.Find("SafeArea/GameplayHUD") != null, "Missing GameplayHUD");
                        Require(canvas.GetComponent<GameplayOutcomeView>() != null, "Missing timeout outcome view");
                        Require(canvas.transform.Find("Lose") != null && !canvas.transform.Find("Lose").gameObject.activeSelf,
                            "Timeout overlay should start closed");
                    }
                }
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
            Debug.Log("[CarJam][UI] Validation passed.");
        }

        private static void BuildHome()
        {
            Scene scene = EditorSceneManager.OpenScene(HomePath, OpenSceneMode.Single);
            Canvas canvas = Find<Canvas>(scene);
            HomeScreenController controller = Find<HomeScreenController>(scene);
            Require(canvas != null && controller != null, "HomeScreen must have its existing Canvas and controller.");
            ClearCanvas(canvas);
            ConfigureCanvas(canvas);
            Camera camera = Find<Camera>(scene);
            if (camera != null) { camera.backgroundColor = Background; camera.clearFlags = CameraClearFlags.SolidColor; }

            RectTransform background = Panel("Background", canvas.transform, Background, false);
            background.GetComponent<Image>().sprite = null;
            Stretch(background);
            RectTransform safe = Rect("SafeArea", canvas.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<UiSafeArea>();
            RectTransform main = Rect("MainPanel", safe);
            Stretch(main);
            TMP_Text brand = TextAt(main, "Brand", "CARJAM", 100, Navy, new Vector2(820, 160), new Vector2(0, 220));
            brand.characterSpacing = 8f;
            AudioSettingsPanel settings = canvas.gameObject.AddComponent<AudioSettingsPanel>();
            Button settingsButton = ButtonAt(main, "SettingsButton", "Settings", false, new Vector2(216, 104), new Vector2(-44, -36), new Vector2(1, 1));
            Listen(settingsButton, settings.Open);

            Button play = ButtonAt(main, "LevelButton", "Play Level 1", true, new Vector2(780, 140), new Vector2(0, -30));
            Listen(play, controller.PlayHighestUnlockedLevel);

            BuildSettings(canvas, settings, null, null, controller);
            Set(controller, "mainPanel", main.gameObject);
            Set(controller, "settingsPanel", null);
            Set(controller, "resetConfirmationPanel", null);
            Set(controller, "levelButton", play);
            Set(controller, "levelButtonLabel", play.GetComponentInChildren<TMP_Text>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildMain()
        {
            Scene scene = EditorSceneManager.OpenScene(MainPath, OpenSceneMode.Single);
            Canvas canvas = Find<Canvas>(scene);
            GameManager game = Find<GameManager>(scene);
            LevelLoader loader = Find<LevelLoader>(scene);
            Require(canvas != null && game != null && loader != null, "MainGame references are missing.");
            Camera boardCamera = Find<Camera>(scene);
            Color boardColor = Background;
            if (boardCamera != null) { boardCamera.backgroundColor = boardColor; boardCamera.clearFlags = CameraClearFlags.SolidColor; }
            const string backdropPath = "Assets/Game/Art/Materials/UiBoardBackdrop.mat";
            Material backdrop = AssetDatabase.LoadAssetAtPath<Material>(backdropPath);
            if (backdrop == null)
            {
                backdrop = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(backdrop, backdropPath);
            }
            backdrop.SetColor("_BaseColor", boardColor);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                    if (renderer.name == "Ground") renderer.sharedMaterial = backdrop;
            ClearCanvas(canvas);
            ConfigureCanvas(canvas);
            RectTransform safe = Rect("SafeArea", canvas.transform);
            Stretch(safe);
            safe.gameObject.AddComponent<UiSafeArea>();
            RectTransform hud = Rect("GameplayHUD", safe);
            Stretch(hud);
            RectTransform header = Panel("Header", hud, Background, false);
            header.anchorMin = new Vector2(0, 1); header.anchorMax = Vector2.one; header.pivot = new Vector2(.5f, 1);
            header.sizeDelta = new Vector2(0, 190); header.anchoredPosition = Vector2.zero;
            TMP_Text hudBrand = TextAt(header, "Brand", "SHARED HOME", 26, Navy, new Vector2(300, 48), new Vector2(44, -23), new Vector2(0, 1), TextAlignmentOptions.Left);
            hudBrand.characterSpacing = 1f;
            RectTransform levelBadge = Panel("LevelBadge", header, Lilac, false);
            Place(levelBadge, new Vector2(300, 80), new Vector2(30, -82), new Vector2(0, 1));
            AddShadow(levelBadge.gameObject, Lilac, 5f);
            TMP_Text level = TextAt(header, "LevelLabel", "LEVEL 01", 38, Navy, new Vector2(264, 64), new Vector2(48, -90), new Vector2(0, 1), TextAlignmentOptions.Left);
            RectTransform timer = Panel("TimerDisplay", header, Yellow, false);
            Place(timer, new Vector2(260, 124), new Vector2(0, -28), new Vector2(.5f, 1));
            timer.GetComponent<Image>().pixelsPerUnitMultiplier = 1f;
            AddShadow(timer.gameObject, Yellow, 6f);
            TMP_Text timerLabel = TextAt(timer, "TimerLabel", "01:30", 52, Navy, new Vector2(240, 110), Vector2.zero);
            GameplayTimerView timerView = timer.gameObject.AddComponent<GameplayTimerView>();
            Set(timerView, "gameManager", game); Set(timerView, "timerLabel", timerLabel); SetColor(timerView, "normalColor", Navy);
            SetColor(timerView, "warningColor", new Color32(175, 78, 63, 255));
            AudioSettingsPanel settings = canvas.gameObject.AddComponent<AudioSettingsPanel>();
            Button settingsButton = ButtonAt(header, "SettingsButton", "Settings", false, new Vector2(216, 104), new Vector2(-42, -38), new Vector2(1, 1));
            Listen(settingsButton, settings.Open);
            RectTransform divider = Panel("HeaderDivider", header, Color.clear, false);
            divider.anchorMin = Vector2.zero; divider.anchorMax = new Vector2(1, 0); divider.pivot = Vector2.zero;
            divider.sizeDelta = new Vector2(0, 2); divider.anchoredPosition = Vector2.zero;

            RectTransform footer = Panel("Footer", hud, Background, false);
            footer.anchorMin = Vector2.zero; footer.anchorMax = new Vector2(1, 0); footer.pivot = new Vector2(.5f, 0);
            footer.sizeDelta = new Vector2(0, 216); footer.anchoredPosition = Vector2.zero;
            Button run = ButtonAt(footer, "RunButton", "Let's go", true, new Vector2(780, 132), new Vector2(0, 42), new Vector2(.5f, 0));
            GameplayControlsView controls = canvas.gameObject.AddComponent<GameplayControlsView>();
            Set(controls, "gameManager", game); Set(controls, "levelLoader", loader);
            Set(controls, "runButton", run); Set(controls, "runLabel", run.GetComponentInChildren<TMP_Text>());
            Set(controls, "levelLabel", level);
            Set(controls, "goalRuleLabel", hudBrand);
            Listen(run, controls.Run);
            GameplayHudController hudController = canvas.GetComponent<GameplayHudController>();
            if (hudController == null) hudController = canvas.gameObject.AddComponent<GameplayHudController>();
            Set(hudController, "gameManager", game); Set(hudController, "gameplayHud", hud.gameObject);

            RectTransform win = Panel("Win", canvas.transform, ModalDim(.25f), true);
            Stretch(win);
            RectTransform winCard = Panel("WinCard", win, Cream, true);
            Place(winCard, new Vector2(820, 580), Vector2.zero);
            AddShadow(winCard.gameObject);
            TMP_Text winDetail = TextAt(winCard, "WinDetail", "Level 1 complete", 38, Navy, new Vector2(720, 72), new Vector2(0, 190));
            Button next = ButtonAt(winCard, "ProgressionButton", "Next", true, new Vector2(700, 132), new Vector2(0, 0));
            Listen(next, loader.HandleProgressionButton);
            Button home = ButtonAt(winCard, "ReturnHomeButton", "Return Home", false, new Vector2(700, 112), new Vector2(0, -180));
            Listen(home, settings.ReturnHome);
            Set(loader, "winPanel", win.gameObject); Set(loader, "progressionButtonLabel", next.GetComponentInChildren<TMP_Text>());
            Set(controls, "winDetail", winDetail);
            win.gameObject.SetActive(false);
            BuildSettings(canvas, settings, game, loader);
            BuildTutorial(canvas, game, loader, settings, run, timer);
            BuildOutcome(canvas, game, loader);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildOutcome(Canvas canvas, GameManager game, LevelLoader loader)
        {
            Transform previous = canvas.transform.Find("Lose");
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            GameplayOutcomeView view = canvas.GetComponent<GameplayOutcomeView>();
            if (view == null) view = canvas.gameObject.AddComponent<GameplayOutcomeView>();

            RectTransform overlay = Panel("Lose", canvas.transform, ModalDim(.25f), true);
            Stretch(overlay);
            RectTransform safe = Rect("OutcomeSafeArea", overlay);
            Stretch(safe);
            safe.gameObject.AddComponent<UiSafeArea>();
            RectTransform card = Panel("LoseCard", safe, Cream, true);
            Place(card, new Vector2(820, 620), Vector2.zero);
            AddShadow(card.gameObject);
            TextAt(card, "LoseTitle", "Time's up", 54, Navy, new Vector2(720, 84), new Vector2(0, 212));
            TMP_Text detail = TextAt(card, "LoseDescription", "Level 1\nTry a different route.", 32, Muted,
                new Vector2(720, 112), new Vector2(0, 78));
            Button retry = ButtonAt(card, "RetryButton", "Try again", true,
                new Vector2(700, 120), new Vector2(0, -84));
            Button home = ButtonAt(card, "ReturnHomeButton", "Return Home", false,
                new Vector2(700, 100), new Vector2(0, -224));
            Listen(retry, view.Retry);
            Listen(home, view.ReturnHome);
            Set(view, "gameManager", game);
            Set(view, "levelLoader", loader);
            Set(view, "outcomePanel", overlay.gameObject);
            Set(view, "levelDetail", detail);
            Set(view, "retryButton", retry);
            overlay.gameObject.SetActive(false);
        }

        private static void BuildTutorial(Canvas canvas, GameManager game, LevelLoader loader,
            AudioSettingsPanel settings, Button run, RectTransform timer)
        {
            RemoveTutorial(canvas);
            const string definitionPath = "Assets/Game/Data/Tutorials/Level1Tutorial.asset";
            if (!AssetDatabase.IsValidFolder("Assets/Game/Data/Tutorials"))
                AssetDatabase.CreateFolder("Assets/Game/Data", "Tutorials");
            TutorialDefinition definition = AssetDatabase.LoadAssetAtPath<TutorialDefinition>(definitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<TutorialDefinition>();
                AssetDatabase.CreateAsset(definition, definitionPath);
            }
            RectTransform overlay = Rect("TutorialOverlay", canvas.transform);
            Stretch(overlay); overlay.SetAsFirstSibling();
            RectTransform visuals = Rect("TutorialVisuals", canvas.transform);
            Stretch(visuals);
            Transform above = canvas.transform.Find("Win") ?? canvas.transform.Find("SettingsOverlay");
            if (above != null) visuals.SetSiblingIndex(above.GetSiblingIndex());
            Button continueBackdrop = TutorialButton("TutorialContinueBackdropButton", overlay);
            Stretch((RectTransform)continueBackdrop.transform);
            Color dim = ModalDim(.32f);
            RectTransform top = Panel("TopMask", overlay, dim, true);
            RectTransform bottom = Panel("BottomMask", overlay, dim, true);
            RectTransform left = Panel("LeftMask", overlay, dim, true);
            RectTransform right = Panel("RightMask", overlay, dim, true);
            foreach (RectTransform mask in new[] { top, bottom, left, right })
            {
                Image image = mask.GetComponent<Image>();
                image.sprite = null;
                image.type = Image.Type.Simple;
            }
            Button target = TutorialButton("TutorialTargetButton", overlay);
            RectTransform border = Rect("SpotlightBorder", visuals);
            BorderEdge(border, "Top", new Vector2(0, 1), Vector2.one, new Vector2(.5f, 1), new Vector2(0, 5));
            BorderEdge(border, "Bottom", Vector2.zero, new Vector2(1, 0), new Vector2(.5f, 0), new Vector2(0, 5));
            BorderEdge(border, "Left", Vector2.zero, new Vector2(0, 1), new Vector2(0, .5f), new Vector2(5, 0));
            BorderEdge(border, "Right", new Vector2(1, 0), Vector2.one, new Vector2(1, .5f), new Vector2(5, 0));
            RectTransform pointer = Rect("TutorialArrowPointer", visuals);
            Place(pointer, new Vector2(108, 160), Vector2.zero);
            TutorialArrowGraphic arrow = pointer.gameObject.AddComponent<TutorialArrowGraphic>();
            arrow.color = Color.Lerp(Coral, Navy, .18f);
            arrow.raycastTarget = false;
            RectTransform promptCard = Panel("TutorialPromptCard", visuals, Cream, false);
            Place(promptCard, new Vector2(900, 180), Vector2.zero); AddShadow(promptCard.gameObject);
            TMP_Text prompt = TextAt(promptCard, "TutorialPrompt", "Tap the highlighted road to turn it.", 38,
                Navy, new Vector2(836, 136), new Vector2(0, -22), new Vector2(.5f, 1));
            Button next = ButtonAt(promptCard, "TutorialContinueButton", "Got it", true,
                new Vector2(700, 96), new Vector2(0, 22), new Vector2(.5f, 0));
            TutorialView view = canvas.gameObject.AddComponent<TutorialView>();
            Set(view, "overlay", overlay.gameObject); Set(view, "visuals", visuals.gameObject);
            Set(view, "topMask", top); Set(view, "bottomMask", bottom); Set(view, "leftMask", left); Set(view, "rightMask", right);
            Set(view, "spotlightBorder", border); Set(view, "targetButton", target);
            Set(view, "continueBackdrop", continueBackdrop); Set(view, "continueButton", next);
            Set(view, "promptCard", promptCard); Set(view, "promptLabel", prompt); Set(view, "pointer", pointer);
            LevelOneTutorialController controller = canvas.gameObject.AddComponent<LevelOneTutorialController>();
            Set(controller, "view", view); Set(controller, "gameManager", game); Set(controller, "levelLoader", loader);
            Set(controller, "settings", settings); Set(controller, "runButton", run); Set(controller, "timerTarget", timer);
            Set(controller, "definition", definition);
            overlay.gameObject.SetActive(false); visuals.gameObject.SetActive(false);
        }

        private static Button TutorialButton(string name, Transform parent)
        {
            RectTransform rect = Panel(name, parent, Color.clear, true);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>(); button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static void BorderEdge(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
        {
            RectTransform edge = Panel(name, parent, Coral, false);
            edge.GetComponent<Image>().sprite = null;
            edge.GetComponent<Image>().type = Image.Type.Simple;
            edge.anchorMin = min; edge.anchorMax = max; edge.pivot = pivot;
            edge.sizeDelta = size; edge.anchoredPosition = Vector2.zero;
        }

        private static void RemoveTutorial(Canvas canvas)
        {
            foreach (LevelOneTutorialController old in canvas.GetComponents<LevelOneTutorialController>()) UnityEngine.Object.DestroyImmediate(old);
            foreach (TutorialView old in canvas.GetComponents<TutorialView>()) UnityEngine.Object.DestroyImmediate(old);
            foreach (string name in new[] { "TutorialOverlay", "TutorialVisuals" })
            {
                Transform old = canvas.transform.Find(name);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
        }

        private static void BuildSettings(Canvas canvas, AudioSettingsPanel controller, GameManager game, LevelLoader loader, HomeScreenController homeScreen = null)
        {
            RectTransform overlay = Panel("SettingsOverlay", canvas.transform, ModalDim(.25f), true);
            Stretch(overlay);
            RectTransform card = Panel("SettingsCard", overlay, Cream, true);
            Place(card, new Vector2(820, 1040), Vector2.zero);
            AddShadow(card.gameObject);
            float top = 420;
            TextAt(card, "Title", "Settings", 60, Navy, new Vector2(720, 88), new Vector2(0, top - 78));
            RectTransform soundRow = Panel("SoundRow", card, Lilac, false);
            Place(soundRow, new Vector2(700, 120), new Vector2(0, top - 210));
            TextAt(soundRow, "Label", "Sound", 38, Navy, new Vector2(480, 94), new Vector2(28, 0), new Vector2(0, .5f), TextAlignmentOptions.Left);
            Toggle toggle = ToggleAt(soundRow);
            Slider sfx = SliderRow(card, "SFX", "Sound effects", top - 360, out TMP_Text sfxValue);
            Slider music = SliderRow(card, "BFX", "Background music", top - 535, out TMP_Text musicValue);
            Button close = ButtonAt(card, "CloseButton", "X", true,
                new Vector2(96, 96), new Vector2(392, 500));
            Listen(close, controller.Close);
            if (game != null)
            {
                Button home = ButtonAt(card, "ReturnHomeButton", "Return Home", false, new Vector2(700, 100), new Vector2(0, -450));
                Listen(home, controller.ReturnHome);
            }
            else if (homeScreen != null)
            {
                Set(controller, "resetConfirmationPanel", null);
            }
            Set(controller, "panel", overlay.gameObject); Set(controller, "soundToggle", toggle);
            Set(controller, "sfxSlider", sfx); Set(controller, "musicSlider", music);
            Set(controller, "sfxValue", sfxValue); Set(controller, "musicValue", musicValue);
            Set(controller, "gameManager", game); Set(controller, "levelLoader", loader);
            Set(controller, "homeScreen", homeScreen);
            overlay.gameObject.SetActive(false);
        }

        private static void BuildResetConfirmation(Canvas canvas, AudioSettingsPanel controller)
        {
            RectTransform overlay = Panel("ResetProgressOverlay", canvas.transform, ModalDim(.28f), true);
            Stretch(overlay);
            RectTransform card = Panel("ResetProgressCard", overlay, Cream, true);
            Place(card, new Vector2(820, 620), Vector2.zero);
            AddShadow(card.gameObject);
            TextAt(card, "ResetTitle", "Reset progress?", 54, Navy, new Vector2(720, 80), new Vector2(0, 210));
            TextAt(card, "ResetDescription", "Return to Level 1?\nYour sound settings will be kept.", 32, Muted, new Vector2(720, 110), new Vector2(0, 80));
            Button confirm = ButtonAt(card, "ConfirmResetButton", "Reset to Level 1", true, new Vector2(700, 120), new Vector2(0, -85));
            Listen(confirm, controller.ConfirmProgressReset);
            Button cancel = ButtonAt(card, "CancelResetButton", "Cancel", false, new Vector2(700, 100), new Vector2(0, -225));
            Listen(cancel, controller.CancelProgressReset);
            Set(controller, "resetConfirmationPanel", overlay.gameObject);
            overlay.gameObject.SetActive(false);
        }

        private static Slider SliderRow(Transform parent, string name, string subtitle, float y, out TMP_Text value)
        {
            RectTransform row = Rect(name + "Row", parent);
            Place(row, new Vector2(700, 158), new Vector2(0, y));
            Color accent = name == "SFX" ? Lilac : Mint;
            RectTransform surface = Panel("Surface", row, Color.white, false);
            Stretch(surface);
            TextAt(row, "Label", name, 34, Navy, new Vector2(220, 44), new Vector2(26, 47), new Vector2(0, .5f), TextAlignmentOptions.Left);
            TextAt(row, "Description", subtitle, 26, Muted, new Vector2(470, 34), new Vector2(26, 4), new Vector2(0, .5f), TextAlignmentOptions.Left);
            RectTransform valueBadge = Panel("ValueBadge", row, accent, false);
            Place(valueBadge, new Vector2(144, 62), new Vector2(-14, 40), new Vector2(1, .5f));
            value = TextAt(row, "Value", "100%", 32, Navy, new Vector2(144, 60), new Vector2(-14, 40), new Vector2(1, .5f));
            RectTransform sliderRect = Rect(name + "Slider", row);
            Place(sliderRect, new Vector2(644, 96), new Vector2(0, -44));
            Image track = sliderRect.gameObject.AddComponent<Image>();
            track.color = Color.clear; track.raycastTarget = true;
            RectTransform visualTrack = Panel("Track", sliderRect, Line, false);
            Place(visualTrack, new Vector2(644, 18), Vector2.zero);
            Slider slider = sliderRect.gameObject.AddComponent<Slider>();
            RectTransform fillArea = Rect("FillArea", sliderRect);
            fillArea.anchorMin = new Vector2(0, .5f); fillArea.anchorMax = new Vector2(1, .5f);
            fillArea.pivot = new Vector2(.5f, .5f); fillArea.sizeDelta = new Vector2(0, 18);
            fillArea.anchoredPosition = Vector2.zero;
            RectTransform fill = Panel("Fill", fillArea, Color.Lerp(accent, Navy, .16f), false); Stretch(fill);
            RectTransform handleArea = Rect("HandleArea", sliderRect);
            handleArea.anchorMin = new Vector2(0, .5f); handleArea.anchorMax = new Vector2(1, .5f);
            handleArea.pivot = new Vector2(.5f, .5f); handleArea.sizeDelta = new Vector2(-56, 56);
            handleArea.anchoredPosition = Vector2.zero;
            RectTransform handle = Panel("Handle", handleArea, Cream, true); Place(handle, new Vector2(56, 0), Vector2.zero);
            AddShadow(handle.gameObject, accent, 4f);
            Outline handleOutline = handle.gameObject.AddComponent<Outline>();
            handleOutline.effectColor = new Color(Navy.r, Navy.g, Navy.b, .16f);
            handleOutline.effectDistance = new Vector2(2, -2);
            RectTransform grip = Panel("Grip", handle, accent, false); Place(grip, new Vector2(28, 28), Vector2.zero);
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 0; slider.maxValue = 1; slider.value = 1;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        private static Toggle ToggleAt(Transform parent)
        {
            RectTransform rect = Panel("SoundToggle", parent, Mint, true);
            Place(rect, new Vector2(96, 96), new Vector2(-12, 0), new Vector2(1, .5f));
            rect.GetComponent<Image>().pixelsPerUnitMultiplier = 2.6f;
            AddShadow(rect.gameObject, Mint, 5f);
            Toggle toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = rect.GetComponent<Image>();
            RectTransform check = Panel("Checkmark", rect, Navy, false);
            Place(check, new Vector2(60, 60), Vector2.zero);
            Image checkImage = check.GetComponent<Image>();
            checkImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            checkImage.type = Image.Type.Simple;
            toggle.graphic = checkImage; toggle.isOn = true;
            toggle.navigation = new Navigation { mode = Navigation.Mode.None };
            return toggle;
        }

        private static void ClearCanvas(Canvas canvas)
        {
            RemoveTutorial(canvas);
            for (int i = canvas.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(canvas.transform.GetChild(i).gameObject);
            foreach (AudioSettingsPanel old in canvas.GetComponents<AudioSettingsPanel>()) UnityEngine.Object.DestroyImmediate(old);
            foreach (GameplayControlsView old in canvas.GetComponents<GameplayControlsView>()) UnityEngine.Object.DestroyImmediate(old);
            foreach (GameplayOutcomeView old in canvas.GetComponents<GameplayOutcomeView>()) UnityEngine.Object.DestroyImmediate(old);
        }

        private static void ConfigureCanvas(Canvas canvas)
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.layer = parent.gameObject.layer; obj.transform.SetParent(parent, false);
            return obj.GetComponent<RectTransform>();
        }

        private static RectTransform Panel(string name, Transform parent, Color color, bool raycast)
        {
            RectTransform rect = Rect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = raycast; image.sprite = Rounded; image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            if (name == "Background" || name.EndsWith("Overlay", StringComparison.Ordinal) || name == "Win" || name == "Lose")
            {
                image.sprite = null;
                image.type = Image.Type.Simple;
            }
            return rect;
        }

        private static TMP_Text TextAt(Transform parent, string name, string text, float size, Color color, Vector2 dimensions,
            Vector2 position, Vector2? anchor = null, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            RectTransform rect = Rect(name, parent); Place(rect, dimensions, position, anchor);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Font != null ? Font : TMP_Settings.defaultFontAsset;
            label.text = text; label.fontSize = size; label.enableAutoSizing = true;
            label.fontSizeMin = size * .92f; label.fontSizeMax = size; label.color = color;
            label.alignment = alignment; label.raycastTarget = false;
            label.fontStyle = FontStyles.Normal;
            return label;
        }

        private static Button ButtonAt(Transform parent, string name, string label, bool primary, Vector2 dimensions,
            Vector2 position, Vector2? anchor = null)
        {
            Color fill = primary ? Coral : Mint;
            RectTransform rect = Panel(name, parent, fill, true);
            Place(rect, dimensions, position, anchor);
            rect.GetComponent<Image>().pixelsPerUnitMultiplier = primary ? 1.6f : 1f;
            AddShadow(rect.gameObject, fill, primary ? 10f : 7f);
            RectTransform shine = Panel("TopEdge", rect, new Color(Cream.r, Cream.g, Cream.b, .55f), false);
            Place(shine, new Vector2(Mathf.Max(0f, dimensions.x - 80f), 4f),
                new Vector2(0f, dimensions.y * .5f - 13f));
            Button button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1f, .98f, .94f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.90f, .93f, .96f); colors.disabledColor = new Color(.82f, .86f, .88f, .80f);
            colors.fadeDuration = .1f; button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            TMP_Text text = TextAt(rect, "Label", label, primary ? 42 : 34, Navy,
                dimensions - new Vector2(32, 12), Vector2.zero);
            Stretch(text.rectTransform); text.rectTransform.offsetMin = new Vector2(16, 6); text.rectTransform.offsetMax = new Vector2(-16, -6);
            return button;
        }

        private static void Place(RectTransform rect, Vector2 size, Vector2 position, Vector2? anchor = null)
        {
            Vector2 point = anchor ?? new Vector2(.5f, .5f);
            rect.anchorMin = rect.anchorMax = rect.pivot = point;
            rect.sizeDelta = size; rect.anchoredPosition = position;
        }
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static Color ModalDim(float alpha) => new Color(Navy.r, Navy.g, Navy.b, alpha);

        private static void AddShadow(GameObject obj, Color? surface = null, float depth = 11f)
        {
            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = surface.HasValue
                ? Color.Lerp(surface.Value, Navy, .20f)
                : new Color(Navy.r, Navy.g, Navy.b, .12f);
            shadow.effectDistance = new Vector2(0, -depth); shadow.useGraphicAlpha = true;
        }
        private static void Listen(Button button, UnityAction action) => UnityEventTools.AddPersistentListener(button.onClick, action);
        private static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null) throw new InvalidOperationException(target.name + " missing property " + name);
            property.objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetColor(UnityEngine.Object target, string name, Color value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(name).colorValue = value; serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static T Find<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T value = root.GetComponentInChildren<T>(true); if (value != null) return value;
            }
            return null;
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
#endif

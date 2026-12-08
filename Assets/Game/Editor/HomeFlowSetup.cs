#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using CarJam;
using FMODUnity;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarJamEditor
{
    public static class HomeFlowSetup
    {
        private const string HomeScenePath = "Assets/Game/Scenes/HomeScreen.unity";
        private const string MainGameScenePath = "Assets/Game/Scenes/MainGame.unity";
        private const string LevelCatalogPath = "Assets/Game/Data/LevelCatalog.asset";
        private static readonly Vector2 UiReferenceResolution = new Vector2(1080f, 1920f);

        [MenuItem("CarJam/Setup Home Screen Flow")]
        public static void Apply()
        {
            try
            {
                AssetDatabase.Refresh();

                Scene mainGameScene = EditorSceneManager.OpenScene(
                    MainGameScenePath,
                    OpenSceneMode.Single);
                LevelLoader levelLoader = FindSingleComponent<LevelLoader>(mainGameScene);
                if (levelLoader == null)
                {
                    throw new InvalidOperationException(
                        $"LevelLoader was not found in '{MainGameScenePath}'.");
                }

                LevelCatalog catalog = EnsureLevelCatalog(levelLoader);
                SetupMainGameScene(mainGameScene, levelLoader, catalog);
                EditorSceneManager.SaveScene(mainGameScene);

                catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelCatalogPath);
                SetupHomeScene(catalog);
                PutHomeFirstInBuildSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                ValidateOrThrow();
                EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
                Debug.Log("[CarJam] HomeScreen flow setup and validation completed successfully.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
        }

        [MenuItem("CarJam/Validate Home Screen Flow")]
        public static void ValidateOrThrow()
        {
            List<string> errors = new List<string>();
            LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelCatalogPath);
            if (catalog == null)
            {
                errors.Add($"Missing level catalog at '{LevelCatalogPath}'.");
            }
            else
            {
                if (catalog.Count <= 0)
                {
                    errors.Add("Level catalog contains no levels.");
                }

                for (int i = 0; i < catalog.Count; i++)
                {
                    if (catalog.GetLevel(i) == null)
                    {
                        errors.Add($"Level catalog entry {i} is missing.");
                    }
                }
            }

            ValidateBuildSettings(errors);
            ValidateHomeScene(catalog, errors);
            ValidateMainGameScene(catalog, errors);

            if (catalog != null && catalog.Count > 0)
            {
                ValidateProgressStorage(catalog.Count, errors);
            }

            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    "CarJam HomeScreen validation failed:\n- " + string.Join("\n- ", errors));
            }

            Debug.Log("[CarJam] HomeScreen flow validation passed.");
        }

        private static LevelCatalog EnsureLevelCatalog(LevelLoader levelLoader)
        {
            LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelCatalogPath);
            bool created = catalog == null;
            if (created)
            {
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, LevelCatalogPath);
            }

            SerializedObject catalogObject = new SerializedObject(catalog);
            SerializedProperty catalogLevels = catalogObject.FindProperty("levels");
            if (catalogLevels.arraySize == 0)
            {
                SerializedObject loaderObject = new SerializedObject(levelLoader);
                SerializedProperty legacyLevels = loaderObject.FindProperty("levels");
                catalogLevels.arraySize = legacyLevels.arraySize;
                for (int i = 0; i < legacyLevels.arraySize; i++)
                {
                    catalogLevels.GetArrayElementAtIndex(i).objectReferenceValue =
                        legacyLevels.GetArrayElementAtIndex(i).objectReferenceValue;
                }

                catalogObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
            }

            if (catalog.Count <= 0)
            {
                throw new InvalidOperationException(
                    "Cannot create the shared LevelCatalog because MainGame has no configured levels.");
            }

            if (created)
            {
                Debug.Log($"[CarJam] Created shared level catalog with {catalog.Count} levels.");
            }

            return catalog;
        }

        private static void SetupMainGameScene(
            Scene scene,
            LevelLoader levelLoader,
            LevelCatalog catalog)
        {
            SerializedObject loaderObject = new SerializedObject(levelLoader);
            loaderObject.FindProperty("levelCatalog").objectReferenceValue = catalog;
            loaderObject.FindProperty("homeSceneName").stringValue = "HomeScreen";
            loaderObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(levelLoader);

            Canvas canvas = FindSingleComponent<Canvas>(scene);
            if (canvas == null)
            {
                throw new InvalidOperationException("MainGame Canvas was not found.");
            }

            ConfigureResponsiveCanvas(canvas);

            GameManager gameManager = FindSingleComponent<GameManager>(scene);
            FMODAudioManager audioManager = FindSingleComponent<FMODAudioManager>(scene);
            if (gameManager == null)
            {
                throw new InvalidOperationException("MainGame GameManager was not found.");
            }

            if (audioManager == null)
            {
                throw new InvalidOperationException("MainGame FMODAudioManager was not found.");
            }

            RectTransform gameplayHud = EnsureGameplayHud(canvas, gameManager);

            Transform existing = gameplayHud.Find("HomeButton") ??
                canvas.transform.Find("HomeButton");
            Button homeButton;
            if (existing == null)
            {
                homeButton = CreateButton(
                    gameplayHud,
                    "HomeButton",
                    "Home",
                    new Vector2(176f, 64f),
                    new Vector2(28f, -28f),
                    new Vector2(0f, 1f));
            }
            else
            {
                homeButton = existing.GetComponent<Button>();
                if (homeButton == null)
                {
                    throw new InvalidOperationException(
                        "MainGame/HomeButton exists but has no Button component.");
                }

                existing.SetParent(gameplayHud, false);
            }

            ConfigureGameplayButton(
                homeButton,
                "Home",
                new Vector2(176f, 64f),
                new Vector2(28f, -28f),
                new Vector2(0f, 1f));

            AddPersistentListenerOnce(
                homeButton,
                levelLoader,
                nameof(LevelLoader.ReturnToHome),
                levelLoader.ReturnToHome);

            ConfigureTimerDisplay(gameplayHud, gameManager);

            Transform existingRunButton = gameplayHud.Find("RunButton") ??
                canvas.transform.Find("RunButton");
            Button runButton;
            if (existingRunButton == null)
            {
                runButton = CreateButton(
                    gameplayHud,
                    "RunButton",
                    "Run",
                    new Vector2(224f, 64f),
                    new Vector2(0f, 28f),
                    new Vector2(0.5f, 0f));
            }
            else
            {
                runButton = existingRunButton.GetComponent<Button>();
                if (runButton == null)
                {
                    throw new InvalidOperationException(
                        "MainGame/RunButton exists but has no Button component.");
                }

                existingRunButton.SetParent(gameplayHud, false);
            }

            ConfigureGameplayButton(
                runButton,
                "Run",
                new Vector2(224f, 64f),
                new Vector2(0f, 28f),
                new Vector2(0.5f, 0f));

            AddPersistentListenerOnce(
                runButton,
                audioManager,
                nameof(FMODAudioManager.PlayClick),
                audioManager.PlayClick);
            AddPersistentListenerOnce(
                runButton,
                gameManager,
                nameof(GameManager.BeginRun),
                gameManager.BeginRun);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void SetupHomeScene(LevelCatalog catalog)
        {
            Scene scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(HomeScenePath) == null
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)
                : EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);

            catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelCatalogPath);
            if (catalog == null)
            {
                throw new InvalidOperationException(
                    $"LevelCatalog could not be reloaded from '{LevelCatalogPath}'.");
            }

            ClearScene(scene);

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.07f, 0.09f, 1f);
            camera.cullingMask = 0;
            cameraObject.AddComponent<StudioListener>();

            GameObject canvasObject = new GameObject(
                "Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));

            GameObject controllerObject = new GameObject("HomeScreenController");
            HomeScreenController controller = controllerObject.AddComponent<HomeScreenController>();

            RectTransform mainPanel = CreateFullScreenRect("MainPanel", canvas.transform);
            RectTransform settingsPanel = CreateFullScreenRect("SettingsPanel", canvas.transform);
            RectTransform confirmationPanel = CreateFullScreenRect(
                "ResetConfirmationPanel",
                canvas.transform);

            Button levelButton = CreateButton(
                mainPanel,
                "LevelButton",
                "Level 1",
                new Vector2(480f, 120f),
                new Vector2(0f, 80f),
                new Vector2(0.5f, 0.5f));
            TMP_Text levelLabel = levelButton.GetComponentInChildren<TMP_Text>(true);
            Button settingsButton = CreateButton(
                mainPanel,
                "SettingsButton",
                "Settings",
                new Vector2(480f, 100f),
                new Vector2(0f, -80f),
                new Vector2(0.5f, 0.5f));

            CreateText(
                settingsPanel,
                "SettingsTitle",
                "Settings",
                48f,
                new Vector2(600f, 90f),
                new Vector2(0f, 220f));
            Button resetButton = CreateButton(
                settingsPanel,
                "ResetProgressButton",
                "Reset Progress",
                new Vector2(480f, 110f),
                new Vector2(0f, 40f),
                new Vector2(0.5f, 0.5f));
            Button settingsBackButton = CreateButton(
                settingsPanel,
                "SettingsBackButton",
                "Back",
                new Vector2(360f, 96f),
                new Vector2(0f, -120f),
                new Vector2(0.5f, 0.5f));

            CreateText(
                confirmationPanel,
                "ResetQuestion",
                "Reset progress to Level 1?",
                42f,
                new Vector2(850f, 120f),
                new Vector2(0f, 210f));
            Button confirmResetButton = CreateButton(
                confirmationPanel,
                "ConfirmResetButton",
                "Reset",
                new Vector2(420f, 108f),
                new Vector2(0f, 35f),
                new Vector2(0.5f, 0.5f));
            Button cancelResetButton = CreateButton(
                confirmationPanel,
                "CancelResetButton",
                "Cancel",
                new Vector2(420f, 96f),
                new Vector2(0f, -120f),
                new Vector2(0.5f, 0.5f));

            SerializedObject controllerData = new SerializedObject(controller);
            controllerData.FindProperty("levelCatalog").objectReferenceValue = catalog;
            controllerData.FindProperty("mainPanel").objectReferenceValue = mainPanel.gameObject;
            controllerData.FindProperty("settingsPanel").objectReferenceValue = settingsPanel.gameObject;
            controllerData.FindProperty("resetConfirmationPanel").objectReferenceValue =
                confirmationPanel.gameObject;
            controllerData.FindProperty("levelButton").objectReferenceValue = levelButton;
            controllerData.FindProperty("levelButtonLabel").objectReferenceValue = levelLabel;
            controllerData.FindProperty("gameplaySceneName").stringValue = "MainGame";
            controllerData.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(
                levelButton.onClick,
                controller.PlayHighestUnlockedLevel);
            UnityEventTools.AddPersistentListener(settingsButton.onClick, controller.OpenSettings);
            UnityEventTools.AddPersistentListener(resetButton.onClick, controller.RequestResetProgress);
            UnityEventTools.AddPersistentListener(settingsBackButton.onClick, controller.CloseSettings);
            UnityEventTools.AddPersistentListener(confirmResetButton.onClick, controller.ConfirmResetProgress);
            UnityEventTools.AddPersistentListener(cancelResetButton.onClick, controller.CancelResetProgress);

            settingsPanel.gameObject.SetActive(false);
            confirmationPanel.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, HomeScenePath);
        }

        private static void PutHomeFirstInBuildSettings()
        {
            bool hasLoading = AssetDatabase.LoadAssetAtPath<SceneAsset>(CarJamLoadingSetup.ScenePath) != null;
            List<EditorBuildSettingsScene> orderedScenes = new List<EditorBuildSettingsScene>();
            if (hasLoading) orderedScenes.Add(new EditorBuildSettingsScene(CarJamLoadingSetup.ScenePath, true));
            orderedScenes.Add(new EditorBuildSettingsScene(HomeScenePath, true));
            orderedScenes.Add(new EditorBuildSettingsScene(MainGameScenePath, true));

            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.globalScenes)
            {
                if (string.Equals(scene.path, HomeScenePath, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(scene.path, MainGameScenePath, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(scene.path, CarJamLoadingSetup.ScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                orderedScenes.Add(scene);
            }

            EditorBuildSettings.globalScenes = orderedScenes.ToArray();
            EditorBuildSettings.scenes = orderedScenes.ToArray();
            CarJamLoadingSetup.SaveBuildSceneList();
        }

        private static void ValidateBuildSettings(List<string> errors)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            bool hasLoading = AssetDatabase.LoadAssetAtPath<SceneAsset>(CarJamLoadingSetup.ScenePath) != null;
            string[] expected = hasLoading ? new[] { CarJamLoadingSetup.ScenePath, HomeScenePath, MainGameScenePath } : new[] { HomeScenePath, MainGameScenePath };
            if (scenes.Length < expected.Length || expected.Where((path, index) =>
                index >= scenes.Length || !scenes[index].enabled || !string.Equals(scenes[index].path, path, StringComparison.OrdinalIgnoreCase)).Any())
            {
                errors.Add(hasLoading ? "Build Settings must contain enabled Loading, HomeScreen, then MainGame." :
                    "Build Settings must contain enabled HomeScreen first and MainGame second.");
            }
        }

        private static void ValidateHomeScene(LevelCatalog catalog, List<string> errors)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(HomeScenePath) == null)
            {
                errors.Add($"Missing HomeScreen scene at '{HomeScenePath}'.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
            catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelCatalogPath);
            HomeScreenController controller = FindSingleComponent<HomeScreenController>(scene);
            Canvas canvas = FindSingleComponent<Canvas>(scene);
            EventSystem eventSystem = FindSingleComponent<EventSystem>(scene);
            StudioListener studioListener = FindSingleComponent<StudioListener>(scene);
            Require(controller, "HomeScreenController is missing.", errors);
            Require(canvas, "HomeScreen Canvas is missing.", errors);
            Require(eventSystem, "HomeScreen EventSystem is missing.", errors);
            Require(studioListener, "HomeScreen FMOD Studio Listener is missing.", errors);

            if (controller != null)
            {
                SerializedObject controllerData = new SerializedObject(controller);
                UnityEngine.Object assignedCatalog =
                    controllerData.FindProperty("levelCatalog").objectReferenceValue;
                if (assignedCatalog == null ||
                    !string.Equals(
                        AssetDatabase.GetAssetPath(assignedCatalog),
                        LevelCatalogPath,
                        StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add("HomeScreenController is not wired to the shared LevelCatalog.");
                }

                RequireReference(controllerData, "mainPanel", errors);
                RequireReference(controllerData, "settingsPanel", errors);
                RequireReference(controllerData, "resetConfirmationPanel", errors);
                RequireReference(controllerData, "levelButton", errors);
                RequireReference(controllerData, "levelButtonLabel", errors);
            }
        }

        private static void ValidateMainGameScene(LevelCatalog catalog, List<string> errors)
        {
            Scene scene = EditorSceneManager.OpenScene(MainGameScenePath, OpenSceneMode.Single);
            catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelCatalogPath);
            LevelLoader loader = FindSingleComponent<LevelLoader>(scene);
            if (loader == null)
            {
                errors.Add("MainGame LevelLoader is missing.");
                return;
            }

            SerializedObject loaderData = new SerializedObject(loader);
            UnityEngine.Object assignedCatalog =
                loaderData.FindProperty("levelCatalog").objectReferenceValue;
            if (assignedCatalog == null ||
                !string.Equals(
                    AssetDatabase.GetAssetPath(assignedCatalog),
                    LevelCatalogPath,
                    StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("MainGame LevelLoader is not wired to the shared LevelCatalog.");
            }

            Canvas canvas = FindSingleComponent<Canvas>(scene);
            CanvasScaler scaler = canvas != null ? canvas.GetComponent<CanvasScaler>() : null;
            if (canvas == null ||
                scaler == null ||
                scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                scaler.referenceResolution != UiReferenceResolution ||
                !Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f))
            {
                errors.Add(
                    "MainGame Canvas is not configured for responsive 1080x1920 scaling.");
            }

            if (canvas != null && !canvas.pixelPerfect)
            {
                errors.Add("MainGame Canvas pixel-perfect rendering is disabled.");
            }

            GameManager gameManager = FindSingleComponent<GameManager>(scene);
            GameObject gameplayHud = FindGameObject(scene, "GameplayHUD");
            GameplayHudController hudController =
                FindSingleComponent<GameplayHudController>(scene);
            if (gameplayHud == null ||
                canvas == null ||
                gameplayHud.transform.parent != canvas.transform)
            {
                errors.Add("MainGame GameplayHUD is missing or is not a direct Canvas child.");
            }

            if (hudController == null)
            {
                errors.Add("MainGame GameplayHudController is missing.");
            }
            else
            {
                SerializedObject hudData = new SerializedObject(hudController);
                if (hudData.FindProperty("gameManager").objectReferenceValue != gameManager ||
                    hudData.FindProperty("gameplayHud").objectReferenceValue != gameplayHud)
                {
                    errors.Add("MainGame GameplayHudController references are incorrect.");
                }
            }

            GameObject winPanel =
                loaderData.FindProperty("winPanel").objectReferenceValue as GameObject;
            if (gameplayHud != null &&
                winPanel != null &&
                winPanel.transform.IsChildOf(gameplayHud.transform))
            {
                errors.Add("MainGame Win panel must remain outside GameplayHUD.");
            }

            GameObject homeButtonObject = FindGameObject(scene, "HomeButton");
            Button homeButton = homeButtonObject != null
                ? homeButtonObject.GetComponent<Button>()
                : null;
            if (homeButton == null)
            {
                errors.Add("MainGame HomeButton is missing.");
            }
            else if (gameplayHud == null ||
                homeButton.transform.parent != gameplayHud.transform)
            {
                errors.Add("MainGame HomeButton is not inside GameplayHUD.");
            }

            GameObject runButtonObject = FindGameObject(scene, "RunButton");
            Button runButton = runButtonObject != null
                ? runButtonObject.GetComponent<Button>()
                : null;
            if (runButton == null)
            {
                errors.Add("MainGame RunButton is missing.");
                return;
            }
            else if (gameplayHud == null ||
                runButton.transform.parent != gameplayHud.transform)
            {
                errors.Add("MainGame RunButton is not inside GameplayHUD.");
            }

            FMODAudioManager audioManager = FindSingleComponent<FMODAudioManager>(scene);
            GameplayTimerView timerView = FindSingleComponent<GameplayTimerView>(scene);
            if (timerView == null)
            {
                errors.Add("MainGame GameplayTimerView is missing.");
            }
            else
            {
                SerializedObject timerData = new SerializedObject(timerView);
                if (timerData.FindProperty("gameManager").objectReferenceValue != gameManager)
                {
                    errors.Add("MainGame timer is not wired to GameManager.");
                }

                TMP_Text timerLabel =
                    timerData.FindProperty("timerLabel").objectReferenceValue as TMP_Text;
                if (timerLabel == null || timerLabel.gameObject.name != "TimerLabel")
                {
                    errors.Add("MainGame timer TextMeshPro label is missing.");
                }

                RectTransform timerRect = timerView.GetComponent<RectTransform>();
                Vector2 timerAnchor = new Vector2(0.5f, 1f);
                if (timerRect == null ||
                    timerRect.anchorMin != timerAnchor ||
                    timerRect.anchorMax != timerAnchor ||
                    timerRect.pivot != timerAnchor ||
                    timerRect.sizeDelta != new Vector2(224f, 64f) ||
                    timerRect.anchoredPosition != new Vector2(0f, -28f))
                {
                    errors.Add("MainGame timer top-center layout is incorrect.");
                }

                if (gameplayHud == null ||
                    timerView.transform.parent != gameplayHud.transform)
                {
                    errors.Add("MainGame TimerDisplay is not inside GameplayHUD.");
                }
            }

            if (!HasPersistentListener(
                    runButton,
                    gameManager,
                    nameof(GameManager.BeginRun)))
            {
                errors.Add("MainGame RunButton is not wired to GameManager.BeginRun.");
            }

            if (!HasPersistentListener(
                    runButton,
                    audioManager,
                    nameof(FMODAudioManager.PlayClick)))
            {
                errors.Add("MainGame RunButton is not wired to FMODAudioManager.PlayClick.");
            }

            ValidateButtonLayout(
                homeButton,
                "HomeButton",
                new Vector2(176f, 64f),
                new Vector2(28f, -28f),
                new Vector2(0f, 1f),
                errors);
            ValidateButtonLayout(
                runButton,
                "RunButton",
                new Vector2(224f, 64f),
                new Vector2(0f, 28f),
                new Vector2(0.5f, 0f),
                errors);
        }

        private static void ValidateProgressStorage(int levelCount, List<string> errors)
        {
            bool hadOriginalValue = PlayerPrefs.HasKey(LevelProgress.HighestUnlockedLevelKey);
            int originalValue = PlayerPrefs.GetInt(LevelProgress.HighestUnlockedLevelKey, 1);
            try
            {
                PlayerPrefs.DeleteKey(LevelProgress.HighestUnlockedLevelKey);
                if (LevelProgress.GetHighestUnlockedLevelNumber(levelCount) != 1)
                {
                    errors.Add("Progress default is not Level 1.");
                }

                LevelProgress.RecordWin(0, levelCount, levelCount > 1);
                int expectedAfterWin = levelCount > 1 ? 2 : 1;
                if (LevelProgress.GetHighestUnlockedLevelNumber(levelCount) != expectedAfterWin)
                {
                    errors.Add("Winning Level 1 did not persist the expected next unlocked level.");
                }

                LevelProgress.RecordWin(0, levelCount, levelCount > 1);
                if (LevelProgress.GetHighestUnlockedLevelNumber(levelCount) != expectedAfterWin)
                {
                    errors.Add("Replaying a lower level overwrote the highest unlocked level.");
                }

                PlayerPrefs.SetInt(LevelProgress.HighestUnlockedLevelKey, int.MaxValue);
                if (LevelProgress.GetHighestUnlockedLevelNumber(levelCount) != levelCount)
                {
                    errors.Add("Invalid saved progress was not clamped to available level data.");
                }

                LevelProgress.ResetProgress();
                if (LevelProgress.GetHighestUnlockedLevelNumber(levelCount) != 1)
                {
                    errors.Add("Reset Progress did not return to Level 1.");
                }
            }
            finally
            {
                if (hadOriginalValue)
                {
                    PlayerPrefs.SetInt(LevelProgress.HighestUnlockedLevelKey, originalValue);
                }
                else
                {
                    PlayerPrefs.DeleteKey(LevelProgress.HighestUnlockedLevelKey);
                }

                PlayerPrefs.Save();
                LevelProgress.EndGameplaySession();
            }
        }

        private static RectTransform CreateFullScreenRect(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 size,
            Vector2 anchoredPosition,
            Vector2 anchor)
        {
            GameObject buttonObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.SetParent(parent, false);
            buttonRect.anchorMin = anchor;
            buttonRect.anchorMax = anchor;
            buttonRect.pivot = anchor;
            buttonRect.sizeDelta = size;
            buttonRect.anchoredPosition = anchoredPosition;

            Image image = buttonObject.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = new Color(0.16f, 0.38f, 0.48f, 1f);

            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            TMP_Text buttonLabel = CreateText(
                buttonRect,
                "Label",
                label,
                38f,
                size,
                Vector2.zero);
            RectTransform labelRect = buttonLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(16f, 8f);
            labelRect.offsetMax = new Vector2(-16f, -8f);
            buttonLabel.raycastTarget = false;
            return button;
        }

        private static RectTransform EnsureGameplayHud(Canvas canvas, GameManager gameManager)
        {
            Transform existing = canvas.transform.Find("GameplayHUD");
            RectTransform hudRect;
            if (existing == null)
            {
                GameObject hudObject = new GameObject("GameplayHUD", typeof(RectTransform));
                hudRect = hudObject.GetComponent<RectTransform>();
                hudRect.SetParent(canvas.transform, false);
                hudObject.layer = canvas.gameObject.layer;
            }
            else
            {
                hudRect = existing.GetComponent<RectTransform>();
                if (hudRect == null)
                {
                    throw new InvalidOperationException(
                        "MainGame/GameplayHUD exists but has no RectTransform.");
                }
            }

            hudRect.anchorMin = Vector2.zero;
            hudRect.anchorMax = Vector2.one;
            hudRect.pivot = new Vector2(0.5f, 0.5f);
            hudRect.offsetMin = Vector2.zero;
            hudRect.offsetMax = Vector2.zero;
            hudRect.gameObject.SetActive(true);

            GameplayHudController controller =
                canvas.GetComponent<GameplayHudController>();
            if (controller == null)
            {
                controller = canvas.gameObject.AddComponent<GameplayHudController>();
            }

            SerializedObject controllerData = new SerializedObject(controller);
            controllerData.FindProperty("gameManager").objectReferenceValue = gameManager;
            controllerData.FindProperty("gameplayHud").objectReferenceValue = hudRect.gameObject;
            controllerData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hudRect);
            EditorUtility.SetDirty(controller);
            return hudRect;
        }

        private static void ConfigureResponsiveCanvas(Canvas canvas)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UiReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            canvas.pixelPerfect = true;
            EditorUtility.SetDirty(scaler);
            EditorUtility.SetDirty(canvas);
        }

        private static void ConfigureGameplayButton(
            Button button,
            string labelText,
            Vector2 size,
            Vector2 anchoredPosition,
            Vector2 anchor)
        {
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
            {
                throw new InvalidOperationException($"{button.name} has no TextMeshPro label.");
            }

            label.text = labelText;
            label.fontSize = 34f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 24f;
            label.fontSizeMax = 34f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(14f, 6f);
            labelRect.offsetMax = new Vector2(-14f, -6f);

            EditorUtility.SetDirty(rect);
            EditorUtility.SetDirty(label);
        }

        private static void ConfigureTimerDisplay(Transform parent, GameManager gameManager)
        {
            Transform canvasTransform = parent.parent;
            Transform existing = parent.Find("TimerDisplay");
            if (existing == null && canvasTransform != null)
            {
                existing = canvasTransform.Find("TimerDisplay");
            }

            if (canvasTransform != null)
            {
                GameplayTimerView[] timerViews =
                    canvasTransform.GetComponentsInChildren<GameplayTimerView>(true);
                for (int i = 0; i < timerViews.Length; i++)
                {
                    if (existing == null)
                    {
                        existing = timerViews[i].transform;
                        continue;
                    }

                    if (timerViews[i].transform != existing)
                    {
                        UnityEngine.Object.DestroyImmediate(timerViews[i].gameObject);
                    }
                }
            }

            GameObject timerObject;
            GameplayTimerView timerView;
            TMP_Text timerLabel;
            if (existing == null)
            {
                timerObject = new GameObject(
                    "TimerDisplay",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(GameplayTimerView));
                timerObject.transform.SetParent(parent, false);
                timerObject.layer = parent.gameObject.layer;

                Image background = timerObject.GetComponent<Image>();
                background.sprite =
                    AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                background.type = Image.Type.Sliced;
                background.color = new Color(0.055f, 0.09f, 0.12f, 0.9f);
                background.raycastTarget = false;

                timerLabel = CreateText(
                    timerObject.transform,
                    "TimerLabel",
                    "00:00",
                    36f,
                    new Vector2(224f, 64f),
                    Vector2.zero);
                timerLabel.gameObject.layer = timerObject.layer;
                timerView = timerObject.GetComponent<GameplayTimerView>();
            }
            else
            {
                existing.SetParent(parent, false);
                timerObject = existing.gameObject;
                timerView = timerObject.GetComponent<GameplayTimerView>();
                timerLabel = timerObject.GetComponentInChildren<TMP_Text>(true);
                if (timerView == null || timerLabel == null)
                {
                    throw new InvalidOperationException(
                        "MainGame/TimerDisplay needs GameplayTimerView and a TextMeshPro label.");
                }
            }

            RectTransform timerRect = timerObject.GetComponent<RectTransform>();
            Vector2 anchor = new Vector2(0.5f, 1f);
            timerRect.anchorMin = anchor;
            timerRect.anchorMax = anchor;
            timerRect.pivot = anchor;
            timerRect.sizeDelta = new Vector2(224f, 64f);
            timerRect.anchoredPosition = new Vector2(0f, -28f);

            RectTransform labelRect = timerLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(12f, 6f);
            labelRect.offsetMax = new Vector2(-12f, -6f);
            timerLabel.fontSize = 36f;
            timerLabel.enableAutoSizing = true;
            timerLabel.fontSizeMin = 26f;
            timerLabel.fontSizeMax = 36f;
            timerLabel.fontStyle = FontStyles.Bold;
            timerLabel.alignment = TextAlignmentOptions.Center;
            timerLabel.raycastTarget = false;

            SerializedObject timerData = new SerializedObject(timerView);
            timerData.FindProperty("gameManager").objectReferenceValue = gameManager;
            timerData.FindProperty("timerLabel").objectReferenceValue = timerLabel;
            timerData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(timerRect);
            EditorUtility.SetDirty(timerLabel);
            EditorUtility.SetDirty(timerView);
        }

        private static void ValidateButtonLayout(
            Button button,
            string buttonName,
            Vector2 size,
            Vector2 anchoredPosition,
            Vector2 anchor,
            List<string> errors)
        {
            if (button == null)
            {
                errors.Add($"MainGame {buttonName} is missing.");
                return;
            }

            RectTransform rect = button.GetComponent<RectTransform>();
            if (rect == null ||
                rect.anchorMin != anchor ||
                rect.anchorMax != anchor ||
                rect.pivot != anchor ||
                rect.sizeDelta != size ||
                rect.anchoredPosition != anchoredPosition)
            {
                errors.Add($"MainGame {buttonName} responsive layout is incorrect.");
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null ||
                !label.enableAutoSizing ||
                !Mathf.Approximately(label.fontSizeMin, 24f) ||
                !Mathf.Approximately(label.fontSizeMax, 34f))
            {
                errors.Add($"MainGame {buttonName} TextMeshPro scaling is incorrect.");
            }
        }

        private static TMP_Text CreateText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            Vector2 size,
            Vector2 anchoredPosition)
        {
            GameObject textObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            TextMeshProUGUI label = textObject.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static void AddPersistentListenerOnce(
            Button button,
            UnityEngine.Object target,
            string methodName,
            UnityEngine.Events.UnityAction action)
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentTarget(i) == target &&
                    button.onClick.GetPersistentMethodName(i) == methodName)
                {
                    return;
                }
            }

            UnityEventTools.AddPersistentListener(button.onClick, action);
            EditorUtility.SetDirty(button);
        }

        private static bool HasPersistentListener(
            Button button,
            UnityEngine.Object target,
            string methodName)
        {
            if (button == null || target == null)
            {
                return false;
            }

            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentTarget(i) == target &&
                    button.onClick.GetPersistentMethodName(i) == methodName)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ClearScene(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(roots[i]);
            }
        }

        private static T FindSingleComponent<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .FirstOrDefault();
        }

        private static GameObject FindGameObject(Scene scene, string objectName)
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(transform => transform.name == objectName)
                .Select(transform => transform.gameObject)
                .FirstOrDefault();
        }

        private static void Require(
            UnityEngine.Object value,
            string message,
            List<string> errors)
        {
            if (value == null)
            {
                errors.Add(message);
            }
        }

        private static void RequireReference(
            SerializedObject serializedObject,
            string propertyName,
            List<string> errors)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null)
            {
                errors.Add($"{serializedObject.targetObject.name}.{propertyName} is not assigned.");
            }
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CarJam;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CarJamEditor
{
    public static class CarJamSubmissionBuild
    {
        public const string PackageId = "com.carjam.student";
        public const string Version = "1.0.4";
        public const int VersionCode = 104;
        public const string BuildDate = "2026-12-11";
        public static readonly string[] Scenes = {
            "Assets/Game/Scenes/Loading.unity", "Assets/Game/Scenes/HomeScreen.unity", "Assets/Game/Scenes/MainGame.unity" };
        private static string Output => Environment.GetEnvironmentVariable("CARJAM_SUBMISSION_DIR") ?? Path.GetFullPath("Builds/Submission_" + BuildDate);
        [MenuItem("CarJam/Submission/Validate Project")]
        public static void ValidateProject()
        {
            if (EditorApplication.isPlaying) throw new BuildFailedException("Exit Play before validating the saved project.");
            var previous = EditorSceneManager.GetSceneManagerSetup();
            if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new BuildFailedException("Save scene changes before the submission audit.");
            var checks = new List<string>();
            void Require(bool valid, string label) { if (!valid) throw new BuildFailedException(label); checks.Add(label); }
            try
            {
                Require(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).SequenceEqual(Scenes), "Build scene order Loading/HomeScreen/MainGame");
                string catalogPath = CarJamLevelSetSwitch.ActiveCatalogPath();
                LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(catalogPath);
                int expectedLevels = catalogPath == CarJamLevelSetSwitch.CatalogV2Path ? 50 : 20;
                Require(catalog != null && catalog.Count == expectedLevels, "Campaign catalog " + Path.GetFileNameWithoutExtension(catalogPath) + " has " + expectedLevels + " levels");
                for (int i = 0; i < catalog.Count; i++)
                {
                    Require(catalog.GetLevel(i) != null && LevelLoader.TryParseLevelJson(catalog.GetLevel(i).text, out LevelData data, out _) && data.level == i + 1, "JSON and catalog level " + (i + 1));
                }
                FMODUnity.EventManager.RefreshBanks();
                foreach (FeedbackCue cue in Enum.GetValues(typeof(FeedbackCue)))
                    Require(FMODUnity.EventManager.EventFromPath(FeedbackAudio.EventPath(cue)) != null, "FMOD Studio event " + cue);
                foreach (string path in new[] { "event:/BFX/Home", "event:/BFX/Background", "event:/SFX/Click", "event:/SFX/Crash", "event:/SFX/Win" })
                    Require(FMODUnity.EventManager.EventFromPath(path) != null, "Original FMOD event " + path);

                foreach (string path in Scenes)
                {
                    Scene scene = EditorSceneManager.OpenScene(path);
                    foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
                    {
                        Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0, "No missing scripts: " + path + "/" + node.name);
                        foreach (Component component in node.GetComponents<Component>())
                        {
                            if (component == null) continue;
                            var serialized = new SerializedObject(component); var property = serialized.GetIterator();
                            while (property.NextVisible(true))
                                if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null && property.objectReferenceInstanceIDValue != 0)
                                    throw new BuildFailedException("Missing reference: " + path + "/" + node.name + "/" + component.GetType().Name + "." + property.propertyPath);
                        }
                    }
                    if (path.EndsWith("MainGame.unity"))
                    {
                        Require(Object.FindFirstObjectByType<LevelLoader>() != null && Object.FindFirstObjectByType<GameManager>() != null, "Gameplay loader and manager exist");
                        var win = Object.FindFirstObjectByType<WinRewardPresenter>(FindObjectsInactive.Include);
                        Require(win != null, "Win reward popup is bound");
                        var serialized = new SerializedObject(win);
                        foreach (string field in new[] { "skin", "loader", "next", "goldTarget", "arrivalBurst", "rewardCount" })
                            Require(serialized.FindProperty(field).objectReferenceValue != null, "Win reference: " + field);
                        Require(serialized.FindProperty("coins").arraySize == 60, "Pool supports 60 reward coins");
                    }
                    foreach (string dependency in AssetDatabase.GetDependencies(path, true).Where(s => s.EndsWith(".mat")))
                    {
                        Material material = AssetDatabase.LoadAssetAtPath<Material>(dependency);
                        Require(material != null && material.shader != null && !ShaderUtil.ShaderHasError(material.shader), "Material and shader valid: " + dependency);
                    }
                }
                Directory.CreateDirectory(Output);
                File.WriteAllText(Path.Combine(Output, "Preflight.txt"), "PASS: " + checks.Count + " checks\n" + string.Join("\n", checks));
                Debug.Log("[CarJam][Submission] Preflight passed: " + checks.Count);
            }
            finally
            {
                // A fresh batch project may have no saved/loaded scene yet.
                if (previous.Any(s => s.isLoaded) && previous.Count(s => s.isActive) == 1)
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        private static void Configure()
        {
            // Keep the user's current Company, Product and icon selections.
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.connectProfiler = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        }

        [MenuItem("CarJam/Submission/Build APK")]
        public static void BuildApk()
        {
            Directory.CreateDirectory(Output);
            ValidateProject(); Configure();
            string apk = Path.Combine(Output, "CarJam_" + Version + "_Submission_" + BuildDate + ".apk");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, target = BuildTarget.Android, locationPathName = apk, options = BuildOptions.DetailedBuildReport });
            File.WriteAllText(Path.Combine(Output, "BuildSummary.txt"), report.summary.result + "\nAPK bytes: " + (File.Exists(apk) ? new FileInfo(apk).Length : 0) + "\nReported build-output bytes: " + report.summary.totalSize + "\nErrors: " + report.summary.totalErrors + "\nWarnings: " + report.summary.totalWarnings + "\nDuration: " + report.summary.totalTime + "\nPackage: " + PackageId + "\nVersion: " + Version + " (" + VersionCode + ")\nABI: ARM64\nBackend: IL2CPP\nDevelopment: false");
            var messages = new List<string>();
            foreach (BuildStep step in report.steps) foreach (BuildStepMessage message in step.messages)
                if (message.type == LogType.Error || message.type == LogType.Warning || message.type == LogType.Exception) messages.Add(step.name + ": " + message.type + ": " + message.content);
            File.WriteAllLines(Path.Combine(Output, "BuildMessages.txt"), messages);
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Submission APK failed: " + report.summary.result);
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(downloads)) { File.Copy(apk, Path.Combine(downloads, Path.GetFileName(apk)), true); apk += " (copied to " + downloads + ")"; }
            Debug.Log("[CarJam][Submission] APK built successfully: " + apk);
        }
    }
}
#endif

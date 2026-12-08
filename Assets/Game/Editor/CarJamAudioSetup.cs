#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CarJam;
using FMODUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CarJamEditor
{
    public static class CarJamAudioSetup
    {
        private static readonly string[] Scenes =
        {
            "Assets/Game/Scenes/HomeScreen.unity",
            "Assets/Game/Scenes/MainGame.unity"
        };

        [MenuItem("CarJam/Audio/Apply Persistent Audio")]
        public static void Apply()
        {
            // Resolve all events before changing a scene so missing banks fail without partial setup.
            EventReference home = ResolveEvent("event:/BFX/Home");
            EventReference game = ResolveEvent("event:/BFX/Background");
            EventReference click = ResolveEvent("event:/SFX/Click");
            EventReference crash = ResolveEvent("event:/SFX/Crash");
            EventReference win = ResolveEvent("event:/SFX/Win");
            ValidateEventKinds();
            foreach (string path in Scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                FMODAudioManager manager = FindManager(scene);
                if (manager == null)
                {
                    GameObject root = new GameObject("FMODAudioManager");
                    SceneManager.MoveGameObjectToScene(root, scene);
                    manager = root.AddComponent<FMODAudioManager>();
                }
                if (manager.transform.parent != null)
                    throw new InvalidOperationException("FMODAudioManager must be a scene root for persistence.");

                SerializedObject serialized = new SerializedObject(manager);
                SetEvent(serialized, "homeMusicEvent", home);
                SetEvent(serialized, "gameplayMusicEvent", game);
                SetEvent(serialized, "clickEvent", click);
                SetEvent(serialized, "crashEvent", crash);
                SetEvent(serialized, "winEvent", win);
                serialized.FindProperty("crossfadeSeconds").floatValue = 0.8f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                manager.enabled = true;
                manager.gameObject.SetActive(true);

                StudioEventEmitter emitter = manager.GetComponent<StudioEventEmitter>();
                if (emitter != null)
                {
                    emitter.EventPlayTrigger = EmitterGameEvent.None;
                    emitter.EventStopTrigger = EmitterGameEvent.None;
                    emitter.enabled = false;
                    EditorUtility.SetDirty(emitter);
                }

                Camera camera = FindCamera(scene);
                if (camera == null) throw new InvalidOperationException($"No camera in {path}.");
                if (camera.GetComponent<StudioListener>() == null)
                    camera.gameObject.AddComponent<StudioListener>();
                EditorUtility.SetDirty(manager);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            ValidateOrThrow();
            EditorSceneManager.OpenScene(Scenes[0], OpenSceneMode.Single);
            Debug.Log("[CarJam][FMOD] Persistent scene music and sound settings configured.");
        }

        [MenuItem("CarJam/Audio/Validate Persistent Audio")]
        public static void ValidateOrThrow()
        {
            ValidateEventKinds();
            foreach (string path in Scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                FMODAudioManager manager = FindManager(scene);
                if (manager == null || !manager.enabled || !manager.gameObject.activeSelf)
                    throw new InvalidOperationException($"Active FMODAudioManager missing in {path}.");
                SerializedObject serialized = new SerializedObject(manager);
                foreach (string field in new[] { "homeMusicEvent", "gameplayMusicEvent", "clickEvent", "crashEvent", "winEvent" })
                {
                    string eventPath = serialized.FindProperty(field).FindPropertyRelative("Path").stringValue;
                    ResolveEvent(eventPath);
                }
                StudioEventEmitter emitter = manager.GetComponent<StudioEventEmitter>();
                if (emitter != null && (emitter.enabled || emitter.EventPlayTrigger != EmitterGameEvent.None))
                    throw new InvalidOperationException($"Legacy BGM emitter still active in {path}.");
                int listeners = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                    listeners += root.GetComponentsInChildren<StudioListener>(true).Length;
                if (listeners != 1)
                    throw new InvalidOperationException($"Expected one FMOD listener in {path}; found {listeners}.");
            }
            Debug.Log("[CarJam][FMOD] Audio scene validation PASS.");
        }

        private static void ValidateEventKinds()
        {
            foreach (string path in new[] { "event:/BFX/Home", "event:/BFX/Background" })
            {
                ResolveEvent(path);
                if (EventManager.EventFromPath(path).IsOneShot)
                    throw new InvalidOperationException($"Music event '{path}' must loop.");
            }
            foreach (string path in new[] { "event:/SFX/Click", "event:/SFX/Crash", "event:/SFX/Win" })
            {
                ResolveEvent(path);
                if (!EventManager.EventFromPath(path).IsOneShot)
                    throw new InvalidOperationException($"SFX event '{path}' must be a one-shot.");
            }
        }

        private static FMODAudioManager FindManager(Scene scene)
        {
            List<FMODAudioManager> managers = new List<FMODAudioManager>();
            foreach (GameObject root in scene.GetRootGameObjects())
                managers.AddRange(root.GetComponentsInChildren<FMODAudioManager>(true));
            if (managers.Count > 1)
                throw new InvalidOperationException($"Multiple audio managers found in {scene.path}.");
            return managers.Count == 1 ? managers[0] : null;
        }

        private static Camera FindCamera(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Camera camera = root.GetComponentInChildren<Camera>(true);
                if (camera != null && camera.CompareTag("MainCamera")) return camera;
            }
            return null;
        }

        private static EventReference ResolveEvent(string path)
        {
            EditorEventRef editorEvent = EventManager.EventFromPath(path);
            if (editorEvent == null || editorEvent.Guid.IsNull)
                throw new InvalidOperationException($"FMOD event '{path}' missing. Build and refresh FMOD banks before setup.");
            return new EventReference { Path = editorEvent.Path, Guid = editorEvent.Guid };
        }

        private static void SetEvent(SerializedObject serialized, string field, EventReference reference)
        {
            SerializedProperty property = serialized.FindProperty(field);
            property.FindPropertyRelative("Path").stringValue = reference.Path;
            SerializedProperty guid = property.FindPropertyRelative("Guid");
            guid.FindPropertyRelative("Data1").intValue = reference.Guid.Data1;
            guid.FindPropertyRelative("Data2").intValue = reference.Guid.Data2;
            guid.FindPropertyRelative("Data3").intValue = reference.Guid.Data3;
            guid.FindPropertyRelative("Data4").intValue = reference.Guid.Data4;
        }
    }
}
#endif

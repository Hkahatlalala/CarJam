#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CarJam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CarJamEditor
{
    public static class CarJamProjectSetup
    {
        private const string GameplayScenePath = "Assets/Game/Scenes/Prototype.unity";
        private const string PrefabFolder = "Assets/Game/Art/Prefabs";
        private const string TilesLayerName = "Tiles";
        private const string CarLayerName = "Car";

        private static readonly IReadOnlyDictionary<string, RoadType> RoadPrefabs =
            new Dictionary<string, RoadType>
            {
                { PrefabFolder + "/Tile_I.prefab", RoadType.I },
                { PrefabFolder + "/Tile_L.prefab", RoadType.L },
                { PrefabFolder + "/Tile_T.prefab", RoadType.T },
                { PrefabFolder + "/Tile_+.prefab", RoadType.Cross },
                { PrefabFolder + "/Tile_Home_+.prefab", RoadType.Cross }
            };

        [MenuItem("CarJam/Setup Current Gameplay Scene")]
        public static void SetupCurrentGameplayScene()
        {
            try
            {
                SetupPrefabs();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
                SetupScene(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                AddGameplaySceneToBuildSettingsIfMissing();
                AssetDatabase.SaveAssets();
                ValidateProjectOrThrow();
                Debug.Log("[CarJam] Prototype gameplay setup and validation completed successfully.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
        }

        [MenuItem("CarJam/Validate Current Gameplay Scene")]
        public static void ValidateProjectOrThrow()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !string.Equals(scene.path, GameplayScenePath, StringComparison.OrdinalIgnoreCase))
            {
                scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            }

            List<string> errors = new List<string>();
            int tilesLayer = LayerMask.NameToLayer(TilesLayerName);
            int carLayer = LayerMask.NameToLayer(CarLayerName);
            if (tilesLayer < 0)
            {
                errors.Add("Required layer 'Tiles' is missing.");
            }

            if (carLayer < 0)
            {
                errors.Add("Required layer 'Car' is missing.");
            }

            GameObject levelObject = FindRoot(scene, "Level");
            GameObject gridObject = FindRoot(scene, "Grid");
            GameObject groundObject = FindRoot(scene, "Ground");
            GameObject carObject = FindRoot(scene, "Car");
            GameObject spawnObject = FindRoot(scene, "CarSpawn");
            GameObject gameManagerObject = FindRoot(scene, "GameManager");
            GameObject gridManagerObject = FindRoot(scene, "GridManager");

            Require(levelObject, "Existing root 'Level' was not found.", errors);
            Require(gridObject, "Existing root 'Grid' was not found.", errors);
            Require(groundObject, "Existing root 'Ground' was not found.", errors);
            Require(carObject, "Existing root 'Car' was not found.", errors);
            Require(spawnObject, "Existing root 'CarSpawn' was not found.", errors);
            Require(gameManagerObject, "Existing root 'GameManager' was not found.", errors);
            Require(gridManagerObject, "Existing root 'GridManager' was not found.", errors);

            if (levelObject != null && levelObject.transform.childCount != 0)
            {
                errors.Add("Level hierarchy changed; the existing Level root must remain empty.");
            }

            if (gridObject != null && gridObject.transform.parent != null)
            {
                errors.Add("Grid must remain an existing scene root.");
            }

            if (groundObject != null && groundObject.transform.parent != null)
            {
                errors.Add("Ground must remain an existing scene root.");
            }

            GridManager gridManager = gridManagerObject != null
                ? gridManagerObject.GetComponent<GridManager>()
                : null;
            GameManager gameManager = gameManagerObject != null
                ? gameManagerObject.GetComponent<GameManager>()
                : null;
            CarController car = carObject != null ? carObject.GetComponent<CarController>() : null;

            Require(gridManager, "GridManager component is missing.", errors);
            Require(gameManager, "GameManager component is missing.", errors);
            Require(car, "CarController component is missing.", errors);

            if (gridManager != null)
            {
                if (gridObject != null && gridManager.GridRoot != gridObject.transform)
                {
                    errors.Add("GridManager.GridRoot is not assigned to the existing Grid root.");
                }

                if (!gridManager.RebuildGrid())
                {
                    errors.Add("GridManager failed to rebuild the current grid.");
                }
                else
                {
                    ValidateGrid(gridManager, tilesLayer, errors);
                }
            }

            if (gameManager != null)
            {
                if (gameManager.GridManager != gridManager)
                {
                    errors.Add("GameManager.GridManager is not wired to the scene GridManager.");
                }

                if (car != null && !gameManager.Cars.Contains(car))
                {
                    errors.Add("GameManager car list does not contain the scene CarController.");
                }
            }

            if (car != null)
            {
                if (carObject.gameObject.layer != carLayer)
                {
                    errors.Add("Car root is not on layer 'Car'.");
                }

                if (spawnObject != null && car.SpawnPoint != spawnObject.transform)
                {
                    errors.Add("CarController.SpawnPoint is not assigned to CarSpawn.");
                }

                Rigidbody body = carObject.GetComponent<Rigidbody>();
                BoxCollider collider = carObject.GetComponent<BoxCollider>();
                if (body == null || !body.isKinematic || body.useGravity)
                {
                    errors.Add("Car requires a kinematic Rigidbody with Use Gravity disabled.");
                }

                if (collider == null || collider.isTrigger)
                {
                    errors.Add("Car requires a non-trigger BoxCollider on its root.");
                }
            }

            ValidateNormalizedPrefab(PrefabFolder + "/Tile_T.prefab", RoadType.T, errors);
            ValidateNormalizedPrefab(PrefabFolder + "/Tile_+.prefab", RoadType.Cross, errors);

            bool isInBuild = EditorBuildSettings.scenes.Any(
                buildScene => string.Equals(
                    buildScene.path,
                    GameplayScenePath,
                    StringComparison.OrdinalIgnoreCase));
            if (!isInBuild)
            {
                errors.Add("Prototype gameplay scene is not present in Scenes In Build.");
            }

            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    "CarJam project validation failed:\n- " + string.Join("\n- ", errors));
            }

            Debug.Log("[CarJam] Project validation passed.");
        }

        private static void SetupPrefabs()
        {
            int tilesLayer = LayerMask.NameToLayer(TilesLayerName);
            if (tilesLayer < 0)
            {
                throw new InvalidOperationException("Required layer 'Tiles' does not exist.");
            }

            foreach (KeyValuePair<string, RoadType> entry in RoadPrefabs)
            {
                bool isHome = entry.Key.EndsWith("Tile_Home_+.prefab", StringComparison.Ordinal);
                bool normalizeRoot = entry.Value == RoadType.T ||
                                     (entry.Value == RoadType.Cross && !isHome);
                ConfigureRoadPrefab(entry.Key, entry.Value, isHome, normalizeRoot, tilesLayer);
            }
        }

        private static void ConfigureRoadPrefab(
            string path,
            RoadType roadType,
            bool isHome,
            bool normalizeRoot,
            int tilesLayer)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.layer = tilesLayer;
                if (normalizeRoot)
                {
                    root.transform.localPosition = Vector3.zero;
                    root.transform.localScale = Vector3.one;

                    BoxCollider[] childColliders = root.GetComponentsInChildren<BoxCollider>(true);
                    for (int i = 0; i < childColliders.Length; i++)
                    {
                        if (childColliders[i].gameObject != root)
                        {
                            UnityEngine.Object.DestroyImmediate(childColliders[i]);
                        }
                    }
                }

                BoxCollider rootCollider = root.GetComponent<BoxCollider>();
                if (rootCollider == null)
                {
                    rootCollider = root.AddComponent<BoxCollider>();
                }

                rootCollider.isTrigger = false;
                rootCollider.center = new Vector3(0f, 0.1f, 0f);
                rootCollider.size = new Vector3(0.95f, 0.2f, 0.95f);

                RoadTile roadTile = root.GetComponent<RoadTile>();
                if (roadTile == null)
                {
                    roadTile = root.AddComponent<RoadTile>();
                }

                SerializedObject tileObject = new SerializedObject(roadTile);
                tileObject.FindProperty("roadType").enumValueIndex = (int)roadType;
                tileObject.FindProperty("isRotatable").boolValue = !isHome;
                tileObject.FindProperty("rotationOffsetQuarterTurns").intValue = 0;
                tileObject.FindProperty("rotationDuration").floatValue = 0.15f;
                tileObject.ApplyModifiedPropertiesWithoutUndo();

                if (isHome)
                {
                    Transform homeTransform = FindDescendant(root.transform, "Home");
                    if (homeTransform == null)
                    {
                        throw new InvalidOperationException($"Home child was not found in '{path}'.");
                    }

                    BoxCollider homeTrigger = homeTransform.GetComponent<BoxCollider>();
                    if (homeTrigger == null)
                    {
                        throw new InvalidOperationException($"Home child in '{path}' has no BoxCollider.");
                    }

                    homeTrigger.isTrigger = true;
                    HomeGoal homeGoal = homeTransform.GetComponent<HomeGoal>();
                    if (homeGoal == null)
                    {
                        homeGoal = homeTransform.gameObject.AddComponent<HomeGoal>();
                    }

                    SerializedObject goalObject = new SerializedObject(homeGoal);
                    goalObject.FindProperty("tile").objectReferenceValue = roadTile;
                    goalObject.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetupScene(Scene scene)
        {
            GameObject gridObject = GetRequiredRoot(scene, "Grid");
            GameObject gridManagerObject = GetRequiredRoot(scene, "GridManager");
            GameObject gameManagerObject = GetRequiredRoot(scene, "GameManager");
            GameObject carObject = GetRequiredRoot(scene, "Car");
            GameObject spawnObject = GetRequiredRoot(scene, "CarSpawn");

            int carLayer = LayerMask.NameToLayer(CarLayerName);
            if (carLayer < 0)
            {
                throw new InvalidOperationException("Required layer 'Car' does not exist.");
            }

            GridManager gridManager = GetOrAddComponent<GridManager>(gridManagerObject);
            SerializedObject gridObjectData = new SerializedObject(gridManager);
            gridObjectData.FindProperty("gridRoot").objectReferenceValue = gridObject.transform;
            gridObjectData.FindProperty("cellSize").floatValue = 1f;
            gridObjectData.FindProperty("alignmentTolerance").floatValue = 0.01f;
            gridObjectData.FindProperty("rebuildOnAwake").boolValue = true;
            gridObjectData.ApplyModifiedPropertiesWithoutUndo();

            GameManager gameManager = GetOrAddComponent<GameManager>(gameManagerObject);
            CarController car = GetOrAddComponent<CarController>(carObject);
            BoxCollider carCollider = carObject.GetComponent<BoxCollider>();
            Rigidbody carBody = carObject.GetComponent<Rigidbody>();
            if (carCollider == null || carBody == null)
            {
                throw new InvalidOperationException("Existing Car root must keep its BoxCollider and Rigidbody.");
            }

            carObject.layer = carLayer;
            carCollider.isTrigger = false;
            carBody.useGravity = false;
            carBody.isKinematic = true;

            SerializedObject carObjectData = new SerializedObject(car);
            carObjectData.FindProperty("spawnPoint").objectReferenceValue = spawnObject.transform;
            carObjectData.FindProperty("gridManager").objectReferenceValue = gridManager;
            carObjectData.FindProperty("gameManager").objectReferenceValue = gameManager;
            carObjectData.FindProperty("carCollider").objectReferenceValue = carCollider;
            SetObjectArray(
                carObjectData.FindProperty("carRenderers"),
                carObject.GetComponentsInChildren<Renderer>(true));
            carObjectData.FindProperty("moveSpeed").floatValue = 2f;
            carObjectData.FindProperty("turnDuration").floatValue = 0.1f;
            carObjectData.ApplyModifiedPropertiesWithoutUndo();

            Camera mainCamera = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(camera => camera.CompareTag("MainCamera"));
            if (mainCamera == null)
            {
                throw new InvalidOperationException("Prototype scene has no Camera tagged MainCamera.");
            }

            SerializedObject managerObjectData = new SerializedObject(gameManager);
            managerObjectData.FindProperty("gridManager").objectReferenceValue = gridManager;
            managerObjectData.FindProperty("inputCamera").objectReferenceValue = mainCamera;
            SerializedProperty carsProperty = managerObjectData.FindProperty("cars");
            carsProperty.arraySize = 1;
            carsProperty.GetArrayElementAtIndex(0).objectReferenceValue = car;
            managerObjectData.FindProperty("levelDurationSeconds").floatValue = 90f;
            managerObjectData.FindProperty("resetDelaySeconds").floatValue = 0.5f;
            managerObjectData.FindProperty("tileRaycastDistance").floatValue = 500f;
            managerObjectData.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(gridManager);
            EditorUtility.SetDirty(gameManager);
            EditorUtility.SetDirty(car);
            EditorUtility.SetDirty(carObject);
        }

        private static void AddGameplaySceneToBuildSettingsIfMissing()
        {
            EditorBuildSettingsScene[] currentScenes = EditorBuildSettings.scenes;
            bool alreadyPresent = currentScenes.Any(
                scene => string.Equals(
                    scene.path,
                    GameplayScenePath,
                    StringComparison.OrdinalIgnoreCase));
            if (alreadyPresent)
            {
                Debug.Log("[CarJam] Gameplay scene is already present in Scenes In Build; existing entries were left untouched.");
                return;
            }

            EditorBuildSettingsScene[] updatedScenes = new EditorBuildSettingsScene[currentScenes.Length + 1];
            Array.Copy(currentScenes, updatedScenes, currentScenes.Length);
            updatedScenes[updatedScenes.Length - 1] =
                new EditorBuildSettingsScene(GameplayScenePath, true);
            EditorBuildSettings.scenes = updatedScenes;
            Debug.Log("[CarJam] Added Prototype gameplay scene at the end of Scenes In Build.");
        }

        private static void ValidateGrid(GridManager gridManager, int tilesLayer, List<string> errors)
        {
            if (gridManager.Tiles.Count != 16)
            {
                errors.Add($"Expected the current 4x4 map to contain 16 tiles, found {gridManager.Tiles.Count}.");
            }

            HashSet<Vector2Int> coordinates = new HashSet<Vector2Int>();
            int homeCount = 0;
            foreach (RoadTile tile in gridManager.Tiles)
            {
                if (!coordinates.Add(tile.Coordinate))
                {
                    errors.Add($"Duplicate tile coordinate {tile.Coordinate}.");
                }

                if (tile.Coordinate.x < 0 || tile.Coordinate.x > 3 ||
                    tile.Coordinate.y < 0 || tile.Coordinate.y > 3)
                {
                    errors.Add($"Tile '{tile.name}' has unexpected coordinate {tile.Coordinate}.");
                }

                if (tile.gameObject.layer != tilesLayer)
                {
                    errors.Add($"Tile root '{tile.name}' is not on layer 'Tiles'.");
                }

                if (tile.GetComponent<BoxCollider>() == null)
                {
                    errors.Add($"Tile root '{tile.name}' has no BoxCollider.");
                }

                if (tile.IsHome)
                {
                    homeCount++;
                    HomeGoal goal = tile.GetComponentInChildren<HomeGoal>(true);
                    Collider trigger = goal != null ? goal.GetComponent<Collider>() : null;
                    if (goal == null || trigger == null || !trigger.isTrigger)
                    {
                        errors.Add($"Home tile '{tile.name}' needs HomeGoal on a trigger Collider child.");
                    }

                    if (tile.IsRotatable)
                    {
                        errors.Add($"Home tile '{tile.name}' must not be rotatable.");
                    }
                }
            }

            if (homeCount != 1)
            {
                errors.Add($"Expected exactly one Home tile in the current map, found {homeCount}.");
            }

            if (!coordinates.Contains(new Vector2Int(0, 0)) ||
                !coordinates.Contains(new Vector2Int(3, 3)))
            {
                errors.Add("Grid coordinates do not use lower-left (0,0) through upper-right (3,3).");
            }
        }

        private static void ValidateNormalizedPrefab(
            string path,
            RoadType expectedType,
            List<string> errors)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                errors.Add($"Prefab '{path}' could not be loaded.");
                return;
            }

            RoadTile tile = prefab.GetComponent<RoadTile>();
            if (prefab.layer != LayerMask.NameToLayer(TilesLayerName) ||
                prefab.GetComponent<BoxCollider>() == null || tile == null || tile.Type != expectedType)
            {
                errors.Add($"Prefab '{path}' does not satisfy the RoadTile root contract.");
            }

            if (prefab.transform.localPosition != Vector3.zero ||
                prefab.transform.localScale != Vector3.one)
            {
                errors.Add($"Prefab '{path}' root must be centered with scale (1,1,1).");
            }

            if (FindDescendant(prefab.transform, "Base") == null ||
                FindDescendant(prefab.transform, "Road") == null)
            {
                errors.Add($"Prefab '{path}' must retain Base/Road visual children.");
            }
        }

        private static T GetOrAddComponent<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }

        private static void SetObjectArray<T>(SerializedProperty property, T[] values)
            where T : UnityEngine.Object
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static Transform FindDescendant(Transform root, string objectName)
        {
            foreach (Transform descendant in root.GetComponentsInChildren<Transform>(true))
            {
                if (descendant != root && descendant.name == objectName)
                {
                    return descendant;
                }
            }

            return null;
        }

        private static GameObject GetRequiredRoot(Scene scene, string objectName)
        {
            GameObject result = FindRoot(scene, objectName);
            if (result == null)
            {
                throw new InvalidOperationException(
                    $"Required existing root '{objectName}' was not found in {GameplayScenePath}.");
            }

            return result;
        }

        private static GameObject FindRoot(Scene scene, string objectName)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == objectName);
        }

        private static void Require(UnityEngine.Object value, string message, List<string> errors)
        {
            if (value == null)
            {
                errors.Add(message);
            }
        }
    }
}
#endif

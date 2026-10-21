using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;

namespace CarJam
{
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class LevelLoader : MonoBehaviour
    {
        private const float TileLocalY = 0.1f;
        private const float CarLocalY = 0.3f;

        private static readonly string[] RootFields =
        {
            "level", "size", "timer", "tutorial", "boosters", "map"
        };

        private static readonly string[] BoosterFields =
        {
            "bigRoad", "trafficLight", "showLine"
        };

        private static readonly string[] RequiredCellFields =
        {
            "t", "r", "o", "props"
        };

        private static readonly string[] CellFields =
        {
            "t", "r", "o", "d", "props"
        };

        [Header("Level Data")]
        [SerializeField] private List<TextAsset> levels = new List<TextAsset>();
        [SerializeField, Min(0)] private int currentLevelIndex;

        [Header("Systems")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameManager gameManager;

        [Header("Roots")]
        [SerializeField] private Transform gridRoot;
        [SerializeField] private Transform carsRoot;
        [SerializeField] private Transform spawnsRoot;
        [SerializeField] private Transform runtimeObjectsRoot;

        [Header("Road Prefabs")]
        [SerializeField] private GameObject tileIPrefab;
        [SerializeField] private GameObject tileLPrefab;
        [SerializeField] private GameObject tileTPrefab;
        [SerializeField] private GameObject tileCrossPrefab;
        [SerializeField] private GameObject tileHomeIPrefab;
        [SerializeField] private GameObject tileHomeLPrefab;
        [SerializeField] private GameObject tileHomeTPrefab;
        [SerializeField] private GameObject tileHomeCrossPrefab;

        [Header("Rock Road Prefabs")]
        [SerializeField] private GameObject tileRockIPrefab;
        [SerializeField] private GameObject tileRockLPrefab;
        [SerializeField] private GameObject tileRockTPrefab;
        [SerializeField] private GameObject tileRockCrossPrefab;

        [Header("Vehicles")]
        [SerializeField] private GameObject carPrefab;

        [Header("Progression UI")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private TMP_Text progressionButtonLabel;

        public LevelData LoadedLevel { get; private set; }
        public int CurrentLevelIndex => currentLevelIndex;
        public bool HasNextLevel =>
            levels != null &&
            currentLevelIndex >= 0 &&
            currentLevelIndex + 1 < levels.Count &&
            levels[currentLevelIndex + 1] != null;

        private void Awake()
        {
            if (gameManager != null)
            {
                gameManager.StateChanged += HandleGameStateChanged;
            }

            SetProgressionUIVisible(false);

            if (!TryLoadLevelAtIndex(currentLevelIndex))
            {
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (gameManager != null)
            {
                gameManager.StateChanged -= HandleGameStateChanged;
            }
        }

        public void LoadNextLevel()
        {
            if (gameManager == null || gameManager.State != GameState.Won || !HasNextLevel)
            {
                return;
            }

            int nextLevelIndex = currentLevelIndex + 1;
            gameManager.PrepareForRuntimeLevelTransition();
            SetProgressionUIVisible(false);

            if (!TryLoadLevelAtIndex(nextLevelIndex))
            {
                enabled = false;
                return;
            }

            currentLevelIndex = nextLevelIndex;
        }

        public void HandleProgressionButton()
        {
            if (gameManager == null || gameManager.State != GameState.Won)
            {
                return;
            }

            if (HasNextLevel)
            {
                LoadNextLevel();
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        public void ClearLoadedLevel()
        {
            HashSet<Transform> clearedRoots = new HashSet<Transform>();
            ClearChildren(gridRoot, clearedRoots);
            ClearChildren(carsRoot, clearedRoots);
            ClearChildren(spawnsRoot, clearedRoots);
            ClearChildren(runtimeObjectsRoot, clearedRoots);
            LoadedLevel = null;
        }

        private bool TryLoadLevelAtIndex(int levelIndex)
        {
            if (levels == null || levelIndex < 0 || levelIndex >= levels.Count)
            {
                return Fail($"Level index {levelIndex} is outside the configured level list.");
            }

            TextAsset levelJson = levels[levelIndex];
            if (levelJson == null)
            {
                return Fail($"Level JSON reference at index {levelIndex} is missing.");
            }

            if (!TryDeserializeLevel(levelJson, out LevelData data))
            {
                return false;
            }

            if (!ValidateData(data) || !ValidateReferencesAndPrefabs(data.level))
            {
                return false;
            }

            return SpawnAndInitialize(data);
        }

        private bool TryDeserializeLevel(TextAsset levelJson, out LevelData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(levelJson.text))
            {
                return Fail($"Level JSON '{levelJson.name}' is empty.");
            }

            JObject root;
            try
            {
                JToken token = JToken.Parse(
                    levelJson.text,
                    new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
                        CommentHandling = CommentHandling.Ignore
                    });

                root = token as JObject;
                if (root == null)
                {
                    return Fail("The JSON root must be an object.");
                }
            }
            catch (JsonException exception)
            {
                return Fail($"JSON parsing failed: {exception.Message}");
            }

            int? levelHint = TryReadInt(root["level"], out int parsedLevel)
                ? parsedLevel
                : (int?)null;
            int? sizeHint = TryReadInt(root["size"], out int parsedSize) && parsedSize > 0
                ? parsedSize
                : (int?)null;

            if (!ValidateRawJsonShape(root, levelHint, sizeHint))
            {
                return false;
            }

            try
            {
                JsonSerializer serializer = JsonSerializer.Create(
                    new JsonSerializerSettings
                    {
                        MissingMemberHandling = MissingMemberHandling.Error,
                        NullValueHandling = NullValueHandling.Include
                    });

                data = root.ToObject<LevelData>(serializer);
            }
            catch (JsonException exception)
            {
                return Fail(
                    $"JSON deserialization failed: {exception.Message}",
                    levelHint);
            }
            catch (Exception exception)
            {
                return Fail(
                    $"Level data conversion failed: {exception.Message}",
                    levelHint);
            }

            if (data == null)
            {
                return Fail("JSON deserialized to a null level.", levelHint);
            }

            return true;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Won)
            {
                if (progressionButtonLabel != null)
                {
                    progressionButtonLabel.text = HasNextLevel ? "Next" : "Close";
                }

                SetProgressionUIVisible(true);
                return;
            }

            SetProgressionUIVisible(false);
        }

        private void SetProgressionUIVisible(bool visible)
        {
            if (winPanel != null)
            {
                winPanel.SetActive(visible);
            }
        }

        private bool ValidateRawJsonShape(
            JObject root,
            int? levelHint,
            int? sizeHint)
        {
            if (!HasExactlyFields(root, RootFields, RootFields, out string rootError))
            {
                return Fail(rootError, levelHint);
            }

            if (!HasType(root["level"], JTokenType.Integer))
            {
                return Fail("Field 'level' must be an integer.", levelHint);
            }

            if (!HasType(root["size"], JTokenType.Integer))
            {
                return Fail("Field 'size' must be an integer.", levelHint);
            }

            JToken timerToken = root["timer"];
            if (timerToken == null ||
                (timerToken.Type != JTokenType.Integer && timerToken.Type != JTokenType.Float))
            {
                return Fail("Field 'timer' must be a number.", levelHint);
            }

            if (!HasType(root["tutorial"], JTokenType.Boolean))
            {
                return Fail("Field 'tutorial' must be a boolean.", levelHint);
            }

            JObject boosters = root["boosters"] as JObject;
            if (boosters == null)
            {
                return Fail("Field 'boosters' must be an object.", levelHint);
            }

            if (!HasExactlyFields(
                    boosters,
                    BoosterFields,
                    BoosterFields,
                    out string boosterError))
            {
                return Fail($"Boosters: {boosterError}", levelHint);
            }

            for (int i = 0; i < BoosterFields.Length; i++)
            {
                string field = BoosterFields[i];
                if (!HasType(boosters[field], JTokenType.Integer))
                {
                    return Fail($"Booster field '{field}' must be an integer.", levelHint);
                }
            }

            JArray map = root["map"] as JArray;
            if (map == null)
            {
                return Fail("Field 'map' must be an array.", levelHint);
            }

            for (int index = 0; index < map.Count; index++)
            {
                Vector2Int? coordinate = sizeHint.HasValue
                    ? IndexToCoordinate(index, sizeHint.Value)
                    : (Vector2Int?)null;
                JObject cell = map[index] as JObject;
                if (cell == null)
                {
                    return Fail(
                        "Cell must be an object.",
                        levelHint,
                        index,
                        coordinate);
                }

                if (!HasExactlyFields(
                        cell,
                        RequiredCellFields,
                        CellFields,
                        out string cellError))
                {
                    return Fail(cellError, levelHint, index, coordinate);
                }

                if (!HasType(cell["t"], JTokenType.String))
                {
                    return Fail(
                        "Field 't' must be a string.",
                        levelHint,
                        index,
                        coordinate);
                }

                if (!HasType(cell["r"], JTokenType.Integer))
                {
                    return Fail(
                        "Field 'r' must be an integer.",
                        levelHint,
                        index,
                        coordinate);
                }

                JToken objectToken = cell["o"];
                if (objectToken == null ||
                    (objectToken.Type != JTokenType.Null &&
                     objectToken.Type != JTokenType.String))
                {
                    return Fail(
                        "Field 'o' must be a string or null.",
                        levelHint,
                        index,
                        coordinate);
                }

                JProperty directionProperty = cell.Property("d");
                if (directionProperty != null &&
                    directionProperty.Value.Type != JTokenType.Integer)
                {
                    return Fail(
                        "Optional field 'd' must be an integer when present.",
                        levelHint,
                        index,
                        coordinate);
                }

                if (!HasType(cell["props"], JTokenType.Object))
                {
                    return Fail(
                        "Field 'props' must be an object.",
                        levelHint,
                        index,
                        coordinate);
                }
            }

            return true;
        }

        private bool ValidateData(LevelData data)
        {
            if (data.level < 1)
            {
                return Fail("Field 'level' must be at least 1.", data.level);
            }

            if (data.size <= 0)
            {
                return Fail("Field 'size' must be greater than 0.", data.level);
            }

            if (data.timer <= 0f || float.IsNaN(data.timer) || float.IsInfinity(data.timer))
            {
                return Fail("Field 'timer' must be a finite number greater than 0.", data.level);
            }

            if (data.boosters == null)
            {
                return Fail("Field 'boosters' is required.", data.level);
            }

            if (data.map == null)
            {
                return Fail("Field 'map' is required.", data.level);
            }

            long expectedCellCount = (long)data.size * data.size;
            if (expectedCellCount > int.MaxValue || data.map.Count != expectedCellCount)
            {
                return Fail(
                    $"Map must contain exactly size * size cells " +
                    $"({expectedCellCount}); found {data.map.Count}.",
                    data.level);
            }

            int homeCount = 0;
            int vehicleCount = 0;
            for (int index = 0; index < data.map.Count; index++)
            {
                CellData cell = data.map[index];
                Vector2Int coordinate = IndexToCoordinate(index, data.size);
                if (cell == null)
                {
                    return Fail("Cell is null.", data.level, index, coordinate);
                }

                if (cell.t != "I" && cell.t != "L" && cell.t != "T" && cell.t != "+")
                {
                    return Fail(
                        $"Unsupported road type '{cell.t ?? "null"}'. " +
                        "Supported values are I, L, T, and +.",
                        data.level,
                        index,
                        coordinate);
                }

                if (cell.r < 0 || cell.r > 3)
                {
                    return Fail(
                        $"Road rotation 'r' must be between 0 and 3; found {cell.r}.",
                        data.level,
                        index,
                        coordinate);
                }

                if (cell.props == null)
                {
                    return Fail(
                        "Field 'props' is required and must be an object.",
                        data.level,
                        index,
                        coordinate);
                }

                if (cell.d.HasValue && (cell.d.Value < 0 || cell.d.Value > 3))
                {
                    return Fail(
                        $"Object orientation 'd' must be between 0 and 3; found {cell.d.Value}.",
                        data.level,
                        index,
                        coordinate);
                }

                if (cell.o != "vehicle" && cell.d.HasValue)
                {
                    return Fail(
                        "Field 'd' is only supported for a vehicle cell in this loader.",
                        data.level,
                        index,
                        coordinate);
                }

                switch (cell.o)
                {
                    case null:
                        break;

                    case "home":
                        homeCount++;
                        break;

                    case "rock":
                        break;

                    case "vehicle":
                        if (!cell.d.HasValue)
                        {
                            return Fail(
                                "A vehicle cell requires orientation field 'd'.",
                                data.level,
                                index,
                                coordinate);
                        }

                        vehicleCount++;
                        break;

                    default:
                        return Fail(
                            $"Object '{cell.o}' is not implemented by this loader. " +
                            "Supported values are null, home, rock, and vehicle.",
                            data.level,
                            index,
                            coordinate);
                }
            }

            if (homeCount == 0)
            {
                return Fail(
                    "The current gameplay core requires at least one home cell.",
                    data.level);
            }

            if (vehicleCount == 0)
            {
                return Fail(
                    "The current gameplay core requires at least one vehicle cell.",
                    data.level);
            }

            return true;
        }

        private bool ValidateReferencesAndPrefabs(int level)
        {
            if (gridManager == null || gameManager == null)
            {
                return Fail(
                    "Grid Manager and Game Manager references are required.",
                    level);
            }

            if (gridRoot == null || carsRoot == null || spawnsRoot == null ||
                runtimeObjectsRoot == null)
            {
                return Fail(
                    "Grid, Cars, Spawns, and Runtime Objects roots are all required.",
                    level);
            }

            Transform[] roots = { gridRoot, carsRoot, spawnsRoot, runtimeObjectsRoot };
            for (int first = 0; first < roots.Length; first++)
            {
                for (int second = first + 1; second < roots.Length; second++)
                {
                    if (roots[first] == roots[second] ||
                        roots[first].IsChildOf(roots[second]) ||
                        roots[second].IsChildOf(roots[first]))
                    {
                        return Fail(
                            "Grid, Cars, Spawns, and Runtime Objects roots must be " +
                            "separate and must not be nested inside one another.",
                            level);
                    }
                }
            }

            if (gridManager.GridRoot != gridRoot)
            {
                return Fail(
                    "Grid Manager's Grid Root does not match LevelLoader's Grid Root.",
                    level);
            }

            if (gameManager.GridManager != gridManager)
            {
                return Fail(
                    "Game Manager's Grid Manager reference does not match LevelLoader.",
                    level);
            }

            int tilesLayer = LayerMask.NameToLayer("Tiles");
            int carLayer = LayerMask.NameToLayer("Car");
            if (tilesLayer < 0)
            {
                return Fail("Required layer 'Tiles' does not exist.", level);
            }

            if (carLayer < 0)
            {
                return Fail("Required layer 'Car' does not exist.", level);
            }

            if (!ValidateRoadPrefab(
                    tileIPrefab, "Tile I", RoadType.I, false, tilesLayer, level) ||
                !ValidateRoadPrefab(
                    tileLPrefab, "Tile L", RoadType.L, false, tilesLayer, level) ||
                !ValidateRoadPrefab(
                    tileTPrefab, "Tile T", RoadType.T, false, tilesLayer, level) ||
                !ValidateRoadPrefab(
                    tileCrossPrefab, "Tile Cross", RoadType.Cross, false, tilesLayer, level) ||
                !ValidateRoadPrefab(
                    tileHomeIPrefab, "Tile Home I", RoadType.I, true, tilesLayer, level) ||
                !ValidateRoadPrefab(
                    tileHomeLPrefab, "Tile Home L", RoadType.L, true, tilesLayer, level) ||
                !ValidateRoadPrefab(
                    tileHomeTPrefab, "Tile Home T", RoadType.T, true, tilesLayer, level) ||
                !ValidateRoadPrefab(
                    tileHomeCrossPrefab,
                    "Tile Home Cross",
                    RoadType.Cross,
                    true,
                    tilesLayer,
                    level) ||
                !ValidateRockPrefab(
                    tileRockIPrefab, "Tile Rock I", RoadType.I, tilesLayer, level) ||
                !ValidateRockPrefab(
                    tileRockLPrefab, "Tile Rock L", RoadType.L, tilesLayer, level) ||
                !ValidateRockPrefab(
                    tileRockTPrefab, "Tile Rock T", RoadType.T, tilesLayer, level) ||
                !ValidateRockPrefab(
                    tileRockCrossPrefab,
                    "Tile Rock Cross",
                    RoadType.Cross,
                    tilesLayer,
                    level))
            {
                return false;
            }

            return ValidateCarPrefab(carLayer, level);
        }

        private bool ValidateRoadPrefab(
            GameObject prefab,
            string label,
            RoadType expectedType,
            bool expectHome,
            int tilesLayer,
            int level)
        {
            if (prefab == null)
            {
                return Fail($"{label} prefab reference is missing.", level);
            }

            if (!prefab.activeSelf)
            {
                return Fail($"{label} prefab root must be active.", level);
            }

            if (prefab.layer != tilesLayer)
            {
                return Fail($"{label} prefab root must use layer 'Tiles'.", level);
            }

            RoadTile roadTile = prefab.GetComponent<RoadTile>();
            if (roadTile == null)
            {
                return Fail($"{label} prefab root requires a RoadTile component.", level);
            }

            if (roadTile.Type != expectedType)
            {
                return Fail(
                    $"{label} prefab RoadTile type must be {expectedType}; " +
                    $"found {roadTile.Type}.",
                    level);
            }

            BoxCollider rootCollider = prefab.GetComponent<BoxCollider>();
            if (rootCollider == null || !rootCollider.enabled || rootCollider.isTrigger)
            {
                return Fail(
                    $"{label} prefab root requires an enabled, non-trigger BoxCollider.",
                    level);
            }

            HomeGoal goal = prefab.GetComponentInChildren<HomeGoal>(true);
            if (!expectHome && goal != null)
            {
                return Fail($"{label} prefab must not contain a HomeGoal.", level);
            }

            if (!expectHome)
            {
                return true;
            }

            if (goal == null || goal.Tile != roadTile)
            {
                return Fail(
                    $"{label} prefab requires a child HomeGoal referencing its root RoadTile.",
                    level);
            }

            Collider goalCollider = goal.GetComponent<Collider>();
            if (goalCollider == null || !goalCollider.enabled || !goalCollider.isTrigger)
            {
                return Fail(
                    $"{label} prefab HomeGoal requires an enabled trigger Collider.",
                    level);
            }

            return true;
        }

        private bool ValidateRockPrefab(
            GameObject prefab,
            string label,
            RoadType expectedType,
            int tilesLayer,
            int level)
        {
            if (!ValidateRoadPrefab(
                    prefab,
                    label,
                    expectedType,
                    false,
                    tilesLayer,
                    level))
            {
                return false;
            }

            RoadTile roadTile = prefab.GetComponent<RoadTile>();
            RockObstacle[] rocks = prefab.GetComponentsInChildren<RockObstacle>(true);
            if (rocks.Length != 1 || rocks[0].Tile != roadTile)
            {
                return Fail(
                    $"{label} prefab requires exactly one child RockObstacle " +
                    "referencing its root RoadTile.",
                    level);
            }

            Collider rockCollider = rocks[0].GetComponent<Collider>();
            if (rockCollider == null || !rockCollider.enabled || !rockCollider.isTrigger)
            {
                return Fail(
                    $"{label} prefab RockObstacle requires an enabled trigger Collider.",
                    level);
            }

            return true;
        }

        private bool ValidateCarPrefab(int carLayer, int level)
        {
            if (carPrefab == null)
            {
                return Fail("Car prefab reference is missing.", level);
            }

            if (!carPrefab.activeSelf)
            {
                return Fail("Car prefab root must be active.", level);
            }

            if (carPrefab.layer != carLayer)
            {
                return Fail("Car prefab root must use layer 'Car'.", level);
            }

            if (carPrefab.GetComponent<CarController>() == null)
            {
                return Fail("Car prefab root requires a CarController component.", level);
            }

            BoxCollider collider = carPrefab.GetComponent<BoxCollider>();
            Rigidbody body = carPrefab.GetComponent<Rigidbody>();
            if (collider == null || !collider.enabled || collider.isTrigger)
            {
                return Fail(
                    "Car prefab root requires an enabled, non-trigger BoxCollider.",
                    level);
            }

            if (body == null || !body.isKinematic || body.useGravity)
            {
                return Fail(
                    "Car prefab root requires a kinematic Rigidbody with gravity disabled.",
                    level);
            }

            return true;
        }

        private bool SpawnAndInitialize(LevelData data)
        {
            ClearLoadedLevel();

            RoadTile[] spawnedTiles = new RoadTile[data.map.Count];
            List<RuntimeVehicle> runtimeVehicles = new List<RuntimeVehicle>();
            List<CarController> runtimeCars = new List<CarController>();
            int currentIndex = -1;
            Vector2Int? currentCoordinate = null;
            float centerOffset = (data.size - 1) * 0.5f;
            float cellSize = gridManager.CellSize;

            try
            {
                for (int index = 0; index < data.map.Count; index++)
                {
                    currentIndex = index;
                    Vector2Int coordinate = IndexToCoordinate(index, data.size);
                    currentCoordinate = coordinate;
                    CellData cell = data.map[index];
                    GameObject prefab = GetTilePrefab(cell);
                    GameObject tileObject = Instantiate(prefab, gridRoot, false);
                    if (tileObject == null)
                    {
                        return FailAfterSpawn(
                            "Tile instantiation returned null.",
                            data.level,
                            index,
                            coordinate);
                    }

                    tileObject.name = $"{prefab.name}_{coordinate.x}_{coordinate.y}";
                    tileObject.transform.localPosition = new Vector3(
                        (coordinate.x - centerOffset) * cellSize,
                        TileLocalY,
                        (coordinate.y - centerOffset) * cellSize);
                    tileObject.transform.localRotation = Quaternion.Euler(
                        0f,
                        cell.r * 90f,
                        0f);

                    RoadTile tile = tileObject.GetComponent<RoadTile>();
                    if (tile == null)
                    {
                        return FailAfterSpawn(
                            "Spawned tile is missing its validated RoadTile component.",
                            data.level,
                            index,
                            coordinate);
                    }

                    spawnedTiles[index] = tile;
                }

                int vehicleIndex = 0;
                for (int index = 0; index < data.map.Count; index++)
                {
                    CellData cell = data.map[index];
                    if (cell.o != "vehicle")
                    {
                        continue;
                    }

                    currentIndex = index;
                    Vector2Int coordinate = IndexToCoordinate(index, data.size);
                    currentCoordinate = coordinate;
                    RoadTile startTile = spawnedTiles[index];
                    Vector3 carLocalPosition = startTile.transform.localPosition;
                    carLocalPosition.y = CarLocalY;
                    Quaternion carLocalRotation = startTile.transform.localRotation *
                        Quaternion.Euler(0f, cell.d.Value * 90f, 0f);

                    GameObject carObject = Instantiate(carPrefab, carsRoot, false);
                    carObject.name = $"Car_{vehicleIndex}";
                    carObject.transform.localPosition = carLocalPosition;
                    carObject.transform.localRotation = carLocalRotation;

                    GameObject spawnObject = new GameObject($"CarSpawn_{vehicleIndex}");
                    spawnObject.transform.SetParent(spawnsRoot, false);
                    spawnObject.transform.localPosition = carLocalPosition;
                    spawnObject.transform.localRotation = carLocalRotation;

                    CarController car = carObject.GetComponent<CarController>();
                    runtimeVehicles.Add(
                        new RuntimeVehicle(car, spawnObject.transform));
                    runtimeCars.Add(car);
                    vehicleIndex++;
                }

                currentIndex = -1;
                currentCoordinate = null;
                if (!gridManager.RebuildGrid())
                {
                    return FailAfterSpawn(
                        "Grid Manager failed to rebuild the spawned level.",
                        data.level);
                }

                for (int i = 0; i < runtimeVehicles.Count; i++)
                {
                    RuntimeVehicle vehicle = runtimeVehicles[i];
                    if (!vehicle.Car.ConfigureRuntime(
                            vehicle.Spawn,
                            gridManager,
                            gameManager))
                    {
                        return FailAfterSpawn(
                            $"Runtime configuration failed for car index {i}.",
                            data.level);
                    }
                }

                if (!gameManager.ConfigureRuntimeLevel(runtimeCars, data.timer))
                {
                    return FailAfterSpawn(
                        "Game Manager rejected runtime cars or level timer.",
                        data.level);
                }

                if (!gameManager.InitializeRuntimeLevel())
                {
                    return FailAfterSpawn(
                        "Gameplay core initialization failed for the prebuilt grid.",
                        data.level);
                }
            }
            catch (Exception exception)
            {
                return FailAfterSpawn(
                    $"Runtime spawning failed: {exception.Message}",
                    data.level,
                    currentIndex >= 0 ? currentIndex : (int?)null,
                    currentCoordinate);
            }

            LoadedLevel = data;
            Debug.Log(
                $"[CarJam][LevelLoader] Loaded level {data.level}: " +
                $"{spawnedTiles.Length} tiles, {runtimeCars.Count} cars, " +
                $"timer {data.timer:0.###} seconds.",
                this);
            return true;
        }

        private GameObject GetTilePrefab(CellData cell)
        {
            if (cell.o == "home")
            {
                switch (cell.t)
                {
                    case "I":
                        return tileHomeIPrefab;
                    case "L":
                        return tileHomeLPrefab;
                    case "T":
                        return tileHomeTPrefab;
                    case "+":
                        return tileHomeCrossPrefab;
                    default:
                        throw new InvalidOperationException(
                            $"Home road type '{cell.t}' passed validation without a prefab mapping.");
                }
            }

            if (cell.o == "rock")
            {
                switch (cell.t)
                {
                    case "I":
                        return tileRockIPrefab;
                    case "L":
                        return tileRockLPrefab;
                    case "T":
                        return tileRockTPrefab;
                    case "+":
                        return tileRockCrossPrefab;
                    default:
                        throw new InvalidOperationException(
                            $"Rock road type '{cell.t}' passed validation without a prefab mapping.");
                }
            }

            switch (cell.t)
            {
                case "I":
                    return tileIPrefab;
                case "L":
                    return tileLPrefab;
                case "T":
                    return tileTPrefab;
                case "+":
                    return tileCrossPrefab;
                default:
                    throw new InvalidOperationException(
                        $"Road type '{cell.t}' passed validation without a prefab mapping.");
            }
        }

        private bool FailAfterSpawn(
            string reason,
            int? level = null,
            int? index = null,
            Vector2Int? coordinate = null)
        {
            ClearLoadedLevel();
            return Fail(reason, level, index, coordinate);
        }

        private bool Fail(
            string reason,
            int? level = null,
            int? index = null,
            Vector2Int? coordinate = null)
        {
            string context = $"Level {(level.HasValue ? level.Value.ToString() : "unknown")}";
            if (index.HasValue)
            {
                context += $", index {index.Value}";
            }

            if (coordinate.HasValue)
            {
                context += $", coordinate ({coordinate.Value.x},{coordinate.Value.y})";
            }

            Debug.LogError($"[CarJam][LevelLoader] {context}: {reason}", this);
            return false;
        }

        private static Vector2Int IndexToCoordinate(int index, int size)
        {
            int x = index % size;
            int jsonRow = index / size;
            int gridY = size - 1 - jsonRow;
            return new Vector2Int(x, gridY);
        }

        private static bool HasExactlyFields(
            JObject value,
            IReadOnlyList<string> requiredFields,
            IReadOnlyList<string> allowedFields,
            out string error)
        {
            for (int i = 0; i < requiredFields.Count; i++)
            {
                if (value.Property(requiredFields[i]) == null)
                {
                    error = $"Required field '{requiredFields[i]}' is missing.";
                    return false;
                }
            }

            foreach (JProperty property in value.Properties())
            {
                bool allowed = false;
                for (int i = 0; i < allowedFields.Count; i++)
                {
                    if (property.Name == allowedFields[i])
                    {
                        allowed = true;
                        break;
                    }
                }

                if (!allowed)
                {
                    error = $"Unknown field '{property.Name}' is not part of schema v1.";
                    return false;
                }
            }

            error = null;
            return true;
        }

        private static bool HasType(JToken value, JTokenType expectedType)
        {
            return value != null && value.Type == expectedType;
        }

        private static bool TryReadInt(JToken value, out int result)
        {
            result = 0;
            if (!HasType(value, JTokenType.Integer))
            {
                return false;
            }

            try
            {
                result = value.ToObject<int>();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void ClearChildren(
            Transform root,
            HashSet<Transform> clearedRoots)
        {
            if (root == null || !clearedRoots.Add(root))
            {
                return;
            }

            for (int index = root.childCount - 1; index >= 0; index--)
            {
                Transform child = root.GetChild(index);
                child.SetParent(null, true);
                child.gameObject.SetActive(false);

                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        private readonly struct RuntimeVehicle
        {
            public RuntimeVehicle(CarController car, Transform spawn)
            {
                Car = car;
                Spawn = spawn;
            }

            public CarController Car { get; }
            public Transform Spawn { get; }
        }
    }
}

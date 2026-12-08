using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CarJam
{
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class LevelLoader : MonoBehaviour
    {
        private const float TileLocalY = 0.1f;
        private const float CarLocalY = 0.3f;

        private static readonly string[] CurrentRootFields =
        {
            "level", "diff", "time", "map"
        };

        private static readonly string[] RequiredLegacyRootFields =
        {
            "level", "size", "timer", "map"
        };

        private static readonly string[] LegacyRootFields =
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
        [SerializeField] private LevelCatalog levelCatalog;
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
        [SerializeField] private GameObject portalPrefab;
        [SerializeField] private GameObject lockedRoadPrefab;
        [SerializeField] private GameObject roadButtonPrefab;
        [SerializeField] private GameObject doorPrefab;
        [SerializeField] private GameObject carPrefab;

        [Header("Progression UI")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private WinRewardPresenter winReward;
        private string rewardReceipt;
        private bool rewardGranted;
        public bool CanContinueWin => gameManager != null && gameManager.State == GameState.Won && !sceneLoadRequested && !levelTransitionInProgress;
        [SerializeField] private TMP_Text progressionButtonLabel;

        [Header("Scene Flow")]
        [SerializeField] private string homeSceneName = "HomeScreen";

        private bool sceneLoadRequested;
        private bool levelTransitionInProgress;

        public LevelData LoadedLevel { get; private set; }
        public Transform CrossRoadVisualTemplate => tileCrossPrefab != null ? tileCrossPrefab.transform.Find("TileVisuals") : null;
        public int CurrentLevelIndex => currentLevelIndex;
        public int AvailableLevelCount => ConfiguredLevelCount;
        public bool HasNextLevel =>
            currentLevelIndex >= 0 &&
            currentLevelIndex + 1 < ConfiguredLevelCount &&
            GetConfiguredLevel(currentLevelIndex + 1) != null;

        private int ConfiguredLevelCount =>
            levelCatalog != null
                ? levelCatalog.Count
                : levels != null
                    ? levels.Count
                    : 0;

        private void Awake()
        {
            if (gameManager != null)
            {
                gameManager.StateChanged += HandleGameStateChanged;
            }

            SetProgressionUIVisible(false);

            currentLevelIndex = LevelProgress.ResolveGameplayLevelIndex(
                currentLevelIndex,
                ConfiguredLevelCount);

            if (!TryLoadLevelAtIndex(currentLevelIndex))
            {
                enabled = false;
                return;
            }

            LevelProgress.SetActiveGameplayLevel(currentLevelIndex, ConfiguredLevelCount);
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
            if (sceneLoadRequested || levelTransitionInProgress || gameManager == null ||
                gameManager.State != GameState.Won || !HasNextLevel || !LivesInventory.CanPlay)
            {
                return;
            }

            ReloadRuntimeLevel(currentLevelIndex + 1);
        }

        public void RetryCurrentLevel()
        {
            if (!enabled || sceneLoadRequested || levelTransitionInProgress || gameManager == null ||
                gameManager.State != GameState.Lost || !LivesInventory.CanPlay)
            {
                return;
            }

            FMODAudioManager.Instance?.PlayClick();
            ReloadRuntimeLevel(currentLevelIndex);
        }

        public void RestartCurrentLevelFromSettings()
        {
            if (!enabled || sceneLoadRequested || levelTransitionInProgress || gameManager == null ||
                currentLevelIndex < 0 || currentLevelIndex >= ConfiguredLevelCount ||
                GetConfiguredLevel(currentLevelIndex) == null || !LivesInventory.CanPlay)
            {
                return;
            }

            GameState state = gameManager.State;
            if (state != GameState.Planning && state != GameState.Running &&
                state != GameState.Resetting && state != GameState.Lost)
            {
                return;
            }

            ReloadRuntimeLevel(currentLevelIndex);
        }

        public bool CheatLoadLevel(int number)
        {
            if (!CheatMenuController.IsUnlocked || !LivesInventory.CanPlay || !enabled || sceneLoadRequested || levelTransitionInProgress ||
                number < 1 || number > ConfiguredLevelCount || GetConfiguredLevel(number - 1) == null) return false;
            ReloadRuntimeLevel(number - 1);
            return enabled && currentLevelIndex == number - 1;
        }

        private void ReloadRuntimeLevel(int levelIndex)
        {
            levelTransitionInProgress = true;
            try
            {
                gameManager.PrepareForRuntimeLevelTransition();
                SetProgressionUIVisible(false);

                if (!TryLoadLevelAtIndex(levelIndex))
                {
                    enabled = false;
                    return;
                }

                currentLevelIndex = levelIndex;
                LevelProgress.SetActiveGameplayLevel(currentLevelIndex, ConfiguredLevelCount);
            }
            finally
            {
                levelTransitionInProgress = false;
            }
        }

        public void HandleProgressionButton()
        {
            if (gameManager == null || gameManager.State != GameState.Won)
            {
                return;
            }

            if (winReward != null) { winReward.Continue(); return; }
            FMODAudioManager.Instance?.PlayClick();
            CompleteWinProgression();
        }

        public void CompleteWinProgression()
        {
            if (!CanContinueWin) return;
            if (CurrentLevelIndex < 9 && HasNextLevel)
            {
                LoadNextLevel();
                return;
            }
            ReturnToHome();
        }

        public void ReturnToHome()
        {
            if (sceneLoadRequested)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(homeSceneName) ||
                !Application.CanStreamedLevelBeLoaded(homeSceneName))
            {
                Debug.LogError(
                    $"[CarJam][LevelLoader] Home scene '{homeSceneName}' is not available in Build Settings.",
                    this);
                return;
            }

            sceneLoadRequested = true;
            Time.timeScale = 1f;
            LevelProgress.EndGameplaySession();
            SceneManager.LoadScene(homeSceneName, LoadSceneMode.Single);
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
            rewardReceipt = Guid.NewGuid().ToString("N");
            rewardGranted = false;
            if (levelIndex < 0 || levelIndex >= ConfiguredLevelCount)
            {
                return Fail($"Level index {levelIndex} is outside the configured level list.");
            }

            TextAsset levelJson = GetConfiguredLevel(levelIndex);
            if (levelJson == null)
            {
                return Fail($"Level JSON reference at index {levelIndex} is missing.");
            }

            if (!TryDeserializeLevel(levelJson, out LevelData data))
            {
                return false;
            }

            if (!ValidateReferencesAndPrefabs(data.level))
            {
                return false;
            }

            return SpawnAndInitialize(data);
        }

        private TextAsset GetConfiguredLevel(int levelIndex)
        {
            if (levelCatalog != null)
            {
                return levelCatalog.GetLevel(levelIndex);
            }

            if (levels == null || levelIndex < 0 || levelIndex >= levels.Count)
            {
                return null;
            }

            return levels[levelIndex];
        }

        private bool TryDeserializeLevel(TextAsset levelJson, out LevelData data)
        {
            if (TryParseLevelJson(levelJson.text, out data, out string error))
            {
                return true;
            }

            Debug.LogError($"[CarJam][LevelLoader] '{levelJson.name}': {error}", this);
            return false;
        }

        public static bool TryParseLevelJson(string json, out LevelData data, out string error)
        {
            data = null;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return Invalid(out error, "Level JSON is empty.");
            }

            JObject root;
            try
            {
                JToken token = JToken.Parse(
                    json,
                    new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
                        CommentHandling = CommentHandling.Ignore
                    });

                root = token as JObject;
                if (root == null)
                {
                    return Invalid(out error, "The JSON root must be an object.");
                }
            }
            catch (JsonException exception)
            {
                return Invalid(out error, $"JSON parsing failed: {exception.Message}");
            }

            int? levelHint = TryReadInt(root["level"], out int parsedLevel)
                ? parsedLevel
                : (int?)null;
            bool currentFormat = root.Property("diff") != null || root.Property("time") != null;

            if (!ValidateRawJsonShape(root, currentFormat, levelHint, out int size, out error))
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

                var level = new LevelData
                {
                    level = parsedLevel,
                    diff = currentFormat ? root.Value<string>("diff") : "normal",
                    size = size,
                    timer = root[currentFormat ? "time" : "timer"].ToObject<float>(serializer),
                    tutorial = !currentFormat && root.Property("tutorial") != null
                        ? root.Value<bool>("tutorial")
                        : parsedLevel == 1,
                    map = root["map"].ToObject<List<CellData>>(serializer)
                };

                if (!ValidateData(level, currentFormat, out error))
                {
                    return false;
                }

                data = level;
                return true;
            }
            catch (JsonException exception)
            {
                return Invalid(out error,
                    $"JSON deserialization failed: {exception.Message}",
                    levelHint);
            }
            catch (Exception exception)
            {
                return Invalid(out error,
                    $"Level data conversion failed: {exception.Message}",
                    levelHint);
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Won)
            {
                LevelProgress.RecordWin(
                    currentLevelIndex,
                    ConfiguredLevelCount,
                    HasNextLevel);

                if (!rewardGranted)
                {
                    int previousGold = GoldInventory.Count;
                    GoldInventory.GrantWin(rewardReceipt, LoadedLevel.diff);
                    rewardGranted = true;
                    if (winReward != null) winReward.Prepare(rewardReceipt, previousGold);
                }

                if (progressionButtonLabel != null)
                {
                    progressionButtonLabel.text = "Next";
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

        private static bool ValidateRawJsonShape(
            JObject root,
            bool currentFormat,
            int? levelHint,
            out int size,
            out string error)
        {
            size = 0;
            error = null;
            string[] requiredFields = currentFormat ? CurrentRootFields : RequiredLegacyRootFields;
            string[] allowedFields = currentFormat ? CurrentRootFields : LegacyRootFields;
            if (!HasExactlyFields(root, requiredFields, allowedFields, out string rootError))
            {
                return Invalid(out error, rootError, levelHint);
            }

            if (!levelHint.HasValue || levelHint.Value < 1)
            {
                return Invalid(out error, "Field 'level' must be a positive 32-bit integer.", levelHint);
            }

            string timerField = currentFormat ? "time" : "timer";
            JToken timerToken = root[timerField];
            if (timerToken.Type != JTokenType.Integer && timerToken.Type != JTokenType.Float)
            {
                return Invalid(out error, $"Field '{timerField}' must be a number.", levelHint);
            }

            JArray map = root["map"] as JArray;
            if (map == null)
            {
                return Invalid(out error, "Field 'map' must be an array.", levelHint);
            }

            if (currentFormat)
            {
                if (!HasType(root["diff"], JTokenType.String))
                {
                    return Invalid(out error, "Field 'diff' must be a string.", levelHint);
                }

                string difficulty = root.Value<string>("diff");
                if (difficulty != "normal" && difficulty != "hard" && difficulty != "very hard")
                {
                    return Invalid(out error, "Field 'diff' must be 'normal', 'hard', or 'very hard'.", levelHint);
                }

                size = (int)Math.Sqrt(map.Count);
                if (size == 0 || size * size != map.Count)
                {
                    return Invalid(out error, "Field 'map' must contain a non-empty square grid of cells.", levelHint);
                }
            }
            else
            {
                if (!TryReadInt(root["size"], out size) || size <= 0)
                {
                    return Invalid(out error, "Field 'size' must be a positive 32-bit integer.", levelHint);
                }

                if (root.Property("tutorial") != null && !HasType(root["tutorial"], JTokenType.Boolean))
                {
                    return Invalid(out error, "Field 'tutorial' must be a boolean.", levelHint);
                }

                if (root.Property("boosters") != null && !ValidateLegacyBoosters(root["boosters"], levelHint, out error))
                {
                    return false;
                }
            }

            for (int index = 0; index < map.Count; index++)
            {
                Vector2Int coordinate = IndexToCoordinate(index, size);
                JObject cell = map[index] as JObject;
                if (cell == null)
                {
                    return Invalid(out error,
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
                    return Invalid(out error, cellError, levelHint, index, coordinate);
                }

                if (!HasType(cell["t"], JTokenType.String))
                {
                    return Invalid(out error,
                        "Field 't' must be a string.",
                        levelHint,
                        index,
                        coordinate);
                }

                if (!HasType(cell["r"], JTokenType.Integer))
                {
                    return Invalid(out error,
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
                    return Invalid(out error,
                        "Field 'o' must be a string or null.",
                        levelHint,
                        index,
                        coordinate);
                }

                JProperty directionProperty = cell.Property("d");
                if (directionProperty != null &&
                    directionProperty.Value.Type != JTokenType.Integer)
                {
                    return Invalid(out error,
                        "Optional field 'd' must be an integer when present.",
                        levelHint,
                        index,
                        coordinate);
                }

                if (!HasType(cell["props"], JTokenType.Object))
                {
                    return Invalid(out error,
                        "Field 'props' must be an object.",
                        levelHint,
                        index,
                        coordinate);
                }
            }

            return true;
        }

        private static bool ValidateLegacyBoosters(JToken token, int? levelHint, out string error)
        {
            error = null;
            if (!(token is JObject boosters))
            {
                return Invalid(out error, "Field 'boosters' must be an object.", levelHint);
            }

            if (!HasExactlyFields(boosters, BoosterFields, BoosterFields, out string boosterError))
            {
                return Invalid(out error, $"Boosters: {boosterError}", levelHint);
            }

            foreach (string field in BoosterFields)
            {
                if (!TryReadInt(boosters[field], out _))
                {
                    return Invalid(out error, $"Booster field '{field}' must be a 32-bit integer.", levelHint);
                }
            }

            return true;
        }

        private static bool ValidateData(LevelData data, bool currentFormat, out string error)
        {
            error = null;
            if (data.timer <= 0f || float.IsNaN(data.timer) || float.IsInfinity(data.timer))
            {
                string field = currentFormat ? "time" : "timer";
                return Invalid(out error, $"Field '{field}' must be a finite number greater than 0.", data.level);
            }

            long expectedCellCount = (long)data.size * data.size;
            if (expectedCellCount > int.MaxValue || data.map.Count != expectedCellCount)
            {
                return Invalid(out error,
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
                    return Invalid(out error, "Cell is null.", data.level, index, coordinate);
                }

                if (cell.t != "I" && cell.t != "L" && cell.t != "T" && cell.t != "+")
                {
                    return Invalid(out error,
                        $"Unsupported road type '{cell.t ?? "null"}'. " +
                        "Supported values are I, L, T, and +.",
                        data.level,
                        index,
                        coordinate);
                }

                if (cell.r < 0 || cell.r > 3)
                {
                    return Invalid(out error,
                        $"Road rotation 'r' must be between 0 and 3; found {cell.r}.",
                        data.level,
                        index,
                        coordinate);
                }

                if (cell.props == null)
                {
                    return Invalid(out error,
                        "Field 'props' is required and must be an object.",
                        data.level,
                        index,
                        coordinate);
                }

                if (cell.props.TryGetValue("lock", out JToken lockToken) && lockToken.Type != JTokenType.Boolean)
                    return Invalid(out error, "props.lock must be a boolean.", data.level, index, coordinate);

                if (cell.props.TryGetValue("color", out JToken colorToken))
                {
                    if ((cell.o != "vehicle" && cell.o != "home") || !TryReadInt(colorToken, out int colorId) ||
                        colorId < (cell.o == "home" ? -1 : 0) || colorId >= CarVisualController.PaletteCount)
                        return Invalid(out error, "props.color must be a valid vehicle/home palette index; -1 is allowed only for a shared home.", data.level, index, coordinate);
                }

                if (cell.props.TryGetValue("leak", out JToken leakToken) &&
                    (cell.o != "vehicle" || leakToken.Type != JTokenType.Boolean))
                    return Invalid(out error, "props.leak must be a boolean on a vehicle cell.", data.level, index, coordinate);

                if (cell.props.TryGetValue("timer", out JToken bombToken) && bombToken.Type != JTokenType.Null &&
                    (cell.o != "vehicle" || !TryReadInt(bombToken, out int bombSteps) || bombSteps < 0))
                    return Invalid(out error, "vehicle props.timer must be a non-negative integer step budget or null.", data.level, index, coordinate);

                if (cell.d.HasValue && (cell.d.Value < 0 || cell.d.Value > 3))
                {
                    return Invalid(out error,
                        $"Object orientation 'd' must be between 0 and 3; found {cell.d.Value}.",
                        data.level,
                        index,
                        coordinate);
                }

                if (cell.o != "vehicle" && cell.d.HasValue)
                {
                    return Invalid(out error,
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

                    case "portal-in":
                    case "portal-out":
                        if (!TryReadInt(cell.props["id"], out int portalId) || portalId < 0)
                            return Invalid(out error, "Portal props.id must be a non-negative integer.", data.level, index, coordinate);
                        int inputs = 0, outputs = 0;
                        foreach (CellData other in data.map)
                        {
                            if (other?.props == null || !TryReadInt(other.props["id"], out int otherId) || otherId != portalId) continue;
                            if (other.o == "portal-in") inputs++;
                            if (other.o == "portal-out") outputs++;
                        }
                        if (inputs != 1 || outputs != 1)
                            return Invalid(out error, "Each portal ID requires exactly one entrance and one exit.", data.level, index, coordinate);
                        break;

                    case "button":
                    case "gate":
                        if (!TryReadInt(cell.props["id"], out int doorId) || doorId < 0)
                            return Invalid(out error, "Button/gate props.id must be a non-negative integer.", data.level, index, coordinate);
                        string counterpart = cell.o == "gate" ? "button" : "gate";
                        if (!data.map.Exists(other => other != null && other.o == counterpart && other.props != null &&
                            TryReadInt(other.props["id"], out int otherId) && otherId == doorId))
                            return Invalid(out error, "Each button/gate ID requires a matching button and gate.", data.level, index, coordinate);
                        break;

                    case "vehicle":
                        // Older exports may omit d. Zero aligns the car with its road's rotation.
                        cell.d ??= 0;
                        vehicleCount++;
                        break;

                    default:
                        return Invalid(out error,
                            $"Object '{cell.o}' is not implemented by this loader. " +
                            "Supported values are null, home, rock, vehicle, portal-in, portal-out, button and gate.",
                            data.level,
                            index,
                            coordinate);
                }
            }

            if (homeCount == 0)
            {
                return Invalid(out error,
                    "The current gameplay core requires at least one home cell.",
                    data.level);
            }

            if (vehicleCount == 0)
            {
                return Invalid(out error,
                    "The current gameplay core requires at least one vehicle cell.",
                    data.level);
            }

            int paletteIndex = 0;
            foreach (CellData vehicle in data.map)
            {
                if (vehicle.o != "vehicle") continue;
                int color = vehicle.props.Value<int?>("color") ?? paletteIndex % CarVisualController.PaletteCount;
                paletteIndex++;
                bool found = false;
                foreach (CellData home in data.map)
                {
                    if (home.o != "home") continue;
                    int accepted = home.props.Value<int?>("color") ?? -1;
                    if (accepted < 0 || accepted == color) { found = true; break; }
                }
                if (!found) return Invalid(out error, $"Vehicle color {color} has no matching or shared home.", data.level);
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
            if (data.map.Exists(c => c.o == "portal-in" || c.o == "portal-out") &&
                (portalPrefab == null || portalPrefab.GetComponent<PortalTile>() == null))
                return Fail("Portal prefab is missing or has no PortalTile component.", data.level);
            foreach (CellData cell in data.map)
            {
                GameObject mechanicPrefab = cell.o == "button" ? roadButtonPrefab : cell.o == "gate" ? doorPrefab : null;
                if ((cell.o == "button" || cell.o == "gate") &&
                    (mechanicPrefab == null || mechanicPrefab.GetComponent<DoorButtonTile>() == null))
                    return Fail("Button/door prefab is missing its DoorButtonTile component.", data.level);
                if (cell.props.Value<bool?>("lock") == true &&
                    (lockedRoadPrefab == null || lockedRoadPrefab.GetComponent<DoorButtonTile>() == null))
                    return Fail("Locked road prefab is missing its DoorButtonTile component.", data.level);
            }
            ClearLoadedLevel();

            RoadTile[] spawnedTiles = new RoadTile[data.map.Count];
            List<RuntimeVehicle> runtimeVehicles = new List<RuntimeVehicle>();
            List<CarController> runtimeCars = new List<CarController>();
            var portalInputs = new Dictionary<int, PortalTile>();
            var portalOutputs = new Dictionary<int, PortalTile>();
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
                    bool mechanicLocked = cell.props.Value<bool?>("lock") == true;
                    tile.ConfigureMechanicLock(mechanicLocked);
                    if (mechanicLocked)
                        Instantiate(lockedRoadPrefab, tile.transform, false).GetComponent<DoorButtonTile>()
                            .Configure(tile, gameManager, DoorButtonKind.Lock, 0);
                    if (cell.o == "button" || cell.o == "gate")
                        Instantiate(cell.o == "button" ? roadButtonPrefab : doorPrefab, tile.transform, false)
                            .GetComponent<DoorButtonTile>().Configure(tile, gameManager,
                                cell.o == "button" ? DoorButtonKind.Button : DoorButtonKind.Door, cell.props.Value<int>("id"));
                    if (cell.o == "home") tile.HomeGoal.ConfigureColor(cell.props.Value<int?>("color") ?? -1);
                    if (cell.o == "portal-in" || cell.o == "portal-out")
                    {
                        PortalTile portal = Instantiate(portalPrefab, tile.transform, false).GetComponent<PortalTile>();
                        int id = cell.props.Value<int>("id"); bool entrance = cell.o == "portal-in";
                        portal.Configure(tile, id, entrance);
                        (entrance ? portalInputs : portalOutputs).Add(id, portal);
                    }
                }

                var portalIds = new List<int>(portalInputs.Keys); portalIds.Sort();
                for (int pairIndex = 0; pairIndex < portalIds.Count; pairIndex++)
                {
                    int id = portalIds[pairIndex];
                    portalInputs[id].PairWith(portalOutputs[id]);
                    portalInputs[id].ConfigureAppearance(pairIndex);
                    portalOutputs[id].ConfigureAppearance(pairIndex);
                }

                var channelIds = new List<int>();
                foreach (RoadTile road in spawnedTiles)
                    if (road.Mechanic != null && !channelIds.Contains(road.Mechanic.Id)) channelIds.Add(road.Mechanic.Id);
                channelIds.Sort();
                foreach (RoadTile road in spawnedTiles)
                    if (road.Mechanic != null) road.Mechanic.ConfigureChannelColor(channelIds.IndexOf(road.Mechanic.Id));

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
                    car.ConfigureColor(cell.props.Value<int?>("color") ?? runtimeCars.Count % CarVisualController.PaletteCount);
                    car.ConfigureOilLeak(cell.props.Value<bool?>("leak") ?? false);
                    car.ConfigureBomb(cell.props.Value<int?>("timer") ?? 0);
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
            Invalid(out string error, reason, level, index, coordinate);
            Debug.LogError($"[CarJam][LevelLoader] {error}", this);
            return false;
        }

        private static bool Invalid(
            out string error,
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

            error = $"{context}: {reason}";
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
                    error = $"Unknown field '{property.Name}'.";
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

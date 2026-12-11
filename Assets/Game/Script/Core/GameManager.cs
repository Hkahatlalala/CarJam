using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace CarJam
{
    public enum GameState
    {
        Planning,
        Running,
        Resetting,
        Won,
        Lost
    }

    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        private const string TilesLayerName = "Tiles";
        private const string CarLayerName = "Car";

        [Header("Scene References")]
        [SerializeField] private GridManager gridManager;
        [SerializeField] private Camera inputCamera;
        [SerializeField] private List<CarController> cars = new List<CarController>();

        [Header("UI")]
        [SerializeField] private GameObject winPopup;
        //[SerializeField] private GameObject losePopup;

        [Header("Gameplay")]
        [SerializeField, Min(1f)] private float levelDurationSeconds = 90f;
        [SerializeField, Min(0f)] private float resetDelaySeconds = 0.5f;

        [Header("Input")]
        [SerializeField, Min(1f)] private float tileRaycastDistance = 500f;

        private readonly Collider[] overlapResults = new Collider[64];
        private LayerMask tilesMask;
        private LayerMask carMask;
        private int carLayer;
        private bool isReady;
        private bool initializationAttempted;
        private bool carsAreDriving;
        private bool timerStarted;
        private BigRoadBooster bigRoadBooster;
        private ShowLineBooster showLineBooster;
        private Coroutine startCarsRoutine;
        private Coroutine resetRoutine;
        private CrashFlashOverlay crashFlash;
        private readonly Queue<Vector2> pendingBoardPresses = new Queue<Vector2>();

        private void OnEnable()
        {
            // Board presses are read straight from the pointer devices after every input update.
            // An InputAction bound to "<Touchscreen>/primaryTouch/press" stopped firing after a crash
            // reset in the Device Simulator (UI kept working, the board got no presses), so no action
            // is used any more. onAfterUpdate also keeps the press position before a later update
            // can clear the frame flag, which is why presses are not polled in Update.
            InputSystem.onAfterUpdate -= CaptureBoardPresses;
            InputSystem.onAfterUpdate += CaptureBoardPresses;
        }

        private void OnDisable()
        {
            crashFlash?.Clear();
            InputSystem.onAfterUpdate -= CaptureBoardPresses;
            pendingBoardPresses.Clear();
        }

        private void CaptureBoardPresses()
        {
            var update = UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType;
            if (update == UnityEngine.InputSystem.LowLevel.InputUpdateType.Editor || update == UnityEngine.InputSystem.LowLevel.InputUpdateType.BeforeRender) return;
            if (this == null) { InputSystem.onAfterUpdate -= CaptureBoardPresses; return; }
            var devices = InputSystem.devices;
            for (int d = 0; d < devices.Count; d++)
            {
                if (!devices[d].enabled) continue;
                if (devices[d] is Touchscreen touch)
                {
                    var touches = touch.touches;
                    for (int i = 0; i < touches.Count; i++)
                        if (touches[i].press.wasPressedThisFrame) { CaptureBoardPress(touches[i].position.ReadValue(), touch.name); return; }
                }
                else if (devices[d] is Mouse mouse && mouse.leftButton.wasPressedThisFrame)
                {
                    CaptureBoardPress(mouse.position.ReadValue(), mouse.name);
                    return;
                }
            }
        }

        private void CaptureBoardPress(Vector2 position, string source)
        {
            BoardPressesCaptured++;
            Trace("captured " + source + " " + position);
            if (!isReady || IsPaused || Time.frameCount <= ignoreInputThroughFrame) { Trace("capture ignored: not ready/paused"); return; }
            if (State != GameState.Planning && !(State == GameState.Running && bigRoadBooster != null && bigRoadBooster.IsArmed)) { Trace("capture ignored: state " + State); return; }
            pendingBoardPresses.Enqueue(position);
        }

        public event Action<GameState> StateChanged;

        public GameState State { get; private set; } = GameState.Planning;
        public float RemainingTimeSeconds { get; private set; }
        public bool TimerStarted => timerStarted;
        public bool IsPaused { get; private set; }
        /// <summary>Seconds left on a Freeze Time booster; the level clock does not run while this is above zero.</summary>
        public float TimerFreezeSeconds { get; private set; }
        public bool TimerFrozen => TimerFreezeSeconds > 0f;
        private float timeScaleBeforePause = 1f;
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private int ignoreInputThroughFrame = -1;
        public IReadOnlyList<CarController> Cars => cars;
        public GridManager GridManager => gridManager;
        public OilLeakSystem OilLeaks { get; private set; }
        public IGameplayInputGate InputGate { get; set; }
        /// <summary>Debug trace of the latest board presses (read by CarJam > Debug > Board Input Probe).</summary>
        public int BoardPressesCaptured { get; private set; }
        public string LastPressTrace { get; private set; } = "none";
        private void Trace(string step) => LastPressTrace = $"f{Time.frameCount} {step}";

        private void Awake()
        {
            crashFlash = GetComponent<CrashFlashOverlay>();
            if (crashFlash == null) crashFlash = gameObject.AddComponent<CrashFlashOverlay>();
            bigRoadBooster = GetComponent<BigRoadBooster>();
            showLineBooster = GetComponent<ShowLineBooster>();
            if (GetComponent<FreezeTimeBooster>() == null) gameObject.AddComponent<FreezeTimeBooster>();
            OilLeaks = GetComponent<OilLeakSystem>();
            RemainingTimeSeconds = levelDurationSeconds;
            State = GameState.Planning;
        }

        private void Start()
        {
            if (initializationAttempted)
            {
                return;
            }

            CompleteInitialization(rebuildGrid: true);
        }

        private void OnDestroy()
        {
            SetPaused(false);
            UnsubscribeFromTiles();
        }

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            pendingBoardPresses.Clear();
            IsPaused = paused;
            FMODAudioManager.Instance?.SetGameplayFeedbackPaused(paused);
            if (paused)
            {
                bigRoadBooster?.CancelSelection();
                showLineBooster?.CancelSelection();
                timeScaleBeforePause = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = timeScaleBeforePause;
                ignoreInputThroughFrame = Time.frameCount + 1;
            }
        }

        private void Update()
        {
            if (!isReady || IsPaused)
            {
                return;
            }

            TickTimer();

            if (Time.frameCount <= ignoreInputThroughFrame) return;
            if (State != GameState.Planning && !(State == GameState.Running && bigRoadBooster != null && bigRoadBooster.IsArmed))
            {
                pendingBoardPresses.Clear();
                return;
            }

            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                pendingBoardPresses.Clear();
                BeginRun();
                return;
            }

            while (pendingBoardPresses.Count > 0)
                HandleGameplayPress(pendingBoardPresses.Dequeue());
        }

        public void HandleGameplayPress(Vector2 screenPosition)
        {
            if (!isReady || !LivesInventory.CanPlay || IsPaused || Time.frameCount <= ignoreInputThroughFrame) { Trace("press ignored: ready/lives/paused"); return; }
            if (IsOverUI(screenPosition)) { Trace($"press over UI at {screenPosition}: {(uiHits.Count > 0 ? uiHits[0].gameObject.name : "?")}"); return; }
            if (showLineBooster != null && showLineBooster.IsApplying) return;
            if (State != GameState.Planning && !(State == GameState.Running && bigRoadBooster != null && bigRoadBooster.IsArmed)) return;
            // Arming a UI button does not start time; the next board press follows the normal timer rule.
            if (InputGate == null) StartTimerIfNeeded();
            if (showLineBooster != null && showLineBooster.IsArmed)
            {
                CarController targetCar = null;
                if (inputCamera != null)
                {
                    Ray ray = inputCamera.ScreenPointToRay(screenPosition);
                    if (Physics.Raycast(ray, out RaycastHit carHit, tileRaycastDistance, carMask, QueryTriggerInteraction.Ignore))
                        targetCar = carHit.collider.GetComponentInParent<CarController>();
                    if (targetCar == null && Physics.Raycast(ray, out RaycastHit tileHit, tileRaycastDistance, tilesMask, QueryTriggerInteraction.Ignore))
                    {
                        RoadTile tile = tileHit.collider.GetComponent<RoadTile>();
                        foreach (CarController car in cars) if (!car.IsFinished && car.StartTile == tile) { targetCar = car; break; }
                    }
                }
                showLineBooster.TryApply(targetCar);
                return;
            }
            if (bigRoadBooster != null && bigRoadBooster.IsArmed)
            {
                RoadTile target = null;
                if (inputCamera != null && Physics.Raycast(inputCamera.ScreenPointToRay(screenPosition), out RaycastHit hit,
                    tileRaycastDistance, tilesMask, QueryTriggerInteraction.Ignore)) target = hit.collider.GetComponent<RoadTile>();
                bigRoadBooster.TryApply(target);
                return;
            }
            if (State != GameState.Planning) return;
            // A tutorial gate only starts time for its explicitly permitted interaction.
            // Normal gameplay still starts time for any first press, including an empty tap.
            TryRotateTileAtScreenPosition(screenPosition);
        }

        private bool IsOverUI(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            var pointer = new PointerEventData(EventSystem.current) { position = position };
            uiHits.Clear();
            EventSystem.current.RaycastAll(pointer, uiHits);
            return uiHits.Count > 0;
        }

        private void LateUpdate()
        {
            if (!isReady || IsPaused || State != GameState.Running || !carsAreDriving)
            {
                return;
            }

            DetectCarCollisions();
        }

        public void BeginRun()
        {
            if (!LivesInventory.CanPlay) return;
            if (!isReady || IsPaused || State != GameState.Planning ||
                (showLineBooster != null && showLineBooster.IsApplying) ||
                (InputGate != null && !InputGate.AllowsRun))
            {
                return;
            }

            StartTimerIfNeeded();
            ChangeState(GameState.Running);
            Debug.Log("[CarJam] RUN", this);

            if (startCarsRoutine != null)
            {
                StopCoroutine(startCarsRoutine);
            }

            startCarsRoutine = StartCoroutine(StartCarsWhenTileRotationsFinish());
        }

        public bool ConfigureRuntimeLevel(
            IReadOnlyList<CarController> runtimeCars,
            float durationSeconds)
        {
            if (initializationAttempted)
            {
                Debug.LogError(
                    "[CarJam] Runtime level configuration must happen before gameplay initialization.",
                    this);
                return false;
            }

            if (runtimeCars == null || durationSeconds <= 0f)
            {
                Debug.LogError(
                    "[CarJam] Runtime level configuration requires a car list and a positive duration.",
                    this);
                return false;
            }

            cars.Clear();
            for (int i = 0; i < runtimeCars.Count; i++)
            {
                cars.Add(runtimeCars[i]);
            }

            levelDurationSeconds = durationSeconds;
            RemainingTimeSeconds = levelDurationSeconds;
            return true;
        }

        public bool InitializeRuntimeLevel()
        {
            if (initializationAttempted)
            {
                return isReady;
            }

            return CompleteInitialization(rebuildGrid: false);
        }

        public void PrepareForRuntimeLevelTransition()
        {
            pendingBoardPresses.Clear();
            GetComponent<MechanicFeedbackVfx>()?.Clear();
            FMODAudioManager.Instance?.StopGameplayFeedback();
            OilLeaks?.ClearTrails();
            bigRoadBooster?.CancelSelection();
            SetPaused(false);
            Time.timeScale = 1f;
            ignoreInputThroughFrame = Time.frameCount + 1;
            InputGate = null;
            carsAreDriving = false;

            if (startCarsRoutine != null)
            {
                StopCoroutine(startCarsRoutine);
                startCarsRoutine = null;
            }

            if (resetRoutine != null)
            {
                StopCoroutine(resetRoutine);
                resetRoutine = null;
            }

            crashFlash?.Clear();

            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i] != null)
                {
                    cars[i].StopImmediately();
                }
            }

            UnsubscribeFromTiles();
            cars.Clear();
            Array.Clear(overlapResults, 0, overlapResults.Length);

            timerStarted = false;
            TimerFreezeSeconds = 0f;
            RemainingTimeSeconds = 0f;
            isReady = false;
            initializationAttempted = false;
            ChangeState(GameState.Planning);
        }

        public void ReportCrash(CarController source, string reason)
        {
            if (!isReady || State != GameState.Running)
            {
                return;
            }

            ChangeState(GameState.Resetting);
            FMODAudioManager.Instance?.PlayCrash();
            carsAreDriving = false;

            if (startCarsRoutine != null)
            {
                StopCoroutine(startCarsRoutine);
                startCarsRoutine = null;
            }

            for (int i = 0; i < cars.Count; i++)
            {
                cars[i].StopImmediately();
            }

            string sourceName = source != null ? source.name : "Unknown Car";
            Debug.Log($"[CarJam] CRASH - {sourceName}: {reason}", source != null ? source : this);

            if (resetRoutine != null)
            {
                StopCoroutine(resetRoutine);
            }

            resetRoutine = StartCoroutine(ResetAfterDelay());
        }

        public void NotifyCarFinished(CarController car)
        {
            if (!isReady || State != GameState.Running || car == null || !car.IsFinished)
            {
                return;
            }

            Debug.Log($"[CarJam] CAR FINISHED - {car.name}", car);

            for (int i = 0; i < cars.Count; i++)
            {
                if (!cars[i].IsFinished)
                {
                    return;
                }
            }

            CompleteWin();
        }

        public bool CheatWinCurrentLevel()
        {
            if (!CheatMenuController.IsUnlocked || !isReady || State == GameState.Won) return false;
            StopAllCoroutines(); startCarsRoutine = null; resetRoutine = null;
            SetPaused(false);
            foreach (CarController car in cars) car.FinishForCheat();
            CompleteWin(); return true;
        }

        private void CompleteWin()
        {
            crashFlash?.Clear();
            carsAreDriving = false;
            for (int i = 0; i < cars.Count; i++)
            {
                cars[i].StopImmediately();
            }

            ChangeState(GameState.Won);
            FMODAudioManager.Instance?.PlayWin();
            Debug.Log("[CarJam] WIN", this);
            if (winPopup != null)
            {
                winPopup.SetActive(true);
                Time.timeScale = 0f;
            }
        }

        private bool CompleteInitialization(bool rebuildGrid)
        {
            initializationAttempted = true;
            isReady = InitializeLevel(rebuildGrid);
            if (!isReady)
            {
                Debug.LogError(
                    "[CarJam] Gameplay initialization failed. Fix the reported scene references before entering Play mode.",
                    this);
                enabled = false;
            }

            return isReady;
        }

        private bool InitializeLevel(bool rebuildGrid)
        {
            bool valid = true;

            int tilesLayer = LayerMask.NameToLayer(TilesLayerName);
            carLayer = LayerMask.NameToLayer(CarLayerName);
            if (tilesLayer < 0)
            {
                Debug.LogError($"[CarJam] Required layer '{TilesLayerName}' does not exist.", this);
                valid = false;
            }

            if (carLayer < 0)
            {
                Debug.LogError($"[CarJam] Required layer '{CarLayerName}' does not exist.", this);
                valid = false;
            }

            tilesMask = tilesLayer >= 0 ? 1 << tilesLayer : 0;
            carMask = carLayer >= 0 ? 1 << carLayer : 0;

            if (gridManager == null)
            {
                gridManager = FindFirstObjectByType<GridManager>();
            }

            if (gridManager == null)
            {
                Debug.LogError("[CarJam] GameManager needs a GridManager reference.", this);
                valid = false;
            }
            else if (rebuildGrid)
            {
                valid &= gridManager.RebuildGrid();
            }

            if (inputCamera == null)
            {
                inputCamera = Camera.main;
            }

            if (inputCamera == null)
            {
                Debug.LogError("[CarJam] GameManager needs an input Camera (or a camera tagged MainCamera).", this);
                valid = false;
            }

            RemoveNullAndDuplicateCars();
            if (cars.Count == 0)
            {
                CarController[] sceneCars = FindObjectsByType<CarController>(FindObjectsSortMode.None);
                cars.AddRange(sceneCars);
                RemoveNullAndDuplicateCars();
            }

            if (cars.Count == 0)
            {
                Debug.LogError("[CarJam] GameManager has no CarController entries.", this);
                valid = false;
            }

            for (int i = 0; i < cars.Count; i++)
            {
                CarController car = cars[i];
                if (car.gameObject.layer != carLayer)
                {
                    Debug.LogError($"[CarJam] Car '{car.name}' must be on layer '{CarLayerName}'.", car);
                    valid = false;
                }

                valid &= car.InitializeIfNeeded();
            }

            if (gridManager != null)
            {
                SubscribeToTiles();
                ApplyTileRotationLock(false);
            }

            return valid;
        }

        private void RemoveNullAndDuplicateCars()
        {
            HashSet<CarController> uniqueCars = new HashSet<CarController>();
            for (int i = cars.Count - 1; i >= 0; i--)
            {
                CarController car = cars[i];
                if (car == null || !uniqueCars.Add(car))
                {
                    cars.RemoveAt(i);
                }
            }
        }

        private void SubscribeToTiles()
        {
            IReadOnlyList<RoadTile> tiles = gridManager.Tiles;
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].RotationStarted -= HandleTileRotationStarted;
                tiles[i].RotationStarted += HandleTileRotationStarted;
            }
        }

        private void UnsubscribeFromTiles()
        {
            if (gridManager == null || gridManager.Tiles == null)
            {
                return;
            }

            IReadOnlyList<RoadTile> tiles = gridManager.Tiles;
            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i] != null)
                {
                    tiles[i].RotationStarted -= HandleTileRotationStarted;
                }
            }
        }

        private void HandleTileRotationStarted(RoadTile tile, float duration)
        {
            if (State != GameState.Planning)
            {
                return;
            }

            StartTimerIfNeeded();
            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i].StartTile == tile)
                {
                    cars[i].HandleStartTileRotation(duration);
                }
            }
        }

        private void TryRotateTileAtScreenPosition(Vector2 screenPosition)
        {
            if (inputCamera == null || State != GameState.Planning)
            {
                return;
            }

            Ray ray = inputCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, tileRaycastDistance, tilesMask, QueryTriggerInteraction.Ignore))
            {
                Trace($"press at {screenPosition} hit no tile");
                return;
            }

            RoadTile tile = hit.collider.GetComponent<RoadTile>();
            if (tile == null)
            {
                Debug.LogError($"[CarJam] Tiles-layer collider '{hit.collider.name}' must be on a RoadTile root.", hit.collider);
                return;
            }

            bool rotated = TryRotateTile(tile);
            Trace($"press at {screenPosition} tile {tile.name} rotated={rotated} rotatable={tile.IsRotatable} animating={tile.IsAnimating}");
        }

        public bool TryRotateTile(RoadTile tile)
        {
            if (!LivesInventory.CanPlay) return false;
            if (!isReady || IsPaused || State != GameState.Planning || tile == null ||
                (showLineBooster != null && showLineBooster.IsApplying) ||
                !tile.HasCoordinate || gridManager == null ||
                gridManager.GetTile(tile.Coordinate) != tile ||
                (InputGate != null && !InputGate.AllowsRotation(tile))) return false;

            if (!tile.TryRotateClockwise()) return false;
            StartTimerIfNeeded();
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Rotate,.48f);
            return true;
        }

        private IEnumerator StartCarsWhenTileRotationsFinish()
        {
            while (AnyTileIsAnimating())
            {
                yield return null;
            }

            for (int i = 0; i < cars.Count; i++)
            {
                cars[i].BeginRun();
            }

            carsAreDriving = true;
            startCarsRoutine = null;
        }

        private bool AnyTileIsAnimating()
        {
            IReadOnlyList<RoadTile> tiles = gridManager.Tiles;
            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i].IsAnimating)
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerator ResetAfterDelay()
        {
            float startedAt = Time.time;
            if (crashFlash != null) yield return crashFlash.Pulse();
            float remainingDelay = Mathf.Max(0f, resetDelaySeconds - (Time.time - startedAt));
            if (remainingDelay > 0f)
            {
                yield return new WaitForSeconds(remainingDelay);
            }
            while (IsPaused) yield return null;

            for (int i = 0; i < cars.Count; i++)
            {
                cars[i].SetPresentationVisible(true);
                cars[i].ResetToSpawn();
            }

            resetRoutine = null;
            ChangeState(GameState.Planning);
            Debug.Log("[CarJam] RESET", this);
        }

        private void StartTimerIfNeeded()
        {
            if (timerStarted)
            {
                return;
            }

            timerStarted = true;
            RemainingTimeSeconds = levelDurationSeconds;
        }

        internal void NotifyBoosterApplied() => StartTimerIfNeeded();

        /// <summary>Stops the level clock for the given seconds (Freeze Time booster). Starts the clock first if needed.</summary>
        internal void FreezeTimer(float seconds)
        {
            StartTimerIfNeeded();
            TimerFreezeSeconds = Mathf.Max(TimerFreezeSeconds, seconds);
        }

        private void TickTimer()
        {
            if (!timerStarted || State == GameState.Resetting || State == GameState.Won || State == GameState.Lost)
            {
                return;
            }

            if (TimerFreezeSeconds > 0f)
            {
                TimerFreezeSeconds = Mathf.Max(0f, TimerFreezeSeconds - Time.deltaTime);
                return;
            }

            RemainingTimeSeconds = Mathf.Max(0f, RemainingTimeSeconds - Time.deltaTime);
            if (RemainingTimeSeconds > 0f)
            {
                return;
            }

            carsAreDriving = false;
            if (startCarsRoutine != null)
            {
                StopCoroutine(startCarsRoutine);
                startCarsRoutine = null;
            }

            for (int i = 0; i < cars.Count; i++)
            {
                cars[i].StopImmediately();
            }

            ChangeState(GameState.Lost);
            Debug.Log("[CarJam] LOSE / TIME OUT", this);
        }

        private static bool ShouldIgnoreCollisionAtSharedHome(
            CarController first,
            CarController second)
        {
            if (!first.IsRunning || !second.IsRunning ||
                first.IsFinished || second.IsFinished)
            {
                return false;
            }

            RoadTile home = first.TargetHomeTile;
            return home != null && home == second.TargetHomeTile;
        }

        private void DetectCarCollisions()
        {
            Physics.SyncTransforms();

            for (int i = 0; i < cars.Count; i++)
            {
                CarController car = cars[i];
                BoxCollider box = car.CarCollider;
                if (car.IsFinished || box == null || !box.enabled || !box.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector3 worldCenter = box.transform.TransformPoint(box.center);
                Vector3 lossyScale = box.transform.lossyScale;
                Vector3 halfExtents = Vector3.Scale(
                    box.size * 0.5f,
                    new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));

                int count = Physics.OverlapBoxNonAlloc(
                    worldCenter,
                    halfExtents,
                    overlapResults,
                    box.transform.rotation,
                    carMask,
                    QueryTriggerInteraction.Collide);

                for (int hitIndex = 0; hitIndex < count; hitIndex++)
                {
                    Collider hit = overlapResults[hitIndex];
                    overlapResults[hitIndex] = null;
                    if (hit == null || hit == box)
                    {
                        continue;
                    }

                    CarController other = hit.GetComponentInParent<CarController>();
                    if (other == null || other == car || other.IsFinished || other.CarCollider == null)
                    {
                        continue;
                    }

                    if (Physics.ComputePenetration(
                            box,
                            box.transform.position,
                            box.transform.rotation,
                            other.CarCollider,
                            other.CarCollider.transform.position,
                            other.CarCollider.transform.rotation,
                            out _,
                            out float penetrationDistance) &&
                        penetrationDistance > 0.0001f)
                    {
                        if (ShouldIgnoreCollisionAtSharedHome(car, other))
                        {
                            continue;
                        }

                        ReportCrash(car, $"collision with {other.name}");
                        return;
                    }
                }

                if (count == overlapResults.Length)
                {
                    Debug.LogWarning("[CarJam] Car overlap buffer is full; consider increasing its capacity for this level.", this);
                }
            }
        }

        private void ChangeState(GameState nextState)
        {
            if (State == nextState)
            {
                return;
            }

            if (nextState == GameState.Planning || nextState == GameState.Won || nextState == GameState.Lost)
                FMODAudioManager.Instance?.StopGameplayFeedback();
            if (nextState == GameState.Lost) { LivesInventory.RecordLoss(); FMODAudioManager.Instance?.PlayLose(); }
            State = nextState;
            ApplyTileRotationLock(State != GameState.Planning);
            StateChanged?.Invoke(State);
        }

        private void ApplyTileRotationLock(bool locked)
        {
            if (gridManager == null || gridManager.Tiles == null)
            {
                return;
            }

            IReadOnlyList<RoadTile> tiles = gridManager.Tiles;
            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i] != null)
                {
                    tiles[i].SetRotationLocked(locked);
                }
            }
        }

        public void RestartGame()
        {
            LevelLoader loader = FindFirstObjectByType<LevelLoader>();
            if (loader != null)
            {
                loader.RetryCurrentLevel();
                return;
            }

            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }
}

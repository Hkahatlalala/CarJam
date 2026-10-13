using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
        private Coroutine startCarsRoutine;
        private Coroutine resetRoutine;

        public event Action<GameState> StateChanged;

        public GameState State { get; private set; } = GameState.Planning;
        public float RemainingTimeSeconds { get; private set; }
        public bool TimerStarted => timerStarted;
        public IReadOnlyList<CarController> Cars => cars;
        public GridManager GridManager => gridManager;

        private void Awake()
        {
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
            UnsubscribeFromTiles();
        }

        private void Update()
        {
            if (!isReady)
            {
                return;
            }

            TickTimer();

            if (State != GameState.Planning)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                BeginRun();
                return;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                TryRotateTileAtScreenPosition(Mouse.current.position.ReadValue());
            }
        }

        private void LateUpdate()
        {
            if (!isReady || State != GameState.Running || !carsAreDriving)
            {
                return;
            }

            DetectCarCollisions();
        }

        public void BeginRun()
        {
            if (!isReady || State != GameState.Planning)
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

            carsAreDriving = false;
            for (int i = 0; i < cars.Count; i++)
            {
                cars[i].StopImmediately();
            }

            ChangeState(GameState.Won);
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
                return;
            }

            RoadTile tile = hit.collider.GetComponent<RoadTile>();
            if (tile == null)
            {
                Debug.LogError($"[CarJam] Tiles-layer collider '{hit.collider.name}' must be on a RoadTile root.", hit.collider);
                return;
            }

            tile.TryRotateClockwise();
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
            if (resetDelaySeconds > 0f)
            {
                yield return new WaitForSeconds(resetDelaySeconds);
            }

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

        private void TickTimer()
        {
            if (!timerStarted || State == GameState.Resetting || State == GameState.Won || State == GameState.Lost)
            {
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
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class CarController : MonoBehaviour
    {
        private const float PositionEpsilonSqr = 0.000001f;
        private const float CenterEpsilonSqr = 0.0001f;

        [Header("Scene References")]
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private BoxCollider carCollider;
        [SerializeField] private Renderer[] carRenderers = Array.Empty<Renderer>();

        [Header("Movement")]
        [SerializeField, Min(0.01f)] private float moveSpeed = 2f;
        [SerializeField, Min(0f)] private float turnDuration = 0.1f;
        [SerializeField] private bool leaksOil;
        public bool LeaksOil => leaksOil;
        [SerializeField, Min(0)] private int bombStepBudget;
        public bool HasBomb => bombStepBudget > 0;
        public int RemainingBombSteps { get; private set; }
        public event Action<int> BombStepsChanged;
        public event Action BombExploded;
        public void ConfigureBomb(int steps)
        {
            bombStepBudget = Mathf.Max(0, steps);
            ResetBombBudget();
        }
        private void ResetBombBudget()
        {
            RemainingBombSteps = bombStepBudget;
            BombStepsChanged?.Invoke(RemainingBombSteps);
        }
        public void ConfigureOilLeak(bool value)
        {
            leaksOil = value;
            GetComponent<CarVisualController>()?.RefreshOilLeakMarker();
        }

        private readonly Dictionary<RoadTile, int> visitCount = new Dictionary<RoadTile, int>();
        private readonly Dictionary<RoadTile, HashSet<Direction>> usedExitDirections =
            new Dictionary<RoadTile, HashSet<Direction>>();
        private readonly List<Direction> connectedCandidates = new List<Direction>(3);
        private readonly List<Direction> openCandidates = new List<Direction>(3);
        private readonly List<Direction> fallbackCandidates = new List<Direction>(3);

        private Coroutine movementRoutine;
        private Coroutine startTileRotationRoutine;
        private Quaternion startTileRelativeRotation;
        private Quaternion pendingStartRotationTarget;
        private Vector3 fallbackSpawnPosition;
        private RoadTile movementTargetTile;
        private bool initialized;
        private bool initializationErrorLogged;
        private bool registeredOnCurrentTile;
        private bool runActive;
        private bool crashReported;
        private bool hasLeftStartTile;
        private Direction currentDirection;
        private CarVisualController visuals;
        private Transform portalVisual;
        private Vector3 portalRestScale;
        public bool IsTeleporting { get; private set; }

        public Transform SpawnPoint => spawnPoint;
        public BoxCollider CarCollider => carCollider;
        public IReadOnlyList<Renderer> CarRenderers => carRenderers;
        public RoadTile StartTile { get; private set; }
        public RoadTile CurrentTile { get; private set; }
        public bool IsFinished { get; private set; }
        public bool IsRunning => runActive;
        public int ColorId { get; private set; }
        public void ConfigureColor(int colorId)
        {
            ColorId = colorId;
            GetComponent<CarVisualController>()?.SetPalette(colorId);
        }
        public RoadTile TargetHomeTile =>
            IsRunning &&
            !IsFinished &&
            movementTargetTile != null &&
            movementTargetTile.IsHome && movementTargetTile.HomeGoal.CanAccept(this)
                ? movementTargetTile
                : null;

        private void Awake()
        {
            fallbackSpawnPosition = transform.position;
            ResolveSelfReferences();
        }

        private void Start()
        {
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            UnregisterFromCurrentTile();
        }

        public bool ConfigureRuntime(
            Transform spawn,
            GridManager grid,
            GameManager game)
        {
            if (initialized)
            {
                Debug.LogError(
                    $"[CarJam] Car '{name}' cannot be reconfigured after initialization.",
                    this);
                return false;
            }

            if (spawn == null || grid == null || game == null)
            {
                Debug.LogError(
                    $"[CarJam] Runtime configuration for car '{name}' requires a Spawn Point, GridManager, and GameManager.",
                    this);
                return false;
            }

            spawnPoint = spawn;
            gridManager = grid;
            gameManager = game;
            ResolveSelfReferences();
            initializationErrorLogged = false;
            return true;
        }

        public bool InitializeIfNeeded()
        {
            if (initialized)
            {
                return true;
            }

            if (gridManager == null)
            {
                gridManager = FindFirstObjectByType<GridManager>();
            }

            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            ResolveSelfReferences();

            if (gridManager == null || gameManager == null || spawnPoint == null || carCollider == null)
            {
                LogInitializationError(
                    "CarController requires a Spawn Point, GridManager, GameManager, and BoxCollider.");
                return false;
            }

            Rigidbody body = GetComponent<Rigidbody>();
            int carLayer = LayerMask.NameToLayer("Car");
            if (body == null || !body.isKinematic || body.useGravity ||
                carCollider.isTrigger || carLayer < 0 || gameObject.layer != carLayer)
            {
                LogInitializationError(
                    "Car root must use layer 'Car', a non-trigger BoxCollider, and a kinematic Rigidbody with gravity disabled.");
                return false;
            }

            Vector2Int startCoordinate = gridManager.WorldToCoordinate(transform.position);
            RoadTile resolvedStartTile = gridManager.GetTile(startCoordinate);
            if (resolvedStartTile == null)
            {
                LogInitializationError(
                    $"No RoadTile exists beneath car '{name}' at coordinate {startCoordinate}.");
                return false;
            }

            StartTile = resolvedStartTile;
            CurrentTile = StartTile;
            startTileRelativeRotation = Quaternion.Inverse(StartTile.transform.rotation) * transform.rotation;
            RegisterOnCurrentTile();

            initialized = true;
            initializationErrorLogged = false;
            return true;
        }

        public void BeginRun()
        {
            ResetPortalPose();
            movementTargetTile = null;

            if (!InitializeIfNeeded() || gameManager.State != GameState.Running)
            {
                return;
            }

            StopMovementRoutine();
            CompletePendingStartTileRotation();
            UnregisterFromCurrentTile();

            transform.position = gridManager.GetTileCenter(StartTile, transform.position.y);
            CurrentTile = StartTile;
            RegisterOnCurrentTile();

            visitCount.Clear();
            usedExitDirections.Clear();
            visitCount[StartTile] = 1;

            currentDirection = GetClosestDirection(transform.forward);
            hasLeftStartTile = false;
            crashReported = false;
            IsFinished = false;
            runActive = true;
            GetComponent<CarBombExplosion>()?.ResetPose();
            ResetBombBudget();
            visuals?.ResetPose();
            SetPresentationVisible(true);

            movementRoutine = StartCoroutine(MovementLoop());
        }

        internal void FinishForCheat()
        {
            StopImmediately(); IsFinished = true;
            UnregisterFromCurrentTile(); SetPresentationVisible(false);
        }

        public void StopImmediately()
        {
            runActive = false;
            movementTargetTile = null;
            StopMovementRoutine();
            ResetPortalPose();
        }

        public void ResetToSpawn()
        {
            GetComponent<CarBombExplosion>()?.ResetPose();
            StopImmediately();
            CompletePendingStartTileRotation();
            UnregisterFromCurrentTile();

            Vector3 resetPosition = spawnPoint != null ? spawnPoint.position : fallbackSpawnPosition;
            transform.position = resetPosition;
            transform.rotation = StartTile != null
                ? StartTile.transform.rotation * startTileRelativeRotation
                : transform.rotation;

            CurrentTile = StartTile;
            RegisterOnCurrentTile();

            visitCount.Clear();
            usedExitDirections.Clear();
            hasLeftStartTile = false;
            crashReported = false;
            IsFinished = false;
            ResetBombBudget();
            visuals?.ResetPose();
            SetPresentationVisible(true);
        }

        public void SetPresentationVisible(bool visible)
        {
            if (carRenderers != null)
            {
                foreach (Renderer carRenderer in carRenderers)
                {
                    if (carRenderer != null)
                    {
                        carRenderer.enabled = visible;
                    }
                }
            }

            if (carCollider != null)
            {
                carCollider.enabled = visible;
            }
        }

        public void HandleStartTileRotation(float duration)
        {
            if (!InitializeIfNeeded() || gameManager.State != GameState.Planning || runActive || IsFinished)
            {
                return;
            }

            if (startTileRotationRoutine != null)
            {
                return;
            }

            Quaternion from = transform.rotation;
            pendingStartRotationTarget = Quaternion.AngleAxis(90f, Vector3.up) * from;

            if (duration <= 0f)
            {
                transform.rotation = pendingStartRotationTarget;
                return;
            }

            startTileRotationRoutine = StartCoroutine(
                AnimateStartTileRotation(from, pendingStartRotationTarget, duration));
        }

        public bool IsAtTileCenter(RoadTile tile)
        {
            if (tile == null || gridManager == null)
            {
                return false;
            }

            Vector3 center = gridManager.GetTileCenter(tile, transform.position.y);
            return (transform.position - center).sqrMagnitude <= CenterEpsilonSqr;
        }

        public bool TryMarkFinishedAtHome(HomeGoal goal, RoadTile reachedTile)
        {
            movementTargetTile = null;

            if (!runActive || IsFinished || goal == null || reachedTile == null)
            {
                return false;
            }

            if (CurrentTile != reachedTile || !reachedTile.IsHome || goal.Tile != reachedTile || !goal.CanAccept(this) ||
                !IsAtTileCenter(reachedTile))
            {
                return false;
            }

            runActive = false;
            IsFinished = true;
            UnregisterFromCurrentTile();
            SetPresentationVisible(false);
            movementRoutine = null;
            gameManager.NotifyCarFinished(this);
            return true;
        }

        internal void ReportRockCollision(RockObstacle rock)
        {
            if (rock == null || !CanContinueRun())
            {
                return;
            }

            ReportCrash(
                $"collision with rock on tile {rock.Tile.Coordinate}.");
        }

        private IEnumerator MovementLoop()
        {
            while (CanContinueRun())
            {
                if (TryCrashOnOil()) yield break;
                if (!TryChooseExit(out Direction exitDirection))
                {
                    ReportCrash($"No exit could be selected from tile {CurrentTile.Coordinate}.");
                    yield break;
                }

                RecordUsedExit(CurrentTile, exitDirection);

                yield return RotateTo(exitDirection);
                if (!CanContinueRun())
                {
                    yield break;
                }

                RoadTile nextTile = gridManager.GetNeighbour(CurrentTile, exitDirection);
                if (LeaksOil) gameManager.OilLeaks?.Deposit(CurrentTile, this);
                if (!IsConnectedInDirection(CurrentTile, exitDirection, nextTile))
                {
                    Vector3 edge = gridManager.GetTileEdge(
                        CurrentTile, exitDirection, transform.position.y);
                    yield return MoveTo(edge);

                    if (CanContinueRun())
                    {
                        string destination = nextTile == null
                            ? "outside the grid"
                            : $"into disconnected tile {nextTile.Coordinate}";
                        ReportCrash(
                            $"Car left tile {CurrentTile.Coordinate} toward {exitDirection} {destination}.");
                    }

                    yield break;
                }

                if (GetVisitCount(nextTile) >= 2)
                {
                    ReportCrash(
                        $"Anti-loop prevented a third visit to tile {nextTile.Coordinate}.");
                    yield break;
                }

                Vector3 nextCenter = gridManager.GetTileCenter(nextTile, transform.position.y);
                movementTargetTile = nextTile;
                yield return MoveTo(nextCenter, nextTile);
                if (!CanContinueRun())
                {
                    yield break;
                }

                UnregisterFromCurrentTile();
                CurrentTile = nextTile;
                RegisterOnCurrentTile();
                currentDirection = exitDirection;
                hasLeftStartTile = true;
                IncrementVisit(CurrentTile);
                if (TryCrashOnOil()) yield break;
                CurrentTile.Mechanic?.Activate(this);

                if (CurrentTile.Portal != null && CurrentTile.Portal.IsEntrance)
                {
                    yield return TransferThroughPortal(CurrentTile.Portal);
                    if (!CanContinueRun()) yield break;
                    if (TryCrashOnOil()) yield break;
                }

                if (!CurrentTile.IsHome || !CurrentTile.HomeGoal.CanAccept(this))
                {
                    movementTargetTile = null;
                }

                if (CurrentTile.IsHome && CurrentTile.HomeGoal.CanAccept(this))
                {
                    HomeGoal homeGoal = CurrentTile.GetComponentInChildren<HomeGoal>(true);
                    if (homeGoal == null)
                    {
                        ReportCrash(
                            $"Home tile {CurrentTile.Coordinate} has no HomeGoal component.");
                        yield break;
                    }

                    if (!homeGoal.TryComplete(this, CurrentTile))
                    {
                        ReportCrash(
                            $"HomeGoal rejected car '{name}' at tile {CurrentTile.Coordinate}.");
                    }

                    yield break;
                }
            }

            movementRoutine = null;
        }

        private bool TryCrashOnOil()
        {
            if (gameManager.OilLeaks == null || !gameManager.OilLeaks.IsHazardous(CurrentTile, this)) return false;
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.OilSlip,.48f);
            gameManager.GetComponent<MechanicFeedbackVfx>()?.Emit(FeedbackEffect.Oil,transform.position,new Color32(143,159,172,255));
            ReportCrash($"entered oil on tile {CurrentTile.Coordinate}.");
            return true;
        }

        private IEnumerator TransferThroughPortal(PortalTile entrance)
        {
            PortalTile destination = entrance.Destination;
            if (destination == null || destination.Tile == null || GetVisitCount(destination.Tile) >= 2)
            { ReportCrash("Portal exit unavailable or anti-loop limit reached."); yield break; }
            if (LeaksOil) gameManager.OilLeaks?.Deposit(CurrentTile, this);
            gameManager.OilLeaks?.BreakRibbon(this);
            portalVisual = transform.Find("VehicleVisuals");
            portalRestScale = portalVisual != null ? portalVisual.localScale : Vector3.one;
            IsTeleporting = true; carCollider.enabled = false; entrance.Pulse();
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.PortalIn,.6f);
            gameManager.GetComponent<MechanicFeedbackVfx>()?.Emit(FeedbackEffect.PortalIn,entrance.transform.position+Vector3.up*.19f,entrance.PairColor);
            float age = 0;
            while (age < .13f && CanContinueRun())
            {
                age += Time.deltaTime;
                if (portalVisual != null) portalVisual.localScale = portalRestScale * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .13f)));
                yield return null;
            }
            if (!CanContinueRun()) yield break;
            UnregisterFromCurrentTile(); CurrentTile = destination.Tile;
            transform.position = gridManager.GetTileCenter(CurrentTile, transform.position.y);
            RegisterOnCurrentTile(); IncrementVisit(CurrentTile); destination.Pulse();
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.PortalOut,.6f);
            gameManager.GetComponent<MechanicFeedbackVfx>()?.Emit(FeedbackEffect.PortalOut,destination.transform.position+Vector3.up*.19f,destination.PairColor);
            // A warp preserves heading and costs no extra bomb step; physical entry already charged once.
            age = 0;
            while (age < .13f && CanContinueRun())
            {
                age += Time.deltaTime;
                if (portalVisual != null) portalVisual.localScale = portalRestScale * Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .13f));
                yield return null;
            }
            ResetPortalPose();
        }

        private void ResetPortalPose()
        {
            if (!IsTeleporting) return;
            if (portalVisual != null) portalVisual.localScale = portalRestScale;
            if (carCollider != null) carCollider.enabled = true;
            IsTeleporting = false;
        }

        private bool TryChooseExit(out Direction chosenDirection)
        {
            if (!hasLeftStartTile && CurrentTile == StartTile)
            {
                chosenDirection = currentDirection;
                return true;
            }

            int visits = GetVisitCount(CurrentTile);
            return visits >= 2
                ? TryChooseSecondVisitExit(out chosenDirection)
                : TryChooseNormalExit(out chosenDirection);
        }

        private bool TryChooseNormalExit(out Direction chosenDirection)
        {
            List<Direction> connected = connectedCandidates;
            List<Direction> open = openCandidates;
            connected.Clear();open.Clear();
            Direction uTurn = currentDirection.Opposite();

            for (int directionIndex = 0; directionIndex < DirectionUtility.All.Count; directionIndex++)
            {
                Direction direction = DirectionUtility.All[directionIndex];
                if (direction == uTurn || !CurrentTile.IsOpen(direction))
                {
                    continue;
                }

                open.Add(direction);
                RoadTile neighbour = gridManager.GetNeighbour(CurrentTile, direction);
                if (IsConnectedInDirection(CurrentTile, direction, neighbour))
                {
                    connected.Add(direction);
                }
            }

            if (TryChooseShortestHomeExit(connected, out chosenDirection))
            {
                return true;
            }

            if (TryChooseByRelativePriority(connected, out chosenDirection))
            {
                return true;
            }

            if (TryChooseByRelativePriority(open, out chosenDirection))
            {
                return true;
            }

            chosenDirection = currentDirection;
            return true;
        }

        private bool TryChooseSecondVisitExit(out Direction chosenDirection)
        {
            HashSet<Direction> used = GetUsedExits(CurrentTile);
            Direction uTurn = currentDirection.Opposite();
            List<Direction> unusedOpen = openCandidates;
            List<Direction> fallbackUnused = fallbackCandidates;
            List<Direction> connectedUnused = connectedCandidates;
            unusedOpen.Clear();fallbackUnused.Clear();connectedUnused.Clear();

            for (int directionIndex = 0; directionIndex < DirectionUtility.All.Count; directionIndex++)
            {
                Direction direction = DirectionUtility.All[directionIndex];
                if (direction == uTurn || used.Contains(direction))
                {
                    continue;
                }

                fallbackUnused.Add(direction);
                if (!CurrentTile.IsOpen(direction))
                {
                    continue;
                }

                unusedOpen.Add(direction);
                RoadTile neighbour = gridManager.GetNeighbour(CurrentTile, direction);
                if (IsConnectedInDirection(CurrentTile, direction, neighbour))
                {
                    connectedUnused.Add(direction);
                }
            }

            if (TryChooseShortestHomeExit(connectedUnused, out chosenDirection))
            {
                return true;
            }

            if (TryChooseByRelativePriority(connectedUnused, out chosenDirection))
            {
                return true;
            }

            if (TryChooseByRelativePriority(unusedOpen, out chosenDirection))
            {
                return true;
            }

            // I/L tiles can exhaust every unused road opening on visit #2. Choosing an
            // unused non-U-turn cardinal direction still guarantees the required
            // centre-to-edge forced crash instead of allowing an infinite loop.
            return TryChooseByRelativePriority(fallbackUnused, out chosenDirection);
        }

        private bool TryChooseShortestHomeExit(
            IReadOnlyList<Direction> candidates,
            out Direction chosenDirection)
        {
            bool foundRoute = false;
            int bestDistance = int.MaxValue;
            int bestPriority = int.MaxValue;
            chosenDirection = currentDirection;

            for (int i = 0; i < candidates.Count; i++)
            {
                Direction direction = candidates[i];
                RoadTile neighbour = gridManager.GetNeighbour(CurrentTile, direction);
                if (neighbour == null ||
                    !gridManager.TryGetShortestDistanceToHome(
                        neighbour, CurrentTile, this, out int distance))
                {
                    continue;
                }

                int priority = GetRelativePriority(direction);
                if (!foundRoute || distance < bestDistance ||
                    (distance == bestDistance && priority < bestPriority))
                {
                    foundRoute = true;
                    bestDistance = distance;
                    bestPriority = priority;
                    chosenDirection = direction;
                }
            }

            return foundRoute;
        }

        private bool TryChooseByRelativePriority(
            IReadOnlyList<Direction> candidates,
            out Direction chosenDirection)
        {
            if (candidates.Count == 0)
            {
                chosenDirection = currentDirection;
                return false;
            }

            chosenDirection = candidates[0];
            int bestPriority = GetRelativePriority(chosenDirection);

            for (int i = 1; i < candidates.Count; i++)
            {
                int priority = GetRelativePriority(candidates[i]);
                if (priority < bestPriority)
                {
                    chosenDirection = candidates[i];
                    bestPriority = priority;
                }
            }

            return true;
        }

        private bool IsConnectedInDirection(
            RoadTile fromTile,
            Direction direction,
            RoadTile neighbour)
        {
            return fromTile != null && neighbour != null && fromTile.IsOpen(direction) &&
                   neighbour.IsOpen(direction.Opposite()) &&
                   gridManager.AreConnected(fromTile, neighbour);
        }

        private IEnumerator MoveTo(Vector3 target, RoadTile enteringTile = null)
        {
            float worldSpeed = moveSpeed * Mathf.Max(0.0001f, gridManager.WorldUnitsPerTile);
            bool countedEntry = false;
            Vector3 direction = target - transform.position; direction.y = 0f; direction.Normalize();
            Vector3 boundary = enteringTile != null ? (CurrentTile.transform.position + enteringTile.transform.position) * .5f : Vector3.zero;

            while (CanContinueRun() &&
                   (transform.position - target).sqrMagnitude > PositionEpsilonSqr)
            {
                Vector3 previous = transform.position;
                Vector3 next = Vector3.MoveTowards(previous, target, worldSpeed * Time.deltaTime);
                float front = !countedEntry && enteringTile != null && HasBomb ? FrontBoundaryDistance(boundary, direction) : float.NegativeInfinity;
                float advance = Vector3.Dot(next - previous, direction);
                if (!countedEntry && enteringTile != null && HasBomb && front + advance >= -.00001f)
                {
                    // Charge at the first contact, even if a slow frame would move past the boundary.
                    float contact = advance > .000001f ? Mathf.Clamp01(-front / advance) : 0f;
                    transform.position = Vector3.Lerp(previous, next, contact);
                    countedEntry = true;
                    RemainingBombSteps = Mathf.Max(0, RemainingBombSteps - 1);
                    BombStepsChanged?.Invoke(RemainingBombSteps);
                    bool finalHome = enteringTile.IsHome && enteringTile.HomeGoal.CanAccept(this);
                    if (RemainingBombSteps == 0 && !finalHome)
                    {
                        FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.BombBurst,.58f);
                        gameManager.GetComponent<MechanicFeedbackVfx>()?.Emit(FeedbackEffect.Bomb,transform.position,new Color32(255,172,67,255));
                        BombExploded?.Invoke();
                        ReportCrash($"Bomb ran out of steps entering tile {enteringTile.Coordinate}.");
                        yield break;
                    }
                }
                transform.position = next;
                yield return null;
            }

            if (CanContinueRun())
            {
                transform.position = target;
            }
        }

        private float FrontBoundaryDistance(Vector3 boundary, Vector3 direction)
        {
            if (carCollider == null) return Vector3.Dot(transform.position - boundary, direction);
            Transform box = carCollider.transform;
            Vector3 scale = box.lossyScale, half = carCollider.size * .5f;
            float extent = Mathf.Abs(Vector3.Dot(box.right, direction) * scale.x) * half.x +
                Mathf.Abs(Vector3.Dot(box.up, direction) * scale.y) * half.y +
                Mathf.Abs(Vector3.Dot(box.forward, direction) * scale.z) * half.z;
            return Vector3.Dot(box.TransformPoint(carCollider.center) - boundary, direction) + extent;
        }

        private IEnumerator RotateTo(Direction direction)
        {
            Vector3 worldDirection = gridManager.WorldDirection(direction);
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude <= Mathf.Epsilon)
            {
                ReportCrash($"Grid returned no world direction for {direction}.");
                yield break;
            }

            Quaternion from = transform.rotation;
            Quaternion to = Quaternion.LookRotation(worldDirection.normalized, Vector3.up);
            if (turnDuration <= 0f || Quaternion.Angle(from, to) <= 0.01f)
            {
                transform.rotation = to;
                currentDirection = direction;
                yield break;
            }

            float elapsed = 0f;
            while (CanContinueRun() && elapsed < turnDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / turnDuration));
                transform.rotation = Quaternion.Slerp(from, to, t);
                yield return null;
            }

            if (CanContinueRun())
            {
                transform.rotation = to;
                currentDirection = direction;
            }
        }

        private IEnumerator AnimateStartTileRotation(
            Quaternion from,
            Quaternion to,
            float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && gameManager != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                transform.rotation = Quaternion.Slerp(from, to, t);
                yield return null;
            }

            transform.rotation = to;
            startTileRotationRoutine = null;
        }

        private void CompletePendingStartTileRotation()
        {
            if (startTileRotationRoutine == null)
            {
                return;
            }

            StopCoroutine(startTileRotationRoutine);
            startTileRotationRoutine = null;
            transform.rotation = pendingStartRotationTarget;
        }

        private Direction GetClosestDirection(Vector3 worldForward)
        {
            worldForward.y = 0f;
            if (worldForward.sqrMagnitude <= Mathf.Epsilon)
            {
                return Direction.North;
            }

            worldForward.Normalize();
            Direction closest = Direction.North;
            float bestDot = float.NegativeInfinity;

            foreach (Direction direction in DirectionUtility.All)
            {
                Vector3 candidate = gridManager.WorldDirection(direction);
                candidate.y = 0f;
                if (candidate.sqrMagnitude <= Mathf.Epsilon)
                {
                    continue;
                }

                float dot = Vector3.Dot(worldForward, candidate.normalized);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    closest = direction;
                }
            }

            return closest;
        }

        private int GetRelativePriority(Direction direction)
        {
            if (direction == currentDirection)
            {
                return 0;
            }

            if (direction == currentDirection.Right())
            {
                return 1;
            }

            if (direction == currentDirection.Left())
            {
                return 2;
            }

            return 3;
        }

        private int GetVisitCount(RoadTile tile)
        {
            return tile != null && visitCount.TryGetValue(tile, out int count) ? count : 0;
        }

        private void IncrementVisit(RoadTile tile)
        {
            visitCount[tile] = GetVisitCount(tile) + 1;
        }

        private HashSet<Direction> GetUsedExits(RoadTile tile)
        {
            if (!usedExitDirections.TryGetValue(tile, out HashSet<Direction> directions))
            {
                directions = new HashSet<Direction>();
                usedExitDirections.Add(tile, directions);
            }

            return directions;
        }

        private void RecordUsedExit(RoadTile tile, Direction direction)
        {
            GetUsedExits(tile).Add(direction);
        }

        private void RegisterOnCurrentTile()
        {
            if (CurrentTile == null || registeredOnCurrentTile)
            {
                return;
            }

            CurrentTile.RegisterCar();
            registeredOnCurrentTile = true;
        }

        private void UnregisterFromCurrentTile()
        {
            if (CurrentTile == null || !registeredOnCurrentTile)
            {
                return;
            }

            CurrentTile.UnregisterCar();
            registeredOnCurrentTile = false;
        }

        private bool CanContinueRun()
        {
            return runActive && gameManager != null && gameManager.State == GameState.Running;
        }

        private void ReportCrash(string reason)
        {
            movementTargetTile = null;

            if (crashReported)
            {
                return;
            }

            crashReported = true;
            runActive = false;
            movementRoutine = null;
            gameManager.ReportCrash(this, reason);
        }

        private void StopMovementRoutine()
        {
            if (movementRoutine == null)
            {
                return;
            }

            StopCoroutine(movementRoutine);
            movementRoutine = null;
        }

        private void ResolveSelfReferences()
        {
            if (visuals == null) visuals = GetComponent<CarVisualController>();
            if (carCollider == null)
            {
                carCollider = GetComponent<BoxCollider>();
            }

            if (carRenderers == null || carRenderers.Length == 0)
            {
                carRenderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        private void LogInitializationError(string message)
        {
            if (initializationErrorLogged)
            {
                return;
            }

            initializationErrorLogged = true;
            Debug.LogError(message, this);
        }
    }
}

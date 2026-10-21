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

        private readonly Dictionary<RoadTile, int> visitCount = new Dictionary<RoadTile, int>();
        private readonly Dictionary<RoadTile, HashSet<Direction>> usedExitDirections =
            new Dictionary<RoadTile, HashSet<Direction>>();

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

        public Transform SpawnPoint => spawnPoint;
        public BoxCollider CarCollider => carCollider;
        public IReadOnlyList<Renderer> CarRenderers => carRenderers;
        public RoadTile StartTile { get; private set; }
        public RoadTile CurrentTile { get; private set; }
        public bool IsFinished { get; private set; }
        public bool IsRunning => runActive;
        public RoadTile TargetHomeTile =>
            IsRunning &&
            !IsFinished &&
            movementTargetTile != null &&
            movementTargetTile.IsHome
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
            SetPresentationVisible(true);

            movementRoutine = StartCoroutine(MovementLoop());
        }

        public void StopImmediately()
        {
            runActive = false;
            movementTargetTile = null;
            StopMovementRoutine();
        }

        public void ResetToSpawn()
        {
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

            if (CurrentTile != reachedTile || !reachedTile.IsHome || goal.Tile != reachedTile ||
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
                yield return MoveTo(nextCenter);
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

                if (!CurrentTile.IsHome)
                {
                    movementTargetTile = null;
                }

                if (CurrentTile.IsHome)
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
            List<Direction> connected = new List<Direction>(3);
            List<Direction> open = new List<Direction>(3);
            Direction uTurn = currentDirection.Opposite();

            foreach (Direction direction in DirectionUtility.All)
            {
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
            List<Direction> unusedOpen = new List<Direction>(3);
            List<Direction> fallbackUnused = new List<Direction>(3);
            List<Direction> connectedUnused = new List<Direction>(3);

            foreach (Direction direction in DirectionUtility.All)
            {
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
                        neighbour, CurrentTile, out int distance))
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

        private IEnumerator MoveTo(Vector3 target)
        {
            float worldSpeed = moveSpeed * Mathf.Max(0.0001f, gridManager.WorldUnitsPerTile);

            while (CanContinueRun() &&
                   (transform.position - target).sqrMagnitude > PositionEpsilonSqr)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position, target, worldSpeed * Time.deltaTime);
                yield return null;
            }

            if (CanContinueRun())
            {
                transform.position = target;
            }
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

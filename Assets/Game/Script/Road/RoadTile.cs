using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class RoadTile : MonoBehaviour
    {
        private const int NorthBit = 1 << (int)Direction.North;
        private const int EastBit = 1 << (int)Direction.East;
        private const int SouthBit = 1 << (int)Direction.South;
        private const int WestBit = 1 << (int)Direction.West;

        [Header("Road")]
        [SerializeField] private RoadType roadType;
        [SerializeField] private bool isRotatable = true;
        [SerializeField, Range(0, 3)] private int rotationOffsetQuarterTurns;
        [SerializeField, Min(0f)] private float rotationDuration = 0.15f;

        private Vector2Int coordinate;
        private bool hasCoordinate;
        private int occupancyCount;
        private bool isAnimating;
        private bool rotationLocked;
        private Coroutine rotationCoroutine;
        private Quaternion pendingTargetRotation;
        private HomeGoal homeGoal;
        private bool homeStatusInitialized;

        public event Action<RoadTile, float> RotationStarted;

        public RoadType Type => roadType;
        public Vector2Int Coordinate => coordinate;
        public bool HasCoordinate => hasCoordinate;
        public bool IsMechanicLocked { get; private set; }
        public bool IsRotatable => isRotatable && !rotationLocked && !IsMechanicLocked && !IsHome;
        public DoorButtonTile Mechanic { get; private set; }
        internal void SetMechanic(DoorButtonTile value) => Mechanic = value;
        internal void ConfigureMechanicLock(bool locked) => IsMechanicLocked = locked;
        public bool IsAnimating => isAnimating;
        public HomeGoal HomeGoal
        {
            get
            {
                if (!homeStatusInitialized)
                {
                    RefreshHomeStatus();
                }

                return homeGoal;
            }
        }
        public bool IsHome => HomeGoal != null;

        public int OccupancyCount => occupancyCount;
        public bool HasCar => occupancyCount > 0;
        public float RotationDuration => rotationDuration;
        public PortalTile Portal { get; private set; }
        internal void SetPortal(PortalTile portal) => Portal = portal;

        public int RotationQuarterTurns
        {
            get
            {
                var transformQuarterTurns = Mathf.RoundToInt(transform.localEulerAngles.y / 90f);
                return DirectionUtility.NormalizeQuarterTurns(
                    transformQuarterTurns + rotationOffsetQuarterTurns);
            }
        }

        private int BaseOpenings
        {
            get
            {
                switch (roadType)
                {
                    case global::CarJam.RoadType.I:
                        return NorthBit | SouthBit;
                    case global::CarJam.RoadType.L:
                        return NorthBit | EastBit;
                    case global::CarJam.RoadType.T:
                        return NorthBit | EastBit | SouthBit;
                    case global::CarJam.RoadType.Cross:
                        return NorthBit | EastBit | SouthBit | WestBit;
                    default:
                        return 0;
                }
            }
        }

        private void Awake()
        {
            RefreshHomeStatus();
        }

        private void OnValidate()
        {
            rotationOffsetQuarterTurns = DirectionUtility.NormalizeQuarterTurns(
                rotationOffsetQuarterTurns);
            rotationDuration = Mathf.Max(0f, rotationDuration);
            RefreshHomeStatus();
        }

        private void OnTransformChildrenChanged()
        {
            RefreshHomeStatus();
        }

        private void OnDisable()
        {
            if (!isAnimating)
            {
                return;
            }

            if (rotationCoroutine != null)
            {
                StopCoroutine(rotationCoroutine);
            }

            transform.localRotation = pendingTargetRotation;
            rotationCoroutine = null;
            isAnimating = false;
        }

        public bool IsOpen(Direction worldDirection)
        {
            var baseDirection = worldDirection.RotateCounterClockwise(RotationQuarterTurns);
            var directionBit = 1 << (int)baseDirection;
            return (BaseOpenings & directionBit) != 0;
        }

        public IEnumerable<Direction> GetOpenDirections()
        {
            foreach (var direction in DirectionUtility.All)
            {
                if (IsOpen(direction))
                {
                    yield return direction;
                }
            }
        }

        public bool TryRotateClockwise()
        {
            if (!isActiveAndEnabled || !IsRotatable || isAnimating)
            {
                return false;
            }

            var currentEuler = transform.localEulerAngles;
            var currentVisualQuarterTurns = Mathf.RoundToInt(currentEuler.y / 90f);
            var targetYaw = (currentVisualQuarterTurns + 1) * 90f;
            var startRotation = transform.localRotation;
            pendingTargetRotation = Quaternion.Euler(currentEuler.x, targetYaw, currentEuler.z);
            isAnimating = true;

            RotationStarted?.Invoke(this, rotationDuration);

            if (!Application.isPlaying || rotationDuration <= Mathf.Epsilon)
            {
                transform.localRotation = pendingTargetRotation;
                isAnimating = false;
                return true;
            }

            rotationCoroutine = StartCoroutine(
                AnimateRotation(startRotation, pendingTargetRotation, rotationDuration));
            return true;
        }

        public void RegisterCar()
        {
            occupancyCount++;
        }

        internal bool TryConvertToCross(Transform visualTemplate)
        {
            Transform oldArt = transform.Find("TileVisuals");
            if (!isActiveAndEnabled || isAnimating || roadType == RoadType.Cross ||
                IsHome || IsMechanicLocked || Mechanic != null || HasCar || oldArt == null || visualTemplate == null) return false;
            // Keep the tile root: grid, car references, collider and coordinate remain valid.
            Transform newArt = Instantiate(visualTemplate, transform, false);
            newArt.name = "TileVisuals";
            oldArt.name = "PreviousTileVisuals";
            oldArt.gameObject.SetActive(false);
            Destroy(oldArt.gameObject);
            roadType = RoadType.Cross;
            GetComponent<TileVisualFeedback>()?.SetArt(newArt, true);
            return true;
        }

        public void UnregisterCar()
        {
            occupancyCount = Mathf.Max(0, occupancyCount - 1);
        }

        public void ClearOccupancy()
        {
            occupancyCount = 0;
        }

        public void SetRotationLocked(bool locked)
        {
            rotationLocked = locked;
        }

        public void RefreshHomeStatus()
        {
            homeGoal = null;
            homeStatusInitialized = true;

            var homeGoals = GetComponentsInChildren<HomeGoal>(true);
            foreach (var candidate in homeGoals)
            {
                if (candidate == null || candidate.transform == transform)
                {
                    continue;
                }

                homeGoal = candidate;
                break;
            }
        }

        internal void SetCoordinate(Vector2Int value)
        {
            coordinate = value;
            hasCoordinate = true;
        }

        private IEnumerator AnimateRotation(
            Quaternion startRotation,
            Quaternion targetRotation,
            float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var progress = Mathf.Clamp01(elapsed / duration);
                var smoothedProgress = Mathf.SmoothStep(0f, 1f, progress);
                transform.localRotation = Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    smoothedProgress);
                yield return null;
            }

            transform.localRotation = targetRotation;
            rotationCoroutine = null;
            isAnimating = false;
        }
    }
}

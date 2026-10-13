using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCameraAutoFit : MonoBehaviour
    {
        [Header("Level")]
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private GridManager gridManager;

        [Header("Framing")]
        [SerializeField, Min(0f)] private float paddingInCells = 0.5f;

        private Camera targetCamera;
        private int fittedLevelSize = -1;
        private float fittedAspect = -1f;

        private void Awake()
        {
            targetCamera = GetComponent<Camera>();
        }

        private void Start()
        {
            if (!ValidateConfiguration())
            {
                enabled = false;
                return;
            }

            RefitIfNeeded(force: true);
        }

        private void LateUpdate()
        {
            RefitIfNeeded(force: false);
        }

        private bool ValidateConfiguration()
        {
            if (targetCamera == null)
            {
                Debug.LogError("[CarJam] BoardCameraAutoFit requires a Camera component.", this);
                return false;
            }

            if (targetCamera.orthographic)
            {
                Debug.LogError("[CarJam] BoardCameraAutoFit requires a Perspective camera.", this);
                return false;
            }

            if (levelLoader == null || levelLoader.LoadedLevel == null)
            {
                Debug.LogError(
                    "[CarJam] BoardCameraAutoFit needs a LevelLoader with a loaded level.",
                    this);
                return false;
            }

            if (gridManager == null || gridManager.GridRoot == null)
            {
                Debug.LogError(
                    "[CarJam] BoardCameraAutoFit needs a GridManager with a GridRoot.",
                    this);
                return false;
            }

            return true;
        }

        private void RefitIfNeeded(bool force)
        {
            LevelData level = levelLoader.LoadedLevel;
            if (level == null)
            {
                return;
            }

            int levelSize = level.size;
            float aspect = targetCamera.aspect;
            if (!force &&
                levelSize == fittedLevelSize &&
                Mathf.Approximately(aspect, fittedAspect))
            {
                return;
            }

            if (levelSize <= 0 || gridManager.CellSize <= Mathf.Epsilon ||
                aspect <= Mathf.Epsilon)
            {
                return;
            }

            float verticalHalfFovRadians = targetCamera.fieldOfView * Mathf.Deg2Rad * 0.5f;
            float verticalTangent = Mathf.Tan(verticalHalfFovRadians);
            if (verticalTangent <= Mathf.Epsilon)
            {
                return;
            }

            float boardSize = levelSize * gridManager.CellSize;
            float paddedSize = boardSize + 2f * paddingInCells * gridManager.CellSize;
            float halfPaddedSize = paddedSize * 0.5f;

            float horizontalHalfFovRadians = Mathf.Atan(verticalTangent * aspect);
            float verticalDistance = halfPaddedSize / verticalTangent;
            float horizontalDistance = halfPaddedSize / Mathf.Tan(horizontalHalfFovRadians);
            float requiredDistance = Mathf.Max(verticalDistance, horizontalDistance);

            transform.position =
                gridManager.GridRoot.position - transform.forward * requiredDistance;

            fittedLevelSize = levelSize;
            fittedAspect = aspect;
        }
    }
}


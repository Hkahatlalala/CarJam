using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class RockObstacle : MonoBehaviour
    {
        [SerializeField] private RoadTile tile;

        private Collider triggerCollider;
        private bool isConfigured;

        public RoadTile Tile => tile;

        private void Reset()
        {
            ResolveReferences();
        }

        private void Awake()
        {
            ResolveReferences();
            isConfigured = ValidateConfiguration(true);

            if (!isConfigured)
            {
                enabled = false;
            }
        }

        private void OnValidate()
        {
            ResolveReferences();
            isConfigured = ValidateConfiguration(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isConfigured || other == null)
            {
                return;
            }

            CarController car = other.GetComponentInParent<CarController>();
            if (car != null)
            {
                car.ReportRockCollision(this);
            }
        }

        private void ResolveReferences()
        {
            triggerCollider = GetComponent<Collider>();
            tile = transform.parent != null
                ? transform.parent.GetComponentInParent<RoadTile>(true)
                : null;
        }

        private bool ValidateConfiguration(bool logErrors)
        {
            bool valid = true;

            if (tile == null)
            {
                valid = false;
                LogConfigurationError(
                    "RockObstacle must be a child of a GameObject with a RoadTile component.",
                    logErrors);
            }

            if (triggerCollider == null)
            {
                valid = false;
                LogConfigurationError(
                    "RockObstacle requires a Collider on the same GameObject.",
                    logErrors);
            }
            else if (!triggerCollider.isTrigger)
            {
                valid = false;
                LogConfigurationError(
                    "RockObstacle's Collider must have Is Trigger enabled.",
                    logErrors);
            }

            return valid;
        }

        private void LogConfigurationError(string message, bool shouldLog)
        {
            if (shouldLog)
            {
                Debug.LogError($"[{nameof(RockObstacle)}] {message}", this);
            }
        }
    }
}

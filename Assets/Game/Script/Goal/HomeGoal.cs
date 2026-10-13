using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class HomeGoal : MonoBehaviour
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

        public bool TryComplete(CarController car, RoadTile reachedTile)
        {
            if (!isConfigured || car == null || reachedTile == null)
            {
                return false;
            }

            if (reachedTile != tile || car.CurrentTile != tile)
            {
                return false;
            }

            if (!car.IsAtTileCenter(tile))
            {
                return false;
            }

            return car.TryMarkFinishedAtHome(this, reachedTile);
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
                    "HomeGoal must be a child of a GameObject with a RoadTile component.",
                    logErrors);
            }

            if (triggerCollider == null)
            {
                valid = false;
                LogConfigurationError(
                    "HomeGoal requires a Collider on the same GameObject.",
                    logErrors);
            }
            else if (!triggerCollider.isTrigger)
            {
                valid = false;
                LogConfigurationError(
                    "HomeGoal's Collider must have Is Trigger enabled.",
                    logErrors);
            }

            return valid;
        }

        private void LogConfigurationError(string message, bool shouldLog)
        {
            if (shouldLog)
            {
                Debug.LogError($"[{nameof(HomeGoal)}] {message}", this);
            }
        }
    }
}

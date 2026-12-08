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
        private MaterialPropertyBlock colorBlock;
        public int AcceptedColorId { get; private set; } = -1;
        public bool IsShared => AcceptedColorId < 0;

        public bool CanAccept(CarController car) => car != null && (IsShared || car.ColorId == AcceptedColorId);

        public void ConfigureColor(int colorId)
        {
            AcceptedColorId = colorId;
            colorBlock ??= new MaterialPropertyBlock();
            Color color = IsShared ? new Color32(185,197,212,255) : CarVisualController.PaletteColor(colorId);
            colorBlock.SetColor("_BaseColor", color);colorBlock.SetColor("_Color", color);
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                if (renderer.name == "PeachRoof" || renderer.name == "DoorHandle" || renderer.name == "DoorAwning") renderer.SetPropertyBlock(colorBlock);
        }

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
            if (!isConfigured || !CanAccept(car) || reachedTile == null)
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

            bool completed=car.TryMarkFinishedAtHome(this,reachedTile);
            if(completed)
            {
                GetComponent<GoalVisualController>()?.CelebrateArrival();
                FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Arrive,.38f);
            }
            return completed;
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

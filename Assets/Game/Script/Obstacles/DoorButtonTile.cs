using UnityEngine;

namespace CarJam
{
    public enum DoorButtonKind { Lock, Button, Door }

    /// <summary>A permanent road lock or a button/door channel, reset on a new attempt.</summary>
    [DisallowMultipleComponent]
    public sealed class DoorButtonTile : MonoBehaviour
    {
        [SerializeField] private Transform movingPart;
        [SerializeField] private Renderer[] tintedParts;
        [SerializeField] private Material lockBaseMaterial;
        [SerializeField] private Renderer[] glowParts;
        [SerializeField] private Renderer statusLight;
        private GameManager game;
        private RoadTile tile;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private MaterialPropertyBlock paint;
        private float visualProgress;
        public DoorButtonKind Kind { get; private set; }
        public int Id { get; private set; }
        public Color ChannelColor { get; private set; }
        public bool IsActivated { get; private set; }
        public bool IsClosedDoor => Kind == DoorButtonKind.Door && !IsActivated;

        public void Configure(RoadTile road, GameManager owner, DoorButtonKind kind, int id)
        {
            if (game != null) game.StateChanged -= HandleStateChanged;
            tile = road; game = owner; Kind = kind; Id = id;
            if (kind != DoorButtonKind.Lock)
            {
                tile.SetMechanic(this);
                if (kind == DoorButtonKind.Button)
                {
                    float corner = road.Type == RoadType.L ? .28f * (1 - Mathf.Sqrt(.5f)) : 0;
                    transform.localPosition = new Vector3(corner, 0, corner);
                }
            }
            else
            {
                // Recolor only the rounded base; preserve asphalt, curbs and lane markings.
                Transform art = road.transform.Find("TileVisuals/RoundedBase");
                if (art != null && lockBaseMaterial != null && art.TryGetComponent(out Renderer baseRenderer))
                    baseRenderer.sharedMaterial = lockBaseMaterial;
            }
            if (movingPart != null) { restPosition = movingPart.localPosition; restRotation = movingPart.localRotation; }
            if (game != null) game.StateChanged += HandleStateChanged;
            if (kind != DoorButtonKind.Lock) ConfigureChannelColor(Mathf.Max(0, id - 1));
            ResetAttempt();
        }
        private void OnEnable()
        {
            if (game != null) { game.StateChanged -= HandleStateChanged; game.StateChanged += HandleStateChanged; }
        }
        private void OnDisable()
        {
            if (game != null) game.StateChanged -= HandleStateChanged;
        }
        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.Resetting || state == GameState.Planning) ResetAttempt();
        }
        public void Activate(CarController car)
        {
            if (!isActiveAndEnabled || Kind != DoorButtonKind.Button || IsActivated || game == null ||
                game.State != GameState.Running || game.IsPaused || car == null || !car.IsRunning || car.CurrentTile != tile) return;
            IsActivated = true; RefreshColor();
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.ButtonPress,.65f);
            game.GetComponent<MechanicFeedbackVfx>()?.Emit(FeedbackEffect.Button,transform.position+Vector3.up*.2f,ChannelColor);
            foreach (RoadTile road in game.GridManager.Tiles)
                if (road.Mechanic != null && road.Mechanic.Kind == DoorButtonKind.Door && road.Mechanic.Id == Id)
                    road.Mechanic.OpenDoor();
        }
        private void OpenDoor()
        {
            if (IsActivated) return;
            IsActivated = true; RefreshColor();
            FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.BarrierLift,.45f);
            game?.GetComponent<MechanicFeedbackVfx>()?.Emit(FeedbackEffect.Barrier,transform.TransformPoint(new Vector3(-.35f,.47f,0)),ChannelColor);
        }
        private void ResetAttempt()
        {
            IsActivated = false; visualProgress = 0;
            if (movingPart != null) { movingPart.localPosition = restPosition; movingPart.localRotation = restRotation; }
            RefreshColor();
        }
        private void RefreshColor()
        {
            if (paint == null) paint = new MaterialPropertyBlock();
            Color channel = Kind == DoorButtonKind.Lock ? Color.white : ChannelColor;
            Color color = Kind == DoorButtonKind.Button && IsActivated ? new Color32(61, 66, 76, 255) : channel;
            if (tintedParts != null) foreach (Renderer part in tintedParts)
                Paint(part, color, Kind == DoorButtonKind.Button && !IsActivated ? color * .22f : Color.black);
            if (glowParts != null) foreach (Renderer part in glowParts)
            {
                if (part == null) continue;
                part.enabled = !IsActivated;
                Paint(part, channel, Color.black);
            }
            if (statusLight != null) Paint(statusLight, IsActivated ? new Color32(84, 232, 124, 255) : new Color32(255, 77, 69, 255), Color.black);
        }
        private void Paint(Renderer part, Color color, Color emission)
        {
            if (part == null) return;
            part.GetPropertyBlock(paint); paint.SetColor("_BaseColor", color); paint.SetColor("_Color", color);
            paint.SetColor("_EmissionColor", emission); part.SetPropertyBlock(paint);
        }
        private void Update()
        {
            if (game == null || game.IsPaused || movingPart == null || Kind == DoorButtonKind.Lock) return;
            visualProgress = Mathf.MoveTowards(visualProgress, IsActivated ? 1 : 0, Time.deltaTime / (Kind == DoorButtonKind.Door ? .28f : .18f));
            float eased = Mathf.SmoothStep(0, 1, visualProgress);
            if (Kind == DoorButtonKind.Door)
                movingPart.localRotation = restRotation * Quaternion.Euler(0, 0, 90f * eased);
            else
                movingPart.localPosition = restPosition - Vector3.up * (.045f * eased);
        }

        // A level assigns sorted channel ranks so sparse IDs cannot repeat modulo palette size.
        public void ConfigureChannelColor(int index)
        {
            index = Mathf.Max(0, index);
            Color32[] palette = { new Color32(54,117,221,255), new Color32(255,194,42,255),
                new Color32(250,106,75,255), new Color32(151,104,229,255),
                new Color32(61,188,110,255), new Color32(238,95,163,255),
                new Color32(35,194,207,255), new Color32(248,135,46,255) };
            ChannelColor = index < palette.Length ? palette[index] : Color.HSVToRGB(Mathf.Repeat(.12f + index * .61803399f, 1), .75f, .85f);
            RefreshColor();
        }
    }
}

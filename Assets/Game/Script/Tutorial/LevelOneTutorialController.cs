using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    public enum TutorialPhase
    {
        Inactive,
        RotateTile,
        RotatingTile,
        ExplainTimer,
        PressRun,
        Running,
        Completed
    }

    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class LevelOneTutorialController : MonoBehaviour, IGameplayInputGate
    {
        [SerializeField] private TutorialView view;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private AudioSettingsPanel settings;
        [SerializeField] private Button runButton;
        [SerializeField] private RectTransform timerTarget;
        [SerializeField] private TutorialDefinition definition;

        private LevelData observedLevel;
        private RoadTile targetTile;
        private bool ownsPause;
        private bool pendingPauseRelease;
        private bool runWasInteractable;
        private bool ownsRunButton;
        private readonly Vector3[] corners = new Vector3[4];

        public TutorialPhase CurrentPhase { get; private set; } = TutorialPhase.Inactive;
        public bool AllowsRun => CurrentPhase == TutorialPhase.PressRun && !SettingsOpen;
        private bool SettingsOpen => settings != null && settings.IsOpen;
        private bool IsGuiding => CurrentPhase == TutorialPhase.RotateTile ||
            CurrentPhase == TutorialPhase.RotatingTile || CurrentPhase == TutorialPhase.ExplainTimer ||
            CurrentPhase == TutorialPhase.PressRun;

        private void OnEnable()
        {
            if (view != null)
            {
                view.TargetPressed += HandleTargetPressed;
                view.ContinuePressed += HandleContinuePressed;
                view.Hide();
            }
            if (gameManager != null) gameManager.StateChanged += HandleStateChanged;
        }

        private void Start()
        {
            CheckLoadedLevel();
        }

        private void LateUpdate()
        {
            if (pendingPauseRelease && !SettingsOpen) ReleaseOwnedPause();
            CheckLoadedLevel();
            if (!IsGuiding) return;
            if (SettingsOpen)
            {
                view.SetVisible(false);
                return;
            }
            if (targetTile == null || gameManager == null)
            {
                AbandonTutorial("The tutorial target is no longer available.");
                return;
            }
            if (CurrentPhase == TutorialPhase.RotatingTile && !targetTile.IsAnimating)
            {
                if (targetTile.RotationQuarterTurns != definition.TargetQuarterTurns)
                {
                    AbandonTutorial("The highlighted road did not reach its expected rotation.");
                    return;
                }
                CurrentPhase = TutorialPhase.ExplainTimer;
                AcquirePause();
            }
            RefreshPresentation();
        }

        private void CheckLoadedLevel()
        {
            if (levelLoader == null || levelLoader.LoadedLevel == null) return;
            if (ReferenceEquals(observedLevel, levelLoader.LoadedLevel)) return;
            Cleanup();
            observedLevel = levelLoader.LoadedLevel;
            CurrentPhase = TutorialPhase.Inactive;
            if (levelLoader.CurrentLevelIndex != 0 || observedLevel.level != 1 ||
                !observedLevel.tutorial || TutorialProgress.IsCompleted) return;

            if (definition == null || definition.LevelNumber != 1 || view == null ||
                view.CanvasRect == null || gameManager == null || runButton == null || timerTarget == null ||
                Camera.main == null || gameManager.GridManager == null || !gameManager.GridManager.IsBuilt)
            {
                AbandonTutorial("Level 1 tutorial references are incomplete; normal gameplay remains available.");
                return;
            }

            targetTile = gameManager.GridManager.GetTile(definition.TargetCoordinate);
            if (targetTile == null || targetTile.Type != definition.TargetRoadType ||
                !targetTile.IsRotatable || targetTile.IsAnimating ||
                targetTile.RotationQuarterTurns != definition.InitialQuarterTurns ||
                (definition.InitialQuarterTurns + 1) % 4 != definition.TargetQuarterTurns ||
                gameManager.State != GameState.Planning)
            {
                AbandonTutorial("Level 1 tutorial target does not match its definition; normal gameplay remains available.");
                return;
            }

            gameManager.InputGate = this;
            runWasInteractable = runButton.interactable;
            ownsRunButton = true;
            runButton.interactable = false;
            CurrentPhase = TutorialPhase.RotateTile;
            AcquirePause();
            RefreshPresentation();
        }

        public bool AllowsRotation(RoadTile tile)
        {
            return CurrentPhase == TutorialPhase.RotateTile && !SettingsOpen && tile != null &&
                tile == targetTile && !tile.IsAnimating &&
                tile.RotationQuarterTurns == definition.InitialQuarterTurns;
        }

        private void HandleTargetPressed()
        {
            if (!AllowsRotation(targetTile) || gameManager == null) return;
            ReleaseOwnedPause();
            if (!gameManager.TryRotateTile(targetTile))
            {
                AcquirePause();
                return;
            }
            CurrentPhase = TutorialPhase.RotatingTile;
            RefreshPresentation();
        }

        private void HandleContinuePressed()
        {
            if (CurrentPhase != TutorialPhase.ExplainTimer || SettingsOpen) return;
            FMODAudioManager.Instance?.PlayClick();
            CurrentPhase = TutorialPhase.PressRun;
            ReleaseOwnedPause();
            if (runButton != null) runButton.interactable = true;
            RefreshPresentation();
        }

        private void HandleStateChanged(GameState state)
        {
            if (levelLoader == null || levelLoader.CurrentLevelIndex != 0) return;
            if (state == GameState.Running && IsGuiding)
            {
                CurrentPhase = TutorialPhase.Running;
                Cleanup();
            }
            else if (state == GameState.Won)
            {
                TutorialProgress.MarkCompleted();
                CurrentPhase = TutorialPhase.Completed;
                Cleanup();
            }
            else if (state == GameState.Lost)
            {
                CurrentPhase = TutorialPhase.Inactive;
                Cleanup();
            }
        }

        public void RefreshPresentation()
        {
            if (view == null || !IsGuiding) return;
            if (SettingsOpen)
            {
                view.SetVisible(false);
                return;
            }
            switch (CurrentPhase)
            {
                case TutorialPhase.RotateTile:
                case TutorialPhase.RotatingTile:
                    view.Present(definition.RotatePrompt, false, GetTileRect(), false,
                        CurrentPhase == TutorialPhase.RotateTile);
                    break;
                case TutorialPhase.ExplainTimer:
                    view.Present(definition.TimerPrompt, true, GetUiRect(timerTarget), false);
                    break;
                case TutorialPhase.PressRun:
                    view.Present(definition.RunPrompt, false, GetUiRect(runButton.transform as RectTransform), true);
                    break;
            }
        }

        private Rect GetTileRect()
        {
            Camera camera = Camera.main;
            if (camera == null || targetTile == null) return new Rect(-50f, -50f, 100f, 100f);
            float half = gameManager.GridManager.CellSize * 0.5f;
            Vector3 center = targetTile.transform.position;
            corners[0] = center + new Vector3(-half, 0.03f, -half);
            corners[1] = center + new Vector3(-half, 0.03f, half);
            corners[2] = center + new Vector3(half, 0.03f, half);
            corners[3] = center + new Vector3(half, 0.03f, -half);
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 local = WorldToCanvas(camera, corners[i]);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private Vector2 WorldToCanvas(Camera sourceCamera, Vector3 position)
        {
            Vector3 viewport = sourceCamera.WorldToViewportPoint(position);
            Vector2 normalized = new Vector2(
                sourceCamera.rect.x + viewport.x * sourceCamera.rect.width,
                sourceCamera.rect.y + viewport.y * sourceCamera.rect.height);
            Canvas canvas = view.CanvasRect.GetComponentInParent<Canvas>().rootCanvas;
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                Rect rect = view.CanvasRect.rect;
                return new Vector2(rect.xMin + normalized.x * rect.width,
                    rect.yMin + normalized.y * rect.height);
            }
            Camera canvasCamera = canvas.worldCamera != null ? canvas.worldCamera : sourceCamera;
            Vector2 outputSize = canvasCamera.targetTexture != null
                ? new Vector2(canvasCamera.targetTexture.width, canvasCamera.targetTexture.height)
                : new Vector2(Screen.width, Screen.height);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view.CanvasRect,
                Vector2.Scale(normalized, outputSize), canvasCamera, out Vector2 localPoint);
            return localPoint;
        }

        private Rect GetUiRect(RectTransform target)
        {
            if (target == null) return new Rect(-50f, -50f, 100f, 100f);
            target.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 local = view.CanvasRect.InverseTransformPoint(corners[i]);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void AcquirePause()
        {
            if (gameManager == null || gameManager.IsPaused) return;
            gameManager.SetPaused(true);
            ownsPause = true;
            pendingPauseRelease = false;
        }

        private void ReleaseOwnedPause(bool force = false)
        {
            if (!ownsPause) return;
            if (!force && SettingsOpen)
            {
                pendingPauseRelease = true;
                return;
            }
            if (gameManager != null) gameManager.SetPaused(false);
            ownsPause = false;
            pendingPauseRelease = false;
        }

        private void AbandonTutorial(string reason)
        {
            Cleanup();
            CurrentPhase = TutorialPhase.Inactive;
            Debug.LogWarning($"[CarJam][Tutorial] {reason}", this);
        }

        private void Cleanup()
        {
            if (gameManager != null && ReferenceEquals(gameManager.InputGate, this)) gameManager.InputGate = null;
            ReleaseOwnedPause();
            if (ownsRunButton && runButton != null)
                runButton.interactable = runWasInteractable &&
                    (gameManager == null || gameManager.State == GameState.Planning);
            ownsRunButton = false;
            targetTile = null;
            if (view != null) view.Hide();
        }

        private void OnDisable()
        {
            if (view != null)
            {
                view.TargetPressed -= HandleTargetPressed;
                view.ContinuePressed -= HandleContinuePressed;
            }
            if (gameManager != null) gameManager.StateChanged -= HandleStateChanged;
            Cleanup();
            ReleaseOwnedPause(force: true);
        }
    }
}

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent, RequireComponent(typeof(GameManager))]
    public sealed class BigRoadBooster : MonoBehaviour
    {
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text countLabel;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject roadIcon;
        [SerializeField] private GameObject hintCard;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private Material selectionMaterial;

        private static readonly Color ReadyColor = new Color32(255, 205, 87, 255);
        private static readonly Color SelectedColor = new Color32(255, 170, 66, 255);
        private static readonly Color LockedColor = new Color32(208, 218, 226, 255);
        private GameManager game;
        private LevelData observedLevel;
        private GameObject highlights;
        private Mesh highlightMesh;
        private Material highlightMaterial;
        private float messageUntil;
        private float nextHighlightUpdate;
        public bool IsArmed { get; private set; }
        public bool CanSelect => game != null && levelLoader != null && levelLoader.LoadedLevel != null &&
            !game.IsPaused && game.InputGate == null &&
            !(game.GetComponent<ShowLineBooster>()?.IsApplying ?? false) &&
            (game.State == GameState.Planning || game.State == GameState.Running);

        private void Awake() => game = GetComponent<GameManager>();
        private void OnEnable()
        {
            if (game == null) game = GetComponent<GameManager>();
            game.StateChanged += HandleStateChanged;
            if (button != null) button.onClick.AddListener(ToggleSelection);
        }
        private void OnDisable()
        {
            if (game != null) game.StateChanged -= HandleStateChanged;
            if (button != null) button.onClick.RemoveListener(ToggleSelection);
            CancelSelection();
        }
        private void OnDestroy()
        {
            if (highlightMesh != null) Destroy(highlightMesh);
            if (highlightMaterial != null) Destroy(highlightMaterial);
        }
        private void Update()
        {
            LevelData loaded = levelLoader != null ? levelLoader.LoadedLevel : null;
            if (!ReferenceEquals(observedLevel, loaded))
            {
                CancelSelection();
                observedLevel = loaded;
                if (loaded != null)
                {
                    bool wasUnlocked = BoosterInventory.IsBigRoadUnlocked;
                    BoosterInventory.EnsureUnlocked(levelLoader.CurrentLevelIndex + 1);
                    if (!wasUnlocked && BoosterInventory.IsBigRoadUnlocked)
                        ShowMessage("BIG ROAD unlocked! Tap the yellow booster");
                }
            }
            if (IsArmed && (!CanSelect || BoosterInventory.BigRoadCount <= 0)) CancelSelection();
            if (IsArmed && Time.unscaledTime >= nextHighlightUpdate) RefreshHighlights();
            RefreshView();
        }
        private void HandleStateChanged(GameState state) => CancelSelection();

        public void ToggleSelection()
        {
            if (IsArmed) { CancelSelection(); return; }
            if (!CanSelect || !BoosterInventory.IsBigRoadUnlocked) return;
            if (BoosterInventory.BigRoadCount <= 0) { ShowMessage("No Big Road left"); return; }
            game.GetComponent<ShowLineBooster>()?.CancelSelection();
            IsArmed = true;
            ShowMessage("Choose a road  -  tap booster again to cancel");
            RefreshHighlights();
            RefreshView();
        }

        public void CancelSelection()
        {
            IsArmed = false;
            messageUntil = 0f;
            if (highlights != null) highlights.SetActive(false);
            if (hintCard != null) hintCard.SetActive(false);
            RefreshView();
        }

        public bool IsValidTarget(RoadTile tile)
        {
            return CanSelect && tile != null && tile.isActiveAndEnabled && tile.HasCoordinate &&
                game.GridManager != null && game.GridManager.GetTile(tile.Coordinate) == tile &&
                tile.Type != RoadType.Cross && !tile.IsAnimating && !tile.IsHome && !tile.IsMechanicLocked && tile.Mechanic == null && tile.Portal == null && !tile.HasCar &&
                tile.GetComponentInChildren<RockObstacle>(true) == null;
        }

        public bool TryApply(RoadTile tile)
        {
            if (!IsArmed || !CanSelect || !BoosterInventory.IsBigRoadUnlocked ||
                BoosterInventory.BigRoadCount <= 0) return false;
            if (!IsValidTarget(tile))
            {
                ShowMessage("Choose an empty I, L or T road");
                return false;
            }
            Transform template = levelLoader.CrossRoadVisualTemplate;
            if (template == null || !tile.TryConvertToCross(template))
            {
                ShowMessage("This road cannot be changed");
                return false;
            }
            BoosterInventory.TrySpendBigRoad();
            game.GetComponent<ShowLineBooster>()?.ClearPreview();
            game.NotifyBoosterApplied();
            CancelSelection();
            ShowMessage("BIG ROAD!  Four ways open");
            if (!GameSfx.Play(GameSfx.BigRoad, .8f)) FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Arrive, .7f);
            RefreshView();
            return true;
        }

        private void ShowMessage(string text)
        {
            if (hintLabel != null) hintLabel.text = text;
            messageUntil = Time.unscaledTime + 2.5f;
            if (hintCard != null) hintCard.SetActive(true);
        }
        private void RefreshView()
        {
            bool unlocked = BoosterInventory.IsBigRoadUnlocked;
            if (lockIcon != null) lockIcon.SetActive(!unlocked);
            if (roadIcon != null) roadIcon.SetActive(unlocked);
            if (countLabel != null) countLabel.text = unlocked ? "x" + BoosterInventory.BigRoadCount : "LV " + BoosterInventory.BigRoadUnlockLevel;
            // The empty slot remains tappable so it can explain why it cannot be armed.
            if (button != null)
            {
                bool active = CanSelect && unlocked;
                if (button.interactable != active) button.interactable = active;
                Color face = !unlocked || BoosterInventory.BigRoadCount == 0 ? LockedColor : IsArmed ? SelectedColor : ReadyColor;
                if (button.targetGraphic.color != face) button.targetGraphic.color = face;
            }
            if (hintCard != null) hintCard.SetActive(CanSelect && (IsArmed || Time.unscaledTime < messageUntil));
        }

        private void RefreshHighlights()
        {
            nextHighlightUpdate = Time.unscaledTime + .1f;
            if (game.GridManager == null) return;
            if (highlights == null)
            {
                if (selectionMaterial == null) return;
                highlightMaterial = new Material(selectionMaterial) { name = "Big Road selection" };
                highlights = new GameObject("BigRoadTargets", typeof(MeshFilter), typeof(MeshRenderer));
                highlights.layer = 2;
                highlights.transform.SetParent(transform, false);
                highlightMesh = new Mesh { name = "Big Road target outlines" };
                highlightMesh.MarkDynamic();
                highlights.GetComponent<MeshFilter>().sharedMesh = highlightMesh;
                var renderer = highlights.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = highlightMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            highlights.SetActive(true);
            vertices.Clear(); triangles.Clear();
            foreach (RoadTile tile in game.GridManager.Tiles)
            {
                if (!IsValidTarget(tile)) continue;
                int first = vertices.Count;
                // Rounded flat rings sit just above the tile and never take part in input or fitting.
                for (int corner = 0; corner < 4; corner++)
                for (int step = 0; step <= 4; step++)
                {
                    float angle = (corner * 90f + step * 22.5f) * Mathf.Deg2Rad;
                    var centre = new Vector3(corner == 0 || corner == 3 ? .37f : -.37f, .125f,
                        corner < 2 ? .37f : -.37f);
                    var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    vertices.Add(highlights.transform.InverseTransformPoint(tile.transform.TransformPoint(centre + radial * .115f)));
                    vertices.Add(highlights.transform.InverseTransformPoint(tile.transform.TransformPoint(centre + radial * .067f)));
                }
                const int points = 20;
                for (int i = 0; i < points; i++)
                {
                    int a = first + i * 2, b = first + ((i + 1) % points) * 2;
                    triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                    triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
                }
            }
            highlightMesh.Clear(); highlightMesh.SetVertices(vertices); highlightMesh.SetTriangles(triangles, 0);
            highlightMesh.RecalculateBounds();
        }
        private readonly List<Vector3> vertices = new List<Vector3>(400);
        private readonly List<int> triangles = new List<int>(1200);
    }
}

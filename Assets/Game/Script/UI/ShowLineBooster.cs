using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent, RequireComponent(typeof(GameManager))]
    public sealed class ShowLineBooster : MonoBehaviour
    {
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text countLabel;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject routeIcon;
        [SerializeField] private GameObject hintCard;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private Material routeMaterial;
        private GameManager game;
        private LevelData observedLevel;
        private readonly List<RoadTile> observedTiles = new List<RoadTile>();
        private readonly List<Vector3> points = new List<Vector3>();
        private GameObject pathView;
        private Material pathOutline, pathFill;
        private Mesh arrowMesh;
        private Coroutine applyRoutine;
        private CarController selectedCar;
        private float messageUntil;
        public bool IsArmed { get; private set; }
        public bool IsApplying => applyRoutine != null;
        public bool HasPreview => pathView != null && pathView.activeSelf;
        public bool CanSelect => CanSelectSoon && !AnyRotation();
        // Same as CanSelect but ignores the short tile-rotation animation, so the button does not
        // flash disabled (dark) every time a tile turns. A tap during a rotation is simply ignored.
        private bool CanSelectSoon => game != null && levelLoader != null && levelLoader.LoadedLevel != null &&
            game.State == GameState.Planning && !game.IsPaused && game.InputGate == null && !IsApplying;

        private void Awake() => game = GetComponent<GameManager>();
        private void OnEnable()
        {
            if (game == null) game = GetComponent<GameManager>();
            game.StateChanged += StateChanged;
            if (button != null) button.onClick.AddListener(ToggleSelection);
        }
        private void OnDisable()
        {
            if (game != null) game.StateChanged -= StateChanged;
            if (button != null) button.onClick.RemoveListener(ToggleSelection);
            if (applyRoutine != null) StopCoroutine(applyRoutine);
            applyRoutine = null;
            foreach (RoadTile tile in observedTiles) if (tile != null) tile.RotationStarted -= TileRotated;
            observedTiles.Clear(); CancelSelection(); ClearPreview();
        }
        private void OnDestroy()
        {
            if (pathOutline != null) Destroy(pathOutline);
            if (pathFill != null) Destroy(pathFill);
            if (arrowMesh != null) Destroy(arrowMesh);
        }
        private void Update()
        {
            LevelData loaded = levelLoader != null ? levelLoader.LoadedLevel : null;
            if (!ReferenceEquals(observedLevel, loaded))
            {
                if (applyRoutine != null) StopCoroutine(applyRoutine);
                applyRoutine = null; CancelSelection(); ClearPreview(); observedLevel = loaded;
                foreach (RoadTile tile in observedTiles) if (tile != null) tile.RotationStarted -= TileRotated;
                observedTiles.Clear();
                if (loaded != null)
                {
                    BoosterInventory.EnsureUnlocked(levelLoader.CurrentLevelIndex + 1);
                    foreach (RoadTile tile in game.GridManager.Tiles)
                    {
                        observedTiles.Add(tile); tile.RotationStarted += TileRotated;
                    }
                }
            }
            if (IsArmed && (!CanSelectSoon || BoosterInventory.ShowLineCount <= 0)) CancelSelection();
            if (selectedCar != null && selectedCar.IsFinished) ClearPreview();
            RefreshView();
        }
        private bool AnyRotation()
        {
            if (game?.GridManager == null) return false;
            foreach (RoadTile tile in game.GridManager.Tiles) if (tile.IsAnimating) return true;
            return false;
        }
        private void TileRotated(RoadTile tile, float duration) { if (!IsApplying) ClearPreview(); }
        private void StateChanged(GameState state)
        {
            CancelSelection();
            if (state == GameState.Resetting || state == GameState.Won || state == GameState.Lost)
            {
                if (applyRoutine != null) StopCoroutine(applyRoutine);
                applyRoutine = null; ClearPreview();
            }
        }
        public void ToggleSelection()
        {
            if (IsArmed) { CancelSelection(); return; }
            if (!CanSelect || !BoosterInventory.IsShowLineUnlocked) return;
            if (BoosterInventory.ShowLineCount <= 0) { Message("No Show Line left"); return; }
            game.GetComponent<BigRoadBooster>()?.CancelSelection();
            ClearPreview(); IsArmed = true;
            Message("SHOW LINE  -  Choose a car"); RefreshView();
        }
        public void CancelSelection()
        {
            IsArmed = false; messageUntil = 0;
            if (hintCard != null) hintCard.SetActive(false);
            RefreshView();
        }
        public bool TryApply(CarController car)
        {
            if (!IsArmed || !CanSelect || !BoosterInventory.IsShowLineUnlocked || BoosterInventory.ShowLineCount <= 0) return false;
            if (car == null || car.IsFinished || car.StartTile == null || car.CurrentTile != car.StartTile)
            { Message("Tap the car you want to guide"); return false; }
            if (!ShowLineRoutePlanner.TryFind(game, car, out ShowLineRoutePlanner.Plan plan))
            { Message("No safe route found  -  no booster used"); return false; }
            if (!BoosterInventory.TrySpendShowLine()) return false;
            IsArmed = false; selectedCar = car;
            game.NotifyBoosterApplied();
            // Defer the first rotation until the coroutine handle exists; its events must not clear our own preview.
            applyRoutine = StartCoroutine(Apply(plan));
            Message("Setting this car's route..."); RefreshView();
            return true;
        }
        private IEnumerator Apply(ShowLineRoutePlanner.Plan plan)
        {
            yield return null;
            for (int round = 0; round < 3; round++)
            {
                foreach (var entry in plan.ClockwiseTurns)
                    if (entry.Value > round && entry.Key != null) entry.Key.TryRotateClockwise();
                while (AnyRotation()) yield return null;
                // Let the selected car finish following its start tile's matching rotation as well.
                yield return null;
            }
            DrawRoute(plan.Tiles); applyRoutine = null;
            Message("Route set!  Check the other cars too");
            if (!GameSfx.Play(GameSfx.ShowLine, .8f)) FMODAudioManager.Instance?.PlayFeedback(FeedbackCue.Arrive, .7f);
        }
        private void Message(string text)
        {
            if (hintLabel != null) hintLabel.text = text;
            messageUntil = Time.unscaledTime + 3f;
            RefreshView();
        }
        private void RefreshView()
        {
            bool unlocked = BoosterInventory.IsShowLineUnlocked;
            if (lockIcon != null) lockIcon.SetActive(!unlocked);
            if (routeIcon != null) routeIcon.SetActive(unlocked);
            if (countLabel != null) countLabel.text = unlocked ? "x" + BoosterInventory.ShowLineCount : "LV " + BoosterInventory.ShowLineUnlockLevel;
            if (button != null)
            {
                bool active = CanSelectSoon && unlocked;
                if (button.interactable != active) button.interactable = active;
                button.targetGraphic.color = !unlocked || BoosterInventory.ShowLineCount == 0
                    ? new Color32(208, 218, 226, 255) : IsArmed ? new Color32(174, 139, 247, 255) : new Color32(206, 183, 255, 255);
            }
            if (hintCard != null) hintCard.SetActive(game != null && !game.IsPaused && game.State == GameState.Planning &&
                (IsArmed || IsApplying || Time.unscaledTime < messageUntil));
        }
        public void ClearPreview()
        {
            if (pathView != null) pathView.SetActive(false);
            selectedCar = null;
        }

        private void DrawRoute(IReadOnlyList<RoadTile> route)
        {
            if (routeMaterial == null || route.Count < 2) return;
            if (pathView != null) Destroy(pathView);
            if (arrowMesh != null) Destroy(arrowMesh);
            if (pathOutline == null)
            {
                pathOutline = new Material(routeMaterial) { name = "Show Line outline" };
                pathFill = new Material(routeMaterial) { name = "Show Line fill" };
                pathOutline.SetColor("_BaseColor", new Color32(255, 252, 223, 255));
                pathFill.SetColor("_BaseColor", new Color32(255, 192, 50, 255));
            }
            float unit = game.GridManager.WorldUnitsPerTile;
            Vector3 Centre(int i) => route[i].transform.position + Vector3.up * (.16f * unit);
            pathView = new GameObject("ShowLineRoute"); pathView.layer = 2; pathView.transform.SetParent(transform, false);
            bool Warp(int i) => route[i].Portal != null && route[i].Portal.IsEntrance &&
                route[i].Portal.Destination != null && route[i].Portal.Destination.Tile == route[i + 1];
            for (int begin = 0; begin < route.Count;)
            {
                int end = begin;
                while (end + 1 < route.Count && !Warp(end)) end++;
                if (end > begin)
                {
                    points.Clear(); points.Add(Centre(begin));
                    for (int i = begin + 1; i < end; i++)
                    {
                        Vector3 centre = Centre(i);
                        Vector3 a = Vector3.Lerp(centre, Centre(i - 1), .25f);
                        Vector3 b = Vector3.Lerp(centre, Centre(i + 1), .25f);
                        points.Add(a);
                        for (int step = 1; step <= 8; step++)
                        {
                            float t = step / 8f;
                            points.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * centre + t * t * b);
                        }
                    }
                    points.Add(Centre(end));
                    Line("Outline" + begin, pathOutline, .095f * unit, 0);
                    Line("Gold" + begin, pathFill, .052f * unit, .003f * unit);
                }
                begin = end + 1;
            }
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            for (int i = 0; i < route.Count - 1; i++)
            {
                if (Warp(i)) continue;
                Vector3 forward = (Centre(i + 1) - Centre(i)).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                Vector3 centre = Vector3.Lerp(Centre(i), Centre(i + 1), .52f) + Vector3.up * (.007f * unit);
                int first = vertices.Count;
                vertices.Add(pathView.transform.InverseTransformPoint(centre + forward * (.13f * unit)));
                vertices.Add(pathView.transform.InverseTransformPoint(centre - forward * (.09f * unit) + side * (.12f * unit)));
                vertices.Add(pathView.transform.InverseTransformPoint(centre - forward * (.09f * unit) - side * (.12f * unit)));
                triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            }
            arrowMesh = new Mesh { name = "Show Line direction arrows" }; arrowMesh.SetVertices(vertices); arrowMesh.SetTriangles(triangles, 0); arrowMesh.RecalculateBounds();
            var arrows = new GameObject("Arrows", typeof(MeshFilter), typeof(MeshRenderer)); arrows.layer = 2; arrows.transform.SetParent(pathView.transform, false);
            arrows.GetComponent<MeshFilter>().sharedMesh = arrowMesh;
            var renderer = arrows.GetComponent<MeshRenderer>(); renderer.sharedMaterial = pathFill; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            void Line(string name, Material material, float width, float elevation)
            {
                var child = new GameObject(name); child.layer = 2; child.transform.SetParent(pathView.transform, false);
                var line = child.AddComponent<LineRenderer>(); line.sharedMaterial = material;
                line.useWorldSpace = true; line.alignment = LineAlignment.TransformZ;
                child.transform.rotation = Quaternion.Euler(90, 0, 0);
                line.widthMultiplier = width; line.numCapVertices = 6; line.numCornerVertices = 4;
                line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
                line.positionCount = points.Count;
                for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i] + Vector3.up * elevation);
            }
        }
    }
}

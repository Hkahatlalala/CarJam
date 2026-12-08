using UnityEngine;

namespace CarJam
{
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class BoardCameraAutoFit : MonoBehaviour
    {
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private GridManager gridManager;
        [SerializeField, Min(0f)] private float paddingInCells = .03f;
        [SerializeField, Range(.3f, 1f)] private float availableHeight = .65f;
        [SerializeField, Range(30f, 65f)] private float elevation = 42f;
        private Camera targetCamera;
        private Canvas canvas;
        private RectTransform header, footer;
        private readonly Vector3[] corners = new Vector3[4];
        private LevelData fittedLevel;
        private float fittedAspect = -1f;
        private Rect fittedSafe, fittedCanvas;
        public Bounds BoardBounds { get; private set; }
        public Rect FreeViewport { get; private set; }

        private void Awake()
        {
            targetCamera = GetComponent<Camera>();
            targetCamera.orthographic = true;
            transform.rotation = Quaternion.Euler(elevation, 0f, 0f);
        }
        private void Start()
        {
            if (levelLoader == null || gridManager == null || gridManager.GridRoot == null)
            {
                Debug.LogError("[CarJam] BoardCameraAutoFit needs level and grid references.", this);
                enabled = false;
                return;
            }
            GameObject canvasObject = GameObject.Find("Canvas");
            canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : FindFirstObjectByType<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            if (canvas != null)
            {
                header = canvas.transform.Find("SafeArea/GameplayHUD/Header") as RectTransform;
                footer = canvas.transform.Find("SafeArea/GameplayHUD/Footer") as RectTransform;
            }
            Refit(true);
        }
        private void LateUpdate() => Refit(false);
        public void RefreshFraming() => Refit(true);
        private void Refit(bool force)
        {
            if (targetCamera == null || levelLoader == null || gridManager == null ||
                gridManager.GridRoot == null || levelLoader.LoadedLevel == null) return;
            float aspect = targetCamera.aspect;
            Rect canvasRect = canvas != null ? ((RectTransform)canvas.transform).rect : default;
            if (!force && fittedLevel == levelLoader.LoadedLevel && Mathf.Approximately(aspect, fittedAspect)
                && fittedSafe == Screen.safeArea && fittedCanvas == canvasRect) return;
            if (aspect <= 0f || levelLoader.LoadedLevel.size <= 0) return;
            Canvas.ForceUpdateCanvases();
            targetCamera.orthographic = true;
            // Unity's North is +Z; the HTML5 reference uses -Z. Preserve screen directions.
            transform.rotation = Quaternion.Euler(elevation, 0f, 0f);
            Bounds bounds = CalculateBounds();
            BoardBounds = bounds;
            FreeViewport = CalculateFreeViewport();
            Vector3 min = Vector3.one * float.PositiveInfinity, max = Vector3.one * float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                Vector3 relative = Vector3.Scale(bounds.extents, new Vector3(
                    (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 projected = new Vector3(Vector3.Dot(relative, transform.right),
                    Vector3.Dot(relative, transform.up), Vector3.Dot(relative, transform.forward));
                min = Vector3.Min(min, projected); max = Vector3.Max(max, projected);
            }
            float halfHeight = Mathf.Max((max.y-min.y)/(2f*FreeViewport.height),
                (max.x-min.x)/(2f*aspect*FreeViewport.width));
            targetCamera.orthographicSize = Mathf.Max(.5f, halfHeight);
            Vector3 center = bounds.center + transform.right*((min.x+max.x)*.5f) + transform.up*((min.y+max.y)*.5f);
            center -= transform.right*((FreeViewport.center.x-.5f)*2f*halfHeight*aspect);
            center -= transform.up*((FreeViewport.center.y-.5f)*2f*halfHeight);
            float distance = Mathf.Max(10f, bounds.size.magnitude*2f);
            transform.position = center-transform.forward*distance;
            targetCamera.nearClipPlane = .1f;
            targetCamera.farClipPlane = distance+bounds.size.magnitude+20f;
            fittedLevel = levelLoader.LoadedLevel; fittedAspect = aspect;
            fittedSafe = Screen.safeArea; fittedCanvas = canvasRect;
        }
        private Bounds CalculateBounds()
        {
            Transform root = gridManager.GridRoot;
            float half = (levelLoader.LoadedLevel.size*.5f+paddingInCells)*gridManager.CellSize;
            var bounds = new Bounds(root.position, Vector3.zero);
            for (int i = 0; i < 8; i++)
                bounds.Encapsulate(root.TransformPoint(new Vector3(
                    (i & 1) == 0 ? -half : half, (i & 2) == 0 ? -.2f : .9f, (i & 4) == 0 ? -half : half)));
            // Static tile bounds include roofs/rocks. Moving cars cannot cause camera jitter.
            foreach (RoadTile tile in gridManager.Tiles)
                if (tile != null)
                    foreach (MeshRenderer renderer in tile.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
        private Rect CalculateFreeViewport()
        {
            float left=.02f, right=.98f, bottom=(1f-availableHeight)*.5f, top=1f-bottom;
            if (Screen.width > 0 && Screen.height > 0)
            {
                left=Mathf.Max(left, Screen.safeArea.xMin/Screen.width+.02f);
                right=Mathf.Min(right, Screen.safeArea.xMax/Screen.width-.02f);
            }
            if (canvas != null && header != null && footer != null)
            {
                RectTransform root=(RectTransform)canvas.transform;
                float height=root.rect.height;
                if (height > 0f)
                {
                    header.GetWorldCorners(corners); float headerBottom=1f;
                    foreach (Vector3 corner in corners) headerBottom=Mathf.Min(headerBottom,
                        (root.InverseTransformPoint(corner).y-root.rect.yMin)/height);
                    float safeLeft=(root.InverseTransformPoint(corners[0]).x-root.rect.xMin)/root.rect.width;
                    float safeRight=(root.InverseTransformPoint(corners[2]).x-root.rect.xMin)/root.rect.width;
                    left=Mathf.Max(left,safeLeft+.02f);right=Mathf.Min(right,safeRight-.02f);
                    footer.GetWorldCorners(corners); float footerTop=0f;
                    foreach (Vector3 corner in corners) footerTop=Mathf.Max(footerTop,
                        (root.InverseTransformPoint(corner).y-root.rect.yMin)/height);
                    bottom=footerTop+.025f; top=headerBottom-.025f;
                }
            }
            if (top-bottom < .2f || right-left < .2f) return new Rect(.05f,.25f,.9f,.5f);
            return Rect.MinMaxRect(left,bottom,right,top);
        }
    }
}

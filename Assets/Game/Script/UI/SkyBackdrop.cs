using UnityEngine;
using UnityEngine.Rendering;

namespace CarJam
{
    /// <summary>
    /// Flat sky behind the 3D board, as in the Figma "06 In-game" frame: one sky colour
    /// (#82C6EE) and six flat cartoon clouds (CarJamUI/cloud_1..6) drifting slowly, three
    /// just under the top bar and three just above the booster tray. The old low-poly
    /// cloud meshes and birds are no longer used; the lit ground plane is hidden so the
    /// whole background is the same colour.
    /// </summary>
    [DefaultExecutionOrder(100), DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class SkyBackdrop : MonoBehaviour
    {
#pragma warning disable CS0414, CS0649
        // Kept so existing scene data still deserializes; the flat sky does not use them.
        [SerializeField] private Material sourceMaterial;
        [SerializeField] private Material cloudMaterial;
        [SerializeField] private Mesh[] cloudModels;
#pragma warning restore CS0414, CS0649
        private static readonly Color SkyColor = new Color32(0x82, 0xC6, 0xEE, 255);
        private Camera view;
        private GameObject decoration;
        private double phase;
        private float nextFrame;
        private const int Clouds = 6;
        private readonly SpriteRenderer[] clouds = new SpriteRenderer[Clouds];
        // Figma cloud centres and widths as a share of the 412 px frame width.
        private static readonly float[] CloudStartX = { .10f, .56f, .90f, .63f, .92f, .065f };
        private static readonly float[] CloudWidths = { .41f, .35f, .38f, .33f, .35f, .26f };
        private static readonly float[] CloudOffsets = { -.035f, -.078f, -.022f, .225f, .087f, .145f };
        private float lastHeight, lastAspect, lastDepth, lastFov;
        private BoardCameraAutoFit boardCamera;

        private void Awake()
        {
            view = GetComponent<Camera>();
            boardCamera = GetComponent<BoardCameraAutoFit>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = SkyColor;
            var ground = GameObject.Find("/Level/Ground");
            var groundRenderer = ground != null ? ground.GetComponent<MeshRenderer>() : null;
            if (groundRenderer != null) groundRenderer.enabled = false;

            decoration = new GameObject("Sky Clouds");
            decoration.layer = 2;
            decoration.transform.SetParent(transform, false);
            for (int i = 0; i < Clouds; i++)
            {
                var sprite = Resources.Load<Sprite>("CarJamUI/cloud_" + (i + 1));
                var cloud = new GameObject("FlatCloud" + i, typeof(SpriteRenderer));
                cloud.layer = 2; cloud.transform.SetParent(decoration.transform, false);
                clouds[i] = cloud.GetComponent<SpriteRenderer>();
                clouds[i].sprite = sprite;
                clouds[i].sortingOrder = -100;
                clouds[i].shadowCastingMode = ShadowCastingMode.Off; clouds[i].receiveShadows = false;
            }
            RefreshPresentation();
        }

        private void LateUpdate()
        {
            phase += Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (Time.unscaledTime < nextFrame && Mathf.Approximately(view.aspect, lastAspect)
                && Mathf.Approximately(view.orthographicSize, lastHeight) && Mathf.Approximately(view.farClipPlane, lastDepth)
                && Mathf.Approximately(view.fieldOfView, lastFov)) return;
            nextFrame = Time.unscaledTime + 1f / 30f;
            RefreshPresentation();
        }

        public void RefreshPresentation()
        {
            if (decoration == null || view == null) return;
            float depth = Mathf.Max(view.nearClipPlane + .5f, view.farClipPlane * .80f);
            float height = view.orthographic ? view.orthographicSize * 2f : 2f * depth * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
            float width = height * view.aspect;
            decoration.transform.localPosition = new Vector3(0, 0, depth);
            Rect area = boardCamera != null && boardCamera.FreeViewport.height > 0 ? boardCamera.FreeViewport : new Rect(0, .115f, 1, .71f);
            float bobTime = (float)(phase % (Mathf.PI * 200));
            for (int i = 0; i < Clouds; i++)
            {
                var cloud = clouds[i];
                if (cloud == null || cloud.sprite == null) continue;
                // Wrap only after the whole cloud has left the screen.
                float margin = CloudWidths[i] * .5f + .04f;
                float travel = 1 + margin * 2;
                float x = (float)((CloudStartX[i] + margin + phase * (.010f + i % 3 * .0015f)) % travel) - margin;
                float y = (i < 3 ? area.yMax : area.yMin) + CloudOffsets[i] * area.height / .72f;
                y += Mathf.Sin(bobTime * .45f + i * 1.8f) * .0035f;
                var t = cloud.transform;
                t.localPosition = new Vector3((x - .5f) * width, (y - .5f) * height, i % 3 * width * .008f);
                float spriteWidth = Mathf.Max(.0001f, cloud.sprite.bounds.size.x);
                t.localScale = Vector3.one * (CloudWidths[i] * width / spriteWidth);
                t.localRotation = Quaternion.identity;
            }
            lastHeight = view.orthographicSize; lastAspect = view.aspect; lastDepth = view.farClipPlane; lastFov = view.fieldOfView;
        }

        private void OnEnable() { if (decoration != null) decoration.SetActive(true); }
        private void OnDisable() { if (decoration != null) decoration.SetActive(false); }
        private void OnDestroy()
        {
            if (decoration != null) Destroy(decoration);
        }
    }
}

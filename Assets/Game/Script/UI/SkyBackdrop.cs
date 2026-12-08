using UnityEngine;
using UnityEngine.Rendering;

namespace CarJam
{
    [DefaultExecutionOrder(100), DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class SkyBackdrop : MonoBehaviour
    {
        [SerializeField] private Material sourceMaterial;
        [SerializeField] private Material cloudMaterial;
        [SerializeField] private Mesh[] cloudModels;
        private Camera view;
        private GameObject decoration;
        private Mesh mesh;
        private Material material;
        private double phase;
        private float nextFrame;
        private const int Clouds = 6, Birds = 3;
        private readonly Transform[] clouds = new Transform[Clouds];
        private readonly Vector3[] vertices = new Vector3[Birds * 4];
        private readonly Vector4[] uv = new Vector4[Birds * 4];
        private readonly Vector4[] data = new Vector4[Birds * 4];
        private readonly Color[] colors = new Color[Birds * 4];
        private static readonly float[] CloudStartX = { .00f, .53f, .90f, .08f, .59f, .93f };
        private static readonly float[] CloudWidths = { .36f, .35f, .42f, .40f, .30f, .42f };
        private static readonly float[] CloudOffsets = { -.035f, -.078f, -.022f, .225f, .087f, .145f };
        private float lastHeight, lastAspect, lastDepth, lastFov;
        private BoardCameraAutoFit boardCamera;

        private void Awake()
        {
            view = GetComponent<Camera>();
            boardCamera = GetComponent<BoardCameraAutoFit>();
            if (sourceMaterial == null || cloudMaterial == null || cloudModels == null || cloudModels.Length == 0)
            { enabled = false; return; }
            decoration = new GameObject("Sky Clouds and Birds");
            decoration.layer = 2;
            decoration.transform.SetParent(transform, false);
            for (int i = 0; i < Clouds; i++)
            {
                var cloud = new GameObject("LowPolyCloud" + i, typeof(MeshFilter), typeof(MeshRenderer));
                cloud.layer = 2; cloud.transform.SetParent(decoration.transform, false); clouds[i] = cloud.transform;
                cloud.GetComponent<MeshFilter>().sharedMesh = cloudModels[i % cloudModels.Length];
                var cloudRenderer = cloud.GetComponent<MeshRenderer>(); cloudRenderer.sharedMaterial = cloudMaterial;
                ConfigureRenderer(cloudRenderer);
            }
            var birdObject = new GameObject("Simple Birds", typeof(MeshFilter), typeof(MeshRenderer));
            birdObject.layer = 2; birdObject.transform.SetParent(decoration.transform, false);
            material = new Material(sourceMaterial) { name = "Sky Background (Runtime)", renderQueue = 1000 };
            mesh = new Mesh { name = "Sky 3 Simple Birds" }; mesh.MarkDynamic();
            birdObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = birdObject.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            ConfigureRenderer(renderer);
            int[] triangles = new int[Birds * 6];
            for (int i = 0; i < Birds; i++)
            {
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh.vertices = vertices; mesh.triangles = triangles;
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
            if (mesh == null || view == null) return;
            float depth = Mathf.Max(view.nearClipPlane + .5f, view.farClipPlane * .80f);
            float height = view.orthographic ? view.orthographicSize * 2f : 2f * depth * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
            float width = height * view.aspect;
            decoration.transform.localPosition = new Vector3(0, 0, depth);
            Rect area = boardCamera != null && boardCamera.FreeViewport.height > 0 ? boardCamera.FreeViewport : new Rect(0, .115f, 1, .71f);
            float bobTime = (float)(phase % (Mathf.PI * 200));
            for (int i = 0; i < Clouds; i++)
            {
                // Wrap only after the entire model has left the viewport, including its 3D depth.
                float margin = CloudWidths[i] * .76f + .04f;
                float travel = 1 + margin * 2;
                float x = (float)((CloudStartX[i] + margin + phase * (.016f + i % 3 * .0018f)) % travel) - margin;
                float y = (i < 3 ? area.yMax : area.yMin) + CloudOffsets[i] * area.height / .72f;
                y += Mathf.Sin(bobTime * .45f + i * 1.8f) * .0035f;
                clouds[i].localPosition = new Vector3((x - .5f) * width, (y - .5f) * height, i % 3 * width * .008f);
                clouds[i].localScale = Vector3.one * (CloudWidths[i] * width);
                clouds[i].localRotation = Quaternion.Euler(-6, (i % 3 - 1) * 9f, Mathf.Sin(bobTime * .25f + i) * 1.5f);
            }
            for (int n = 0; n < Birds; n++)
            {
                float x = (float)((.43f + n * .31f + phase * (.019f + n * .003f)) % 1.2f) - .1f;
                float y = n == 1 ? area.yMin + .09f : area.yMax - .12f + n * .018f;
                y += Mathf.Sin(bobTime * .6f + n * 2f) * .012f;
                float w = width * (.048f + n * .005f), h = w * .60f;
                float cx = (x - .5f) * width, cy = (y - .5f) * height;
                int start = n * 4;
                for (int k = 0; k < 4; k++)
                {
                    float u = k >= 2 ? 1 : 0, v = k == 1 || k == 2 ? 1 : 0;
                    vertices[start + k] = new Vector3(cx + (u - .5f) * w, cy + (v - .5f) * h, 0);
                    uv[start + k] = new Vector4(u, v, 0, 0);
                    data[start + k] = new Vector4(13, Mathf.Sin(bobTime * 5f + n * 1.8f), w / width * 1080f, h / width * 1080f);
                    colors[start + k] = new Color(1, 1, 1, .48f);
                }
            }
            mesh.vertices = vertices; mesh.SetUVs(0, uv); mesh.SetUVs(1, data); mesh.colors = colors;
            mesh.RecalculateBounds(); lastHeight = view.orthographicSize; lastAspect = view.aspect; lastDepth = view.farClipPlane; lastFov = view.fieldOfView;
        }

        private static void ConfigureRenderer(MeshRenderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private void OnEnable() { if (decoration != null) decoration.SetActive(true); }
        private void OnDisable() { if (decoration != null) decoration.SetActive(false); }
        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (decoration != null) Destroy(decoration);
        }
    }
}

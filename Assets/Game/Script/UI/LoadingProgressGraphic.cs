using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>A texture-free loading capsule with a thin ivory rim and glossy green fill.</summary>
    [RequireComponent(typeof(CanvasRenderer)), DisallowMultipleComponent]
    public sealed class LoadingProgressGraphic : MaskableGraphic
    {
        [SerializeField, Range(0, 1)] private float progress;
        private const int PointsPerCorner = 24;
        private const int ContourCount = PointsPerCorner * 4;
        private readonly Vector2[] contour = new Vector2[ContourCount];

        public float Progress => progress;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void SetProgress(float value)
        {
            float next = float.IsNaN(value) ? 0 : Mathf.Clamp01(value);
            if (Mathf.Approximately(progress, next)) return;
            progress = next;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = GetPixelAdjustedRect();
            if (bounds.width < 2 || bounds.height < 2) return;

            // Scale the detailing with the reference 62-unit height. Every layer remains
            // a single native mesh, so the bar stays sharp at different canvas scales.
            float unit = bounds.height / 62f;
            Rect shadow = Inset(bounds, -1.5f * unit);
            shadow.y -= 3f * unit;
            Shape(mesh, shadow, shadow.height * .5f,
                Tint(0x15405b, .07f), Tint(0x15405b, .07f), 2f * unit);
            shadow = bounds;
            shadow.y -= 2f * unit;
            Shape(mesh, shadow, shadow.height * .5f,
                Tint(0x214458, .15f), Tint(0x214458, .15f), 1.2f * unit);

            // A narrow warm rim, rather than a thick separate frame.
            Shape(mesh, bounds, bounds.height * .5f,
                Tint(0xfffbed), Tint(0xd8b58b), .85f * unit);
            Rect rim = Inset(bounds, 1.1f * unit);
            Shape(mesh, rim, rim.height * .5f,
                Tint(0xffffff), Tint(0xffefd6), .55f * unit);

            Rect trackEdge = Inset(bounds, 4f * unit);
            Shape(mesh, trackEdge, trackEdge.height * .5f,
                Tint(0x596873), Tint(0xa0a9b0), .65f * unit);
            Rect track = Inset(bounds, 5.1f * unit);
            Shape(mesh, track, track.height * .5f,
                Tint(0x75828c), Tint(0x929ba2), .45f * unit);

            Rect fillArea = Inset(bounds, 5.8f * unit);
            float fillWidth = fillArea.width * Mathf.Clamp01(progress);
            if (fillWidth < .05f * unit) return;
            Rect fill = new Rect(fillArea.xMin, fillArea.yMin, fillWidth, fillArea.height);
            float fillRadius = Mathf.Min(fill.height, fill.width) * .5f;
            Shape(mesh, fill, fillRadius,
                Tint(0x69e600), Tint(0x078e00), .6f * unit, fillArea);

            Rect face = Inset(fill, .9f * unit);
            if (face.width > 0 && face.height > 0)
            {
                Shape(mesh, face, Mathf.Min(face.width, face.height) * .5f,
                    Tint(0x9eff00), Tint(0x00bd00), .5f * unit, fillArea);
            }

            // The upper gloss is inset from both rounded ends and stays inside the fill.
            if (fillWidth > fillArea.height * .8f)
            {
                float cap = Mathf.Min(fillRadius, fillArea.height * .5f);
                float inset = Mathf.Max(6f * unit, cap * .72f);
                Rect gloss = new Rect(fill.xMin + inset, fill.yMax - 7.1f * unit,
                    fill.width - inset * 2f, 3.5f * unit);
                if (gloss.width > 0)
                    Shape(mesh, gloss, gloss.height * .5f,
                        Tint(0xfbffb7, .92f), Tint(0xe3ff6c, .42f), .8f * unit, fillArea);

                Rect glint = new Rect(fill.xMin + cap * .44f, fill.yMax - cap * .37f,
                    6.2f * unit, 3f * unit);
                Shape(mesh, glint, glint.height * .5f,
                    Tint(0xffffff, .95f), Tint(0xf4ffbd, .75f), .65f * unit, fillArea);
            }
        }

        private void Shape(VertexHelper mesh, Rect rect, float radius, Color top, Color bottom,
            float feather, Rect? clipCapsule = null)
        {
            if (rect.width <= 0 || rect.height <= 0) return;
            radius = Mathf.Clamp(radius, 0, Mathf.Min(rect.width, rect.height) * .5f);
            int first = mesh.currentVertCount;
            Add(rect.center, Color.Lerp(bottom, top, .5f));
            for (int i = 0; i < ContourCount; i++)
            {
                int corner = i / PointsPerCorner;
                float angle = (corner * 90f + i % PointsPerCorner * 90f / (PointsPerCorner - 1)) * Mathf.Deg2Rad;
                Vector2 center = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                    corner < 2 ? rect.yMax - radius : rect.yMin + radius);
                Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (clipCapsule.HasValue) point = ClipToCapsule(point, clipCapsule.Value);
                contour[i] = point;
                Add(point, Color.Lerp(bottom, top, Mathf.InverseLerp(rect.yMin, rect.yMax, point.y)));
            }
            for (int i = 0; i < ContourCount; i++)
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % ContourCount);

            int outer = mesh.currentVertCount;
            for (int i = 0; i < ContourCount; i++)
            {
                Vector2 point = contour[i];
                Vector2 outward = (point - rect.center).normalized;
                Color transparent = Color.Lerp(bottom, top, Mathf.InverseLerp(rect.yMin, rect.yMax, point.y));
                transparent.a = 0;
                Add(point + outward * feather, transparent);
            }
            for (int i = 0; i < ContourCount; i++)
            {
                int next = (i + 1) % ContourCount;
                mesh.AddTriangle(first + 1 + i, outer + i, outer + next);
                mesh.AddTriangle(first + 1 + i, outer + next, first + 1 + next);
            }

            void Add(Vector2 point, Color tint)
            {
                mesh.AddVert(new Vector3(point.x, point.y, 0), tint * color, Vector2.zero);
            }
        }

        private static Vector2 ClipToCapsule(Vector2 point, Rect capsule)
        {
            float radius = Mathf.Min(capsule.width, capsule.height) * .5f;
            point.x = Mathf.Clamp(point.x, capsule.xMin, capsule.xMax);
            float capCenterX = Mathf.Clamp(point.x, capsule.xMin + radius, capsule.xMax - radius);
            float dx = point.x - capCenterX;
            float halfHeight = Mathf.Sqrt(Mathf.Max(0, radius * radius - dx * dx));
            point.y = Mathf.Clamp(point.y, capsule.center.y - halfHeight, capsule.center.y + halfHeight);
            return point;
        }

        private static Rect Inset(Rect rect, float amount) =>
            new Rect(rect.xMin + amount, rect.yMin + amount, rect.width - amount * 2f, rect.height - amount * 2f);

        private static Color Tint(int rgb, float alpha = 1) =>
            new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            progress = float.IsNaN(progress) ? 0 : Mathf.Clamp01(progress);
            raycastTarget = false;
            SetVerticesDirty();
        }
#endif
    }
}

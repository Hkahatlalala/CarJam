using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>
    /// Displays an entire generated sprite through an authored smooth silhouette.
    /// The PNG stays intact; the mesh excludes stray background alpha outside its rim.
    /// </summary>
    [AddComponentMenu("CarJam/UI/Settings Sprite Image")]
    public sealed class SettingsSpriteImage : Image
    {
        [SerializeField] private Vector4 contour = new Vector4(0, 0, 1, 1);
        [SerializeField, Range(0, .5f)] private float cornerRadius = .15f;
        private const int PointsPerCorner = 32;

        public void Configure(Vector4 uvBounds, float radius)
        {
            contour = uvBounds;
            cornerRadius = Mathf.Clamp(radius, 0, .5f);
            SetVerticesDirty();
        }

        public override bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (sprite == null) return base.IsRaycastLocationValid(screenPoint, eventCamera);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local)) return false;
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0 || rect.height <= 0) return false;

            Vector2 sourceSize = sprite.rect.size;
            Vector2 point = new Vector2((local.x - rect.xMin) * sourceSize.x / rect.width,
                (local.y - rect.yMin) * sourceSize.y / rect.height);
            Rect shape = Rect.MinMaxRect(contour.x * sourceSize.x, contour.y * sourceSize.y,
                contour.z * sourceSize.x, contour.w * sourceSize.y);
            if (point.x < shape.xMin || point.x > shape.xMax || point.y < shape.yMin || point.y > shape.yMax) return false;

            float radius = cornerRadius * Mathf.Min(shape.width, shape.height);
            Vector2 nearest = new Vector2(Mathf.Clamp(point.x, shape.xMin + radius, shape.xMax - radius),
                Mathf.Clamp(point.y, shape.yMin + radius, shape.yMax - radius));
            return (point - nearest).sqrMagnitude <= radius * radius;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if (sprite == null) { base.OnPopulateMesh(mesh); return; }
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Rect shape = Rect.MinMaxRect(contour.x, contour.y, contour.z, contour.w);
            Vector4 spriteUv = DataUtility.GetOuterUV(sprite);
            float radius = cornerRadius * Mathf.Min(shape.width * sprite.rect.width, shape.height * sprite.rect.height);
            Vector2 radii = new Vector2(radius / sprite.rect.width, radius / sprite.rect.height);
            const int count = PointsPerCorner * 4;
            Add(shape.center, color);
            for (int i = 0; i < count; i++) Add(Point(i), color);
            for (int i = 0; i < count; i++) mesh.AddTriangle(0, i + 1, (i + 1) % count + 1);

            // One UI unit of coverage fade gives a clean edge without a texture halo.
            for (int i = 0; i < count; i++)
            {
                Vector2 point = Point(i);
                Vector2 normal = new Vector2((point.x - shape.center.x) * rect.width,
                    (point.y - shape.center.y) * rect.height).normalized;
                Vector2 edge = point + new Vector2(normal.x / Mathf.Max(1, rect.width), normal.y / Mathf.Max(1, rect.height));
                Color transparent = color;
                transparent.a = 0;
                Add(edge, transparent);
            }
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                mesh.AddTriangle(1 + i, 1 + count + i, 1 + count + next);
                mesh.AddTriangle(1 + i, 1 + count + next, 1 + next);
            }

            Vector2 Point(int index)
            {
                int corner = index / PointsPerCorner;
                float angle = (corner * 90f + index % PointsPerCorner * 90f / (PointsPerCorner - 1)) * Mathf.Deg2Rad;
                Vector2 center = new Vector2(corner == 0 || corner == 3 ? shape.xMax - radii.x : shape.xMin + radii.x,
                    corner < 2 ? shape.yMax - radii.y : shape.yMin + radii.y);
                return center + new Vector2(Mathf.Cos(angle) * radii.x, Mathf.Sin(angle) * radii.y);
            }
            void Add(Vector2 point, Color tint)
            {
                Vector2 uv = new Vector2(Mathf.Lerp(spriteUv.x, spriteUv.z, point.x), Mathf.Lerp(spriteUv.y, spriteUv.w, point.y));
                mesh.AddVert(new Vector3(rect.xMin + point.x * rect.width, rect.yMin + point.y * rect.height, 0), tint, uv);
            }
        }
    }
}

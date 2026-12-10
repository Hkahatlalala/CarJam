using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>
    /// Flat cartoon surface used by the tab pages (Shop, Rank, Garage, Cards):
    /// a rounded rectangle, ellipse, flat-top hexagon or triangle with a vertical
    /// gradient, an optional solid border and an optional hard drop shadow.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiRoundedBox : MaskableGraphic
    {
        public enum Shape { RoundRect, Ellipse, Hexagon, Triangle }

        [SerializeField] private Shape shape;
        [SerializeField] private Color top = Color.white, bottom = Color.white, border = Color.clear, shadow = Color.clear;
        [SerializeField] private float radius = 20, borderWidth, shadowOffset;
        [SerializeField] private bool squareTop, squareBottom;
        private static readonly List<Vector2> points = new List<Vector2>(96);

        public void Configure(Shape kind, Color topColor, Color bottomColor, float corner, float borderSize, Color borderColor, float dropOffset, Color dropColor)
        {
            shape = kind; top = topColor; bottom = bottomColor; radius = corner;
            borderWidth = borderSize; border = borderColor; shadowOffset = dropOffset; shadow = dropColor;
            SetVerticesDirty();
        }

        public void SetColors(Color topColor, Color bottomColor) { top = topColor; bottom = bottomColor; SetVerticesDirty(); }
        public void SetBorder(float size, Color value) { borderWidth = size; border = value; SetVerticesDirty(); }
        /// <summary>Keeps the top or bottom corners square, e.g. for a footer that sits inside a rounded card.</summary>
        public void SetSquareCorners(bool top, bool bottom) { squareTop = top; squareBottom = bottom; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            if (shadowOffset != 0 && shadow.a > 0)
            {
                Rect drop = rect; drop.y -= shadowOffset;
                Fill(mesh, drop, radius, shadow, shadow);
            }
            float corner = radius;
            if (borderWidth > 0 && border.a > 0)
            {
                Fill(mesh, rect, corner, border, border);
                rect = Inset(rect, borderWidth);
                corner = Mathf.Max(0, corner - borderWidth);
            }
            Fill(mesh, rect, corner, top, bottom);
        }

        private static Rect Inset(Rect rect, float amount)
        {
            float w = Mathf.Max(0, rect.width - amount * 2), h = Mathf.Max(0, rect.height - amount * 2);
            return new Rect(rect.center.x - w * .5f, rect.center.y - h * .5f, w, h);
        }

        private void Fill(VertexHelper mesh, Rect rect, float corner, Color topColor, Color bottomColor)
        {
            if (rect.width <= 0 || rect.height <= 0) return;
            BuildOutline(rect, corner);
            int start = mesh.currentVertCount;
            Color tint = color;
            mesh.AddVert(rect.center, Shade(rect, rect.center.y, topColor, bottomColor) * tint, Vector2.zero);
            for (int i = 0; i < points.Count; i++) mesh.AddVert(points[i], Shade(rect, points[i].y, topColor, bottomColor) * tint, Vector2.zero);
            for (int i = 0; i < points.Count; i++) mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points.Count);
        }

        private static Color Shade(Rect rect, float y, Color topColor, Color bottomColor)
        {
            float t = rect.height > 0 ? Mathf.Clamp01((y - rect.yMin) / rect.height) : .5f;
            return Color.Lerp(bottomColor, topColor, t);
        }

        private void BuildOutline(Rect rect, float corner)
        {
            points.Clear();
            switch (shape)
            {
                case Shape.Ellipse:
                    for (int i = 0; i < 64; i++)
                    {
                        float a = i * Mathf.PI * 2 / 64;
                        points.Add(rect.center + new Vector2(Mathf.Cos(a) * rect.width * .5f, Mathf.Sin(a) * rect.height * .5f));
                    }
                    break;
                case Shape.Hexagon:
                    points.Add(new Vector2(rect.xMin + rect.width * .25f, rect.yMax));
                    points.Add(new Vector2(rect.xMin + rect.width * .75f, rect.yMax));
                    points.Add(new Vector2(rect.xMax, rect.center.y));
                    points.Add(new Vector2(rect.xMin + rect.width * .75f, rect.yMin));
                    points.Add(new Vector2(rect.xMin + rect.width * .25f, rect.yMin));
                    points.Add(new Vector2(rect.xMin, rect.center.y));
                    break;
                case Shape.Triangle:
                    points.Add(new Vector2(rect.center.x, rect.yMax));
                    points.Add(new Vector2(rect.xMax, rect.yMin));
                    points.Add(new Vector2(rect.xMin, rect.yMin));
                    break;
                default:
                    float r = Mathf.Min(corner, Mathf.Min(rect.width, rect.height) * .5f);
                    float rt = squareTop ? 0 : r, rb = squareBottom ? 0 : r;
                    Corner(new Vector2(rect.xMax - rt, rect.yMax - rt), rt, 90, 0);
                    Corner(new Vector2(rect.xMax - rb, rect.yMin + rb), rb, 0, -90);
                    Corner(new Vector2(rect.xMin + rb, rect.yMin + rb), rb, -90, -180);
                    Corner(new Vector2(rect.xMin + rt, rect.yMax - rt), rt, 180, 90);
                    break;
            }
        }

        private static void Corner(Vector2 center, float r, float from, float to)
        {
            if (r <= .01f) { points.Add(center); return; }
            const int steps = 8;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
                points.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
        }
    }
}

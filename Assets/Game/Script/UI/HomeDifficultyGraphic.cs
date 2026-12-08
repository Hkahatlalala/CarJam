using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>Resolution-independent Home Play art. The Play label remains a separate TMP object.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class HomeDifficultyGraphic : MaskableGraphic
    {
        public enum Difficulty { Normal, Hard, VeryHard }

        [SerializeField] private Difficulty difficulty;
        public Difficulty CurrentDifficulty => difficulty;

        public void Configure(Difficulty value)
        {
            if (difficulty == value) return;
            difficulty = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = HomeVectorMesh.Fit(rectTransform.rect, 3f);
            float unit = r.height / 200f;
            Color faceTop, faceBottom, edge;
            switch (difficulty)
            {
                case Difficulty.Hard:
                    faceTop = HomeVectorMesh.Hex(0xba36f5);
                    faceBottom = HomeVectorMesh.Hex(0x6c05cf);
                    edge = HomeVectorMesh.Hex(0x470389);
                    break;
                case Difficulty.VeryHard:
                    faceTop = HomeVectorMesh.Hex(0x404047);
                    faceBottom = HomeVectorMesh.Hex(0x101218);
                    edge = HomeVectorMesh.Hex(0x080a0e);
                    break;
                default:
                    faceTop = HomeVectorMesh.Hex(0x79ed05);
                    faceBottom = HomeVectorMesh.Hex(0x22bf00);
                    edge = HomeVectorMesh.Hex(0x2b8c03);
                    break;
            }

            // Broad, low-contrast drop shadows and a warm extruded cream rim.
            Rect drop = r; drop.y -= 5 * unit;
            HomeVectorMesh.Capsule(mesh, HomeVectorMesh.Inset(drop, -2 * unit), new Color(0, .13f, .18f, .035f), new Color(0, .10f, .14f, .09f), color);
            drop = r; drop.y -= 3 * unit;
            HomeVectorMesh.Capsule(mesh, drop, new Color(0, .12f, .14f, .06f), new Color(0, .08f, .10f, .18f), color);
            HomeVectorMesh.Capsule(mesh, r, HomeVectorMesh.Hex(0xfff5dd), HomeVectorMesh.Hex(0xc6a174), color);
            HomeVectorMesh.Capsule(mesh, HomeVectorMesh.Inset(r, 3 * unit), Color.white, HomeVectorMesh.Hex(0xefcca0), color);
            HomeVectorMesh.Capsule(mesh, HomeVectorMesh.Inset(r, 8 * unit), HomeVectorMesh.Hex(0xfffbef), HomeVectorMesh.Hex(0xffedcd), color);
            HomeVectorMesh.Capsule(mesh, HomeVectorMesh.Inset(r, 17 * unit), Color.Lerp(faceTop, Color.white, .35f), edge, color);
            HomeVectorMesh.Capsule(mesh, HomeVectorMesh.Inset(r, 20 * unit), faceTop, faceBottom, color);
            HomeVectorMesh.Capsule(mesh, HomeVectorMesh.Inset(r, 23 * unit), Color.Lerp(faceTop, Color.white, .06f), faceBottom, color);

            Rect shine = new Rect(r.x + r.width * .16f, r.y + r.height * .66f, r.width * .64f, r.height * .18f);
            HomeVectorMesh.SoftEllipse(mesh, shine, new Color(1, 1, 1, difficulty == Difficulty.VeryHard ? .055f : .10f), color);

            if (difficulty == Difficulty.Normal) DrawArrow(mesh, r);
            else DrawSkull(mesh, r, difficulty == Difficulty.VeryHard);
        }

        private void DrawArrow(VertexHelper mesh, Rect r)
        {
            Rect icon = HomeVectorMesh.Relative(r, .215f, .295f, .115f, .44f);
            var points = new List<Vector2>();
            Vector2[] corners = { new Vector2(icon.xMin, icon.yMin), new Vector2(icon.xMax, icon.center.y), new Vector2(icon.xMin, icon.yMax) };
            HomeVectorMesh.RoundedPolygon(points, corners, .14f, 12);
            HomeVectorMesh.Contour(mesh, HomeVectorMesh.Offset(points, new Vector2(0, -r.height * .017f)), HomeVectorMesh.Hex(0xb7a371), HomeVectorMesh.Hex(0x8b7c42), color);
            HomeVectorMesh.Contour(mesh, points, HomeVectorMesh.Hex(0xfffff3), HomeVectorMesh.Hex(0xffe8bd), color);
        }

        private void DrawSkull(VertexHelper mesh, Rect r, bool horned)
        {
            float size = r.height * .62f;
            Vector2 center = new Vector2(r.x + r.width * .255f, r.y + r.height * .49f);
            var contour = SkullContour();
            var outline = HomeVectorMesh.Transform(contour, center, new Vector2(size * .5f, size * .5f));
            var shadow = HomeVectorMesh.Offset(outline, new Vector2(r.height * .006f, -r.height * .025f));
            HomeVectorMesh.Contour(mesh, shadow, new Color(0, 0, 0, .22f), new Color(0, 0, 0, .26f), color);

            if (horned)
            {
                DrawHorn(mesh, center, size, -1);
                DrawHorn(mesh, center, size, 1);
            }
            HomeVectorMesh.Contour(mesh, outline, HomeVectorMesh.Hex(0xfff6e0), HomeVectorMesh.Hex(0xc9a472), color);
            HomeVectorMesh.Contour(mesh, HomeVectorMesh.Transform(contour, center + Vector2.up * size * .012f, new Vector2(size * .478f, size * .478f)), HomeVectorMesh.Hex(0xffffee), HomeVectorMesh.Hex(0xffe8c1), color);

            Color socketTop = horned ? HomeVectorMesh.Hex(0x390308) : HomeVectorMesh.Hex(0x351054);
            Color socketBottom = horned ? HomeVectorMesh.Hex(0x72050c) : HomeVectorMesh.Hex(0x542176);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 c = center + new Vector2(side * size * .19f, size * .065f);
                Rect socket = HomeVectorMesh.Centered(c, size * .265f, size * .285f);
                HomeVectorMesh.Ellipse(mesh, HomeVectorMesh.Inset(socket, -size * .012f), HomeVectorMesh.Hex(0xc6a77a), HomeVectorMesh.Hex(0xfff2d2), color);
                HomeVectorMesh.Ellipse(mesh, socket, socketTop, socketBottom, color);
                if (horned)
                {
                    HomeVectorMesh.Ellipse(mesh, HomeVectorMesh.Inset(socket, size * .031f), HomeVectorMesh.Hex(0x9d0204), HomeVectorMesh.Hex(0x4a0003), color);
                    Rect glow = HomeVectorMesh.Centered(c + new Vector2(-size * .012f, size * .008f), size * .155f, size * .174f);
                    HomeVectorMesh.SoftEllipse(mesh, glow, new Color(1, .025f, .015f, .9f), color);
                    HomeVectorMesh.SoftEllipse(mesh, HomeVectorMesh.Centered(c, size * .085f, size * .10f), new Color(1, .13f, .025f, .85f), color);
                }
            }

            Vector2 nose = center + Vector2.down * size * .18f;
            var noseContour = new List<Vector2>();
            HomeVectorMesh.RoundedPolygon(noseContour, new[] { nose + new Vector2(0, size * .075f), nose + new Vector2(size * .082f, -size * .07f), nose + new Vector2(-size * .082f, -size * .07f) }, .25f, 8);
            HomeVectorMesh.Contour(mesh, noseContour, socketTop, socketBottom, color);
            for (int side = -1; side <= 1; side += 2)
            {
                Rect notch = HomeVectorMesh.Centered(center + new Vector2(side * size * .102f, -size * .388f), size * .024f, size * .115f);
                HomeVectorMesh.Capsule(mesh, notch, HomeVectorMesh.Hex(0xb79971), HomeVectorMesh.Hex(0x8c7255), color);
            }
        }

        private void DrawHorn(VertexHelper mesh, Vector2 center, float size, int side)
        {
            var points = new List<Vector2>();
            HomeVectorMesh.Bezier(points, new Vector2(.53f, .55f), new Vector2(.84f, .63f), new Vector2(.90f, .99f), new Vector2(.77f, 1.25f), 18);
            HomeVectorMesh.Bezier(points, new Vector2(.77f, 1.25f), new Vector2(.73f, 1.02f), new Vector2(.57f, .92f), new Vector2(.38f, .79f), 18);
            for (int i = 0; i < points.Count; i++) points[i] = center + new Vector2(points[i].x * side, points[i].y) * size * .5f;
            HomeVectorMesh.Contour(mesh, HomeVectorMesh.Offset(points, Vector2.down * size * .015f), HomeVectorMesh.Hex(0xd1b080), HomeVectorMesh.Hex(0xb28d5f), color);
            HomeVectorMesh.Contour(mesh, points, HomeVectorMesh.Hex(0xffffec), HomeVectorMesh.Hex(0xf9ddb0), color);
        }

        private static List<Vector2> SkullContour()
        {
            var p = new List<Vector2>();
            HomeVectorMesh.Bezier(p, new Vector2(-.48f, -.90f), new Vector2(-.62f, -.90f), new Vector2(-.62f, -.72f), new Vector2(-.62f, -.53f), 12);
            HomeVectorMesh.Bezier(p, new Vector2(-.62f, -.53f), new Vector2(-.88f, -.36f), new Vector2(-1, -.12f), new Vector2(-1, .27f), 16);
            HomeVectorMesh.Bezier(p, new Vector2(-1, .27f), new Vector2(-1, .73f), new Vector2(-.62f, 1), new Vector2(0, 1), 20);
            HomeVectorMesh.Bezier(p, new Vector2(0, 1), new Vector2(.62f, 1), new Vector2(1, .73f), new Vector2(1, .27f), 20);
            HomeVectorMesh.Bezier(p, new Vector2(1, .27f), new Vector2(1, -.12f), new Vector2(.88f, -.36f), new Vector2(.62f, -.53f), 16);
            HomeVectorMesh.Bezier(p, new Vector2(.62f, -.53f), new Vector2(.62f, -.72f), new Vector2(.62f, -.90f), new Vector2(.48f, -.90f), 12);
            HomeVectorMesh.Bezier(p, new Vector2(.48f, -.90f), new Vector2(.20f, -.98f), new Vector2(-.20f, -.98f), new Vector2(-.48f, -.90f), 18);
            return p;
        }
    }

    internal static class HomeVectorMesh
    {
        internal static Color Hex(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
        internal static Rect Fit(Rect r, float aspect)
        {
            if (r.width / Mathf.Max(1, r.height) > aspect) { float width = r.height * aspect; r.x += (r.width - width) * .5f; r.width = width; }
            else { float height = r.width / aspect; r.y += (r.height - height) * .5f; r.height = height; }
            return r;
        }
        internal static Rect Inset(Rect r, float value) => new Rect(r.x + value, r.y + value, r.width - value * 2, r.height - value * 2);
        internal static Rect Centered(Vector2 center, float width, float height) => new Rect(center.x - width * .5f, center.y - height * .5f, width, height);
        internal static Rect Relative(Rect r, float x, float y, float w, float h) => new Rect(r.x + x * r.width, r.y + y * r.height, w * r.width, h * r.height);
        internal static List<Vector2> Transform(List<Vector2> points, Vector2 center, Vector2 scale)
        { var result = new List<Vector2>(points.Count); foreach (Vector2 p in points) result.Add(center + Vector2.Scale(p, scale)); return result; }
        internal static List<Vector2> Offset(List<Vector2> points, Vector2 offset)
        { var result = new List<Vector2>(points.Count); foreach (Vector2 p in points) result.Add(p + offset); return result; }
        internal static void Bezier(List<Vector2> points, Vector2 a, Vector2 b, Vector2 c, Vector2 d, int segments)
        { for (int i = 0; i < segments; i++) { float t = i / (float)segments, u = 1 - t; points.Add(u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d); } }
        internal static void RoundedPolygon(List<Vector2> result, Vector2[] vertices, float cut, int segments)
        {
            for (int corner = 0; corner < vertices.Length; corner++)
            {
                Vector2 p = vertices[corner], a = Vector2.Lerp(p, vertices[(corner + vertices.Length - 1) % vertices.Length], cut), b = Vector2.Lerp(p, vertices[(corner + 1) % vertices.Length], cut);
                for (int i = 0; i < segments; i++) { float t = i / (float)(segments - 1); result.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * p + t * t * b); }
            }
        }
        internal static void Capsule(VertexHelper mesh, Rect r, Color high, Color low, Color tint)
        {
            if (r.width <= 0 || r.height <= 0) return;
            float radius = Mathf.Min(r.width, r.height) * .5f;
            var points = new List<Vector2>(96);
            for (int i = 0; i < 96; i++)
            {
                int corner = i / 24; float angle = (corner * 90 + i % 24 * 90f / 23) * Mathf.Deg2Rad;
                Vector2 center = new Vector2(corner == 0 || corner == 3 ? r.xMax - radius : r.xMin + radius, corner < 2 ? r.yMax - radius : r.yMin + radius);
                points.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
            Contour(mesh, points, high, low, tint);
        }
        internal static void Ellipse(VertexHelper mesh, Rect r, Color high, Color low, Color tint)
        {
            var points = new List<Vector2>(80);
            for (int i = 0; i < 80; i++) { float t = i * Mathf.PI * 2 / 80; points.Add(r.center + new Vector2(Mathf.Cos(t) * r.width, Mathf.Sin(t) * r.height) * .5f); }
            Contour(mesh, points, high, low, tint);
        }
        internal static void SoftEllipse(VertexHelper mesh, Rect r, Color center, Color tint)
        {
            const int segments = 72; int first = mesh.currentVertCount;
            mesh.AddVert(r.center, center * tint, Vector2.zero);
            Color edge = center; edge.a = 0;
            for (int i = 0; i < segments; i++) { float t = i * Mathf.PI * 2 / segments; mesh.AddVert(r.center + new Vector2(Mathf.Cos(t) * r.width, Mathf.Sin(t) * r.height) * .5f, edge * tint, Vector2.zero); }
            for (int i = 0; i < segments; i++) mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % segments);
        }
        internal static void Contour(VertexHelper mesh, List<Vector2> points, Color high, Color low, Color tint)
        {
            if (points.Count < 3) return;
            Vector2 lo = points[0], hi = points[0]; foreach (Vector2 p in points) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            Vector2 center = (lo + hi) * .5f;
            int first = mesh.currentVertCount; mesh.AddVert(center, Color.Lerp(low, high, .5f) * tint, Vector2.zero);
            foreach (Vector2 p in points) mesh.AddVert(p, Color.Lerp(low, high, Mathf.InverseLerp(lo.y, hi.y, p.y)) * tint, Vector2.zero);
            for (int i = 0; i < points.Count; i++) mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % points.Count);
            int edge = mesh.currentVertCount;
            foreach (Vector2 p in points) { Color c = Color.Lerp(low, high, Mathf.InverseLerp(lo.y, hi.y, p.y)) * tint; c.a = 0; mesh.AddVert(p + (p - center).normalized * .8f, c, Vector2.zero); }
            for (int i = 0; i < points.Count; i++) { int n = (i + 1) % points.Count; mesh.AddTriangle(first + 1 + i, edge + i, edge + n); mesh.AddTriangle(first + 1 + i, edge + n, first + 1 + n); }
        }
        internal static void Stroke(VertexHelper mesh, List<Vector2> points, float width, Color high, Color low, Color tint)
        {
            int first = mesh.currentVertCount; float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in points) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 tangent = (points[(i + 1) % points.Count] - points[(i + points.Count - 1) % points.Count]).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x); Color c = Color.Lerp(low, high, Mathf.InverseLerp(minY, maxY, points[i].y)) * tint;
                Vector2 left = points[i] - normal * width * .5f, right = points[i] + normal * width * .5f;
                Color clear = c; clear.a = 0;
                mesh.AddVert(left - normal * .7f, clear, Vector2.zero); mesh.AddVert(left, c, Vector2.zero); mesh.AddVert(right, c, Vector2.zero); mesh.AddVert(right + normal * .7f, clear, Vector2.zero);
            }
            for (int i = 0; i < points.Count; i++) for (int strip = 0; strip < 3; strip++) { int a = first + i * 4 + strip, b = first + ((i + 1) % points.Count) * 4 + strip; mesh.AddTriangle(a, b, a + 1); mesh.AddTriangle(a + 1, b, b + 1); }
        }
    }
}

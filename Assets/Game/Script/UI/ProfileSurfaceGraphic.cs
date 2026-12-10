using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>Resolution independent Profile panels, rebuilt from smooth contours.</summary>
    [RequireComponent(typeof(CanvasRenderer)), DisallowMultipleComponent]
    public sealed class ProfileSurfaceGraphic : MaskableGraphic
    {
        public enum Style { Header, SilverPanel, InnerSilver, CreamTile, OrangePlaque, GoldAvatar, LevelRibbon, GreenValue, AvatarInset }
        [SerializeField] private Style style;
        [SerializeField] private float radius = 50;

        public void Configure(Style value, float corners = 50)
        {
            style = value; radius = corners; raycastTarget = false; SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear(); var m = new ProfileMesh(helper, color); Rect r = rectTransform.rect;
            if (r.width <= 0 || r.height <= 0) return;
            float small = Mathf.Min(r.width, r.height), rad = Mathf.Min(radius, small * .5f);
            Func<Rect, List<Vector2>> shape = q => ProfileMesh.Round(q, rad * q.height / r.height);
            if (style == Style.OrangePlaque) shape = q => ProfileMesh.Plaque(q);
            if (style == Style.LevelRibbon) shape = q => ProfileMesh.Ribbon(q);
            if (style == Style.Header) shape = q => ProfileMesh.Header(q, rad);
            void Layer(float inset, Color high, Color low, float lift = 0, float highlight = 0)
            {
                Rect q = ProfileMesh.Inset(r, inset); q.y += lift;
                if (q.width > 0 && q.height > 0) m.Shape(shape(q), high, low, highlight);
            }
            if (style != Style.GreenValue)
            {
                for (int i = 5; i >= 1; i--)
                {
                    Rect shadow = ProfileMesh.Inset(r, -i * .65f); shadow.y -= 3 + i;
                    m.Shape(shape(shadow), new Color(0, .025f, .08f, .012f), new Color(0, .02f, .06f, .025f), 0);
                }
            }
            switch (style)
            {
                case Style.Header:
                    Layer(0, H(0x0755ae), H(0x002768));
                    Layer(3, H(0x115cb5), H(0x003480));
                    // The top runs offscreen; only the lower rolled edge remains visible.
                    Rect face = ProfileMesh.Inset(r, 0); face.yMin += 16;
                    m.Shape(ProfileMesh.Header(face, Mathf.Max(0, rad - 5)), H(0x1255af), H(0x034294), 0, 12);
                    break;
                case Style.SilverPanel:
                    // A continuous rolled profile avoids the striped/outlined look of flat nested cards.
                    Layer(0, H(0xdedfdc), H(0x97999b));
                    for (int i = 1; i <= 20; i++)
                    {
                        float t = i / 20f;
                        Color high = t < .42f ? Color.Lerp(H(0xf2f2ed), H(0xc2c3c8), t / .42f) : Color.Lerp(H(0xc2c3c8), H(0xe8e8e7), (t - .42f) / .58f);
                        Color low = Color.Lerp(H(0xa6a8aa), H(0xd0d1d4), Mathf.SmoothStep(0, 1, t));
                        Layer(i, high, low);
                    }
                    Layer(21, H(0xe8e8e7), H(0xd2d3d6), 0, .10f);
                    break;
                case Style.InnerSilver:
                    for (int i = 0; i <= 7; i++)
                    {
                        float t = i / 7f;
                        Layer(i, Color.Lerp(H(0xa7aaaf), H(0xf0f0ed), t), Color.Lerp(H(0xededeb), H(0xd5d6d9), t));
                    }
                    Layer(8, H(0xf0f0ee), H(0xd9dadd), 0, .065f);
                    break;
                case Style.CreamTile:
                    Layer(0, H(0xfdf4e4), H(0xcdb694));
                    for (int i = 1; i <= 6; i++) Layer(i, Color.Lerp(H(0xfffff8), H(0xffefd8), i / 6f), Color.Lerp(H(0xdec6a4), H(0xf2dfc3), i / 6f));
                    Layer(7, H(0xffeed7), H(0xf4e1c4), 0, .085f);
                    break;
                case Style.OrangePlaque:
                    Layer(0, H(0xffde14), H(0xc78400));
                    for (int i = 1; i <= 12; i++)
                    {
                        float t = i / 12f;
                        Layer(i, Color.Lerp(H(0xffee37), H(0xffc200), t), Color.Lerp(H(0xe1a000), H(0xffc000), t));
                    }
                    Layer(13, H(0xe97d00), H(0xe97000));
                    Layer(15, H(0xff9805), H(0xf47700), 0, .13f);
                    break;
                case Style.GoldAvatar:
                    Layer(0, H(0xffd411), H(0xb98200));
                    for (int i = 1; i <= 18; i++) Layer(i, Color.Lerp(H(0xffea21), H(0xffbc00), i / 18f), Color.Lerp(H(0xe3a000), H(0xffca00), i / 18f));
                    Layer(20, H(0xc48c00), H(0xffd21d));
                    Layer(23, H(0x08caff), H(0x007ab8), 0, .12f);
                    break;
                case Style.AvatarInset:
                    Layer(0, H(0x0089b5), H(0x00b0d5));
                    for (int i = 1; i <= 5; i++) Layer(i, Color.Lerp(H(0x19daff), H(0x00bded), i / 5f), Color.Lerp(H(0x007aa8), H(0x00a1d4), i / 5f));
                    Layer(6, H(0x03bdec), H(0x009bce), 0, .12f);
                    break;
                case Style.LevelRibbon:
                    Layer(0, H(0xffda16), H(0xa87800));
                    for (int i = 1; i <= 13; i++) Layer(i, Color.Lerp(H(0xffed24), H(0xffc400), i / 13f), Color.Lerp(H(0xca9200), H(0xe8b000), i / 13f));
                    Layer(15, H(0xbc002e), H(0xc40034));
                    Layer(17, H(0xe6003e), H(0xa9002d), 0, .12f);
                    // Two bright folded rails sit above the red face, matching the hanging badge.
                    m.Shape(ProfileMesh.Round(new Rect(r.xMin + 3, r.yMax - r.height * .67f, 9, r.height * .67f), 3), H(0xffff47), H(0xe2a700), .03f);
                    m.Shape(ProfileMesh.Round(new Rect(r.xMax - 12, r.yMax - r.height * .67f, 9, r.height * .67f), 3), H(0xffe63b), H(0xc88a00), .01f);
                    break;
                case Style.GreenValue:
                    Layer(0, H(0xb9c78d), H(0xeaf1c7));
                    Layer(2, H(0xd6eaa1), H(0xd8eea2), 0, .045f);
                    break;
            }
        }
        private static Color H(int rgb) => ProfileMesh.H(rgb);
    }

    /// <summary>Shared authored mesh helpers. All tessellation is performed only on UI rebuild.</summary>
    internal sealed class ProfileMesh
    {
        private readonly VertexHelper mesh;
        private readonly Color tint;
        private readonly Vector2 offset;
        private readonly float scale;
        internal ProfileMesh(VertexHelper value, Color color, Vector2 origin = default, float units = 1)
        { mesh = value; tint = color; offset = origin; scale = units; }
        internal static Color H(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        internal static Rect Inset(Rect r, float n) => new Rect(r.xMin + n, r.yMin + n, r.width - 2 * n, r.height - 2 * n);

        internal void Shape(List<Vector2> points, Color high, Color low, float highlight = .02f, int subdivisions = 0)
        {
            if (points.Count < 3) return;
            Vector2 lo = points[0], hi = points[0];
            foreach (var p in points) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            Vector2 centre = (lo + hi) * .5f; int start = mesh.currentVertCount, count = points.Count;
            Color Shade(Vector2 p)
            {
                float y = Mathf.InverseLerp(lo.y, hi.y, p.y), x = Mathf.InverseLerp(lo.x, hi.x, p.x);
                Color c = Color.Lerp(low, high, Mathf.Clamp01(y * .80f + (1 - x) * .20f));
                // A broad studio-light reflection, sampled at interior vertices too.
                // Sampling only the fan centre creates visible triangular lighting seams.
                float dx = (x - .28f) / .72f, dy = (y - .76f) / .72f;
                float glow = Mathf.Exp(-(dx * dx + dy * dy) * 2.1f);
                return Color.Lerp(c, new Color(1, 1, 1, c.a), glow * highlight);
            }
            Add(centre, Shade(centre));
            // Gamma-to-linear UI vertex conversion also needs interior samples on a broad linear face.
            int rings = subdivisions > 0 ? Mathf.Clamp(subdivisions, 1, 16) : highlight > .0001f ? 12 : 1;
            for (int ring = 1; ring <= rings; ring++)
            {
                float t = ring / (float)rings;
                foreach (var edgePoint in points) { Vector2 p = Vector2.Lerp(centre, edgePoint, t); Add(p, Shade(p)); }
                int current = start + 1 + (ring - 1) * count;
                for (int i = 0; i < count; i++)
                {
                    int n = (i + 1) % count;
                    if (ring == 1) mesh.AddTriangle(start, current + i, current + n);
                    else
                    {
                        int previous = current - count;
                        mesh.AddTriangle(previous + i, current + i, current + n);
                        mesh.AddTriangle(previous + i, current + n, previous + n);
                    }
                }
            }
            int edge = mesh.currentVertCount;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = points[i]; Color c = Shade(p); c.a = 0;
                Add(p + (p - centre).normalized * (.8f / Mathf.Max(.01f, scale)), c);
            }
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                int boundary = start + 1 + (rings - 1) * count;
                mesh.AddTriangle(boundary + i, edge + i, edge + next);
                mesh.AddTriangle(boundary + i, edge + next, boundary + next);
            }
        }
        private void Add(Vector2 p, Color c) => mesh.AddVert(offset + p * scale, c * tint, Vector2.zero);
        internal void Ellipse(Rect r, Color high, Color low, float gloss = .03f) => Shape(Oval(r), high, low, gloss);
        internal void Box(Rect r, float radius, Color high, Color low, float gloss = .02f) => Shape(Round(r, radius), high, low, gloss);
        internal void Polygon(Color high, Color low, params Vector2[] points) => Shape(new List<Vector2>(points), high, low);
        internal void Capsule(Vector2 a, Vector2 b, float width, Color high, Color low)
        {
            var points = new List<Vector2>(36); float angle = Mathf.Atan2((b - a).y, (b - a).x), radius = width * .5f;
            for (int i = 0; i <= 16; i++) { float t = angle - Mathf.PI * .5f + i * Mathf.PI / 16; points.Add(b + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * radius); }
            for (int i = 0; i <= 16; i++) { float t = angle + Mathf.PI * .5f + i * Mathf.PI / 16; points.Add(a + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * radius); }
            Shape(points, high, low, .10f);
        }
        internal static List<Vector2> Oval(Rect r)
        {
            var result = new List<Vector2>(96);
            for (int i = 0; i < 96; i++) { float a = i * Mathf.PI / 48; result.Add(r.center + new Vector2(Mathf.Cos(a) * r.width * .5f, Mathf.Sin(a) * r.height * .5f)); }
            return result;
        }
        internal static List<Vector2> Round(Rect r, float radius)
        {
            var result = new List<Vector2>(100); float rad = Mathf.Clamp(radius, 0, Mathf.Min(r.width, r.height) * .5f);
            for (int corner = 0; corner < 4; corner++) for (int i = 0; i <= 24; i++)
            {
                float a = (corner * 90f + i * 90f / 24) * Mathf.Deg2Rad;
                Vector2 c = new Vector2(corner == 0 || corner == 3 ? r.xMax - rad : r.xMin + rad, corner < 2 ? r.yMax - rad : r.yMin + rad);
                result.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad);
            }
            return result;
        }
        internal static List<Vector2> Header(Rect r, float radius)
        {
            var result = new List<Vector2> { new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            float rad = Mathf.Clamp(radius, 0, Mathf.Min(r.width * .5f, r.height));
            for (int i = 0; i <= 32; i++) { float a = (180 + i * 90f / 32) * Mathf.Deg2Rad; result.Add(new Vector2(r.xMin + rad, r.yMin + rad) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad); }
            for (int i = 0; i <= 32; i++) { float a = (270 + i * 90f / 32) * Mathf.Deg2Rad; result.Add(new Vector2(r.xMax - rad, r.yMin + rad) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad); }
            return result;
        }
        internal static List<Vector2> Plaque(Rect r)
        {
            Vector2[] corners = { new Vector2(r.xMax, r.center.y), new Vector2(r.xMax - r.height * .32f, r.yMax), new Vector2(r.xMin + r.height * .32f, r.yMax), new Vector2(r.xMin, r.center.y), new Vector2(r.xMin + r.height * .32f, r.yMin), new Vector2(r.xMax - r.height * .32f, r.yMin) };
            var result = new List<Vector2>(102); float cut = Mathf.Min(r.height * .13f, 12);
            for (int c = 0; c < 6; c++)
            {
                Vector2 p = corners[c], a = p + (corners[(c + 5) % 6] - p).normalized * cut, b = p + (corners[(c + 1) % 6] - p).normalized * cut;
                for (int i = 0; i <= 16; i++) { float t = i / 16f; result.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * p + t * t * b); }
            }
            return result;
        }
        internal static List<Vector2> Ribbon(Rect r)
        {
            var result = new List<Vector2> { new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin + r.height * .34f) };
            for (int i = 0; i <= 64; i++) { float t = Mathf.PI + i * Mathf.PI / 64; result.Add(new Vector2(r.center.x + Mathf.Cos(t) * r.width * .5f, r.yMin + r.height * .34f + Mathf.Sin(t) * r.height * .34f)); }
            return result;
        }
        internal static List<Vector2> Heart(Rect r)
        {
            var result = new List<Vector2>(98);
            Vector2 P(float x, float y) => new Vector2(r.xMin + x * r.width / 100, r.yMin + y * r.height / 100);
            void Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                for (int i = 0; i <= 24; i++) { float t = i / 24f, u = 1 - t; result.Add(u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d); }
            }
            Curve(P(50, 4), P(28, 21), P(0, 42), P(2, 65));
            Curve(P(2, 65), P(2, 95), P(31, 108), P(50, 82));
            Curve(P(50, 82), P(69, 108), P(98, 95), P(98, 65));
            Curve(P(98, 65), P(100, 42), P(72, 21), P(50, 4));
            return result;
        }
    }
}

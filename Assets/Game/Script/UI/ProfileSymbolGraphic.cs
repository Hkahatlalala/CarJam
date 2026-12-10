using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>Complete newly authored Profile icons; no pixels are taken from the mockup.</summary>
    [RequireComponent(typeof(CanvasRenderer)), DisallowMultipleComponent]
    public sealed class ProfileSymbolGraphic : MaskableGraphic
    {
        public enum Symbol { Close, Edit, Team, Calendar, Target, Heart }
        [SerializeField] private Symbol symbol;
        public void Configure(Symbol value) { symbol = value; raycastTarget = false; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear(); Rect r = rectTransform.rect; float scale = Mathf.Min(r.width, r.height) / 100;
            if (scale <= 0) return;
            var m = new ProfileMesh(helper, color, r.center - Vector2.one * scale * 50, scale);
            Color cream = H(0xfff3d6), ivory = H(0xfff9e7), creamLow = H(0xeed7ac);
            void ShadowOval(Rect q) { q.y -= 3; m.Ellipse(q, new Color(0, .02f, .07f, .06f), new Color(0, .02f, .07f, .23f), 0); }
            void Disk(bool red)
            {
                ShadowOval(new Rect(1, 1, 98, 98));
                m.Ellipse(new Rect(1, 2, 98, 98), red ? H(0xa5090e) : H(0xc16c00), red ? H(0x960609) : H(0x9f5400));
                for (int i = 0; i < 8; i++)
                {
                    float t = i / 7f;
                    m.Ellipse(new Rect(2 + i * .65f, 5 + i * .65f, 96 - i * 1.3f, 94 - i * 1.3f),
                        red ? Color.Lerp(H(0xff7762), H(0xff3a32), t) : Color.Lerp(H(0xffdf3c), H(0xffb000), t),
                        red ? Color.Lerp(H(0xc4070b), H(0xe2141d), t) : Color.Lerp(H(0xd57800), H(0xf38c00), t), 0);
                }
                m.Ellipse(new Rect(7, 10, 86, 83), red ? H(0xff302c) : H(0xffb100), red ? H(0xd30816) : H(0xef8500), .12f);
            }
            switch (symbol)
            {
                case Symbol.Close:
                    Disk(true);
                    m.Capsule(new Vector2(32, 30), new Vector2(70, 68), 18, H(0xb2180e), H(0xb2180e));
                    m.Capsule(new Vector2(32, 68), new Vector2(70, 30), 18, H(0xb2180e), H(0xb2180e));
                    m.Capsule(new Vector2(31, 34), new Vector2(69, 72), 18, ivory, creamLow);
                    m.Capsule(new Vector2(31, 72), new Vector2(69, 34), 18, ivory, creamLow);
                    m.Capsule(new Vector2(31, 35.5f), new Vector2(69, 73.5f), 14, H(0xfffbe9), H(0xf9e9c7));
                    m.Capsule(new Vector2(31, 73.5f), new Vector2(69, 35.5f), 14, H(0xfffbe9), H(0xf9e9c7));
                    break;
                case Symbol.Edit:
                    Disk(false);
                    m.Polygon(H(0xc86d00), H(0xb45d00), new Vector2(28, 20), new Vector2(23, 39), new Vector2(58, 80), new Vector2(78, 62), new Vector2(44, 24));
                    m.Polygon(ivory, creamLow, new Vector2(27, 25), new Vector2(26, 43), new Vector2(57, 79), new Vector2(75, 63), new Vector2(44, 28));
                    m.Polygon(H(0xfe6853), H(0xde231d), new Vector2(56, 77), new Vector2(65, 87), new Vector2(82, 72), new Vector2(73, 62));
                    m.Polygon(H(0xc47919), H(0x9e5b11), new Vector2(27, 25), new Vector2(32, 39), new Vector2(41, 30));
                    m.Capsule(new Vector2(35, 43), new Vector2(60, 71), 3, H(0xffffff), H(0xffe9bf));
                    break;
                case Symbol.Team:
                    var outer = Shield(new Rect(5, 3, 90, 94));
                    m.Shape(Shift(outer, new Vector2(0, -3)), new Color(0, .04f, .09f, .13f), new Color(0, .04f, .09f, .2f));
                    m.Shape(outer, H(0xffe633), H(0xc98b00));
                    m.Shape(Shield(new Rect(9, 8, 82, 87)), H(0xffda18), H(0xffb300));
                    m.Shape(Shield(new Rect(17, 17, 66, 70)), H(0xffc516), H(0xffa700));
                    break;
                case Symbol.Calendar:
                    m.Box(new Rect(5, 3, 90, 83), 11, H(0x135383), H(0x06384e));
                    m.Box(new Rect(5, 7, 90, 83), 11, H(0x25d5ff), H(0x0070b9));
                    m.Box(new Rect(10, 10, 80, 72), 8, H(0x009de4), H(0x0065a4));
                    m.Box(new Rect(13, 16, 74, 51), 4, ivory, H(0xe5f0e7));
                    m.Capsule(new Vector2(26, 83), new Vector2(26, 95), 9, H(0x005b99), H(0x003a6e));
                    m.Capsule(new Vector2(74, 83), new Vector2(74, 95), 9, H(0x005b99), H(0x003a6e));
                    m.Capsule(new Vector2(25, 85), new Vector2(25, 93), 3, H(0x81e9ff), H(0x36ccfa));
                    m.Capsule(new Vector2(73, 85), new Vector2(73, 93), 3, H(0x81e9ff), H(0x36ccfa));
                    for (int y = 0; y < 2; y++) for (int x = 0; x < 3; x++)
                        m.Box(new Rect(23 + x * 21, 25 + y * 22, 12, 13), 2, H(0x00679e), H(0x003f6c));
                    break;
                case Symbol.Target:
                    ShadowOval(new Rect(8, 0, 87, 93));
                    m.Ellipse(new Rect(9, 3, 86, 92), H(0xfffbeb), H(0xcfb98c));
                    m.Ellipse(new Rect(15, 10, 73, 79), ivory, H(0xf4dfbb));
                    m.Ellipse(new Rect(22, 17, 59, 64), H(0xff5547), H(0xc51e18));
                    m.Ellipse(new Rect(32, 27, 39, 43), H(0xfff7dc), H(0xf0d9a7));
                    m.Ellipse(new Rect(41, 37, 21, 23), H(0xff6150), H(0xd8281c));
                    m.Ellipse(new Rect(47, 43, 9, 10), H(0xffecb4), H(0xf9d982));
                    m.Capsule(new Vector2(47, 56), new Vector2(15, 85), 7, H(0xce9523), H(0x8f5a13));
                    m.Capsule(new Vector2(46, 58), new Vector2(15, 87), 5, H(0xfff8de), H(0xf1ca73));
                    m.Polygon(H(0x29d3ff), H(0x0078bf), new Vector2(0, 75), new Vector2(17, 72), new Vector2(29, 82), new Vector2(12, 88));
                    m.Polygon(H(0x39dcff), H(0x008bcc), new Vector2(11, 99), new Vector2(10, 83), new Vector2(23, 71), new Vector2(26, 91));
                    break;
                case Symbol.Heart:
                    m.Shape(ProfileMesh.Heart(new Rect(0, -2, 100, 98)), new Color(.2f, 0, 0, .15f), new Color(.2f, 0, 0, .25f));
                    m.Shape(ProfileMesh.Heart(new Rect(0, 2, 100, 98)), H(0xff6c59), H(0xb90010), .03f);
                    m.Shape(ProfileMesh.Heart(new Rect(3, 6, 94, 92)), H(0xff302c), H(0xd50716), .16f);
                    m.Capsule(new Vector2(17, 66), new Vector2(25, 80), 6, new Color(1, .85f, .76f, .70f), new Color(1, .65f, .61f, .1f));
                    break;
            }
        }
        private static Color H(int rgb) => ProfileMesh.H(rgb);
        private static List<Vector2> Shift(List<Vector2> p, Vector2 offset) { for (int i = 0; i < p.Count; i++) p[i] += offset; return p; }
        private static List<Vector2> Shield(Rect r)
        {
            Vector2 P(float x, float y) => new Vector2(r.xMin + x * r.width, r.yMin + y * r.height);
            return new List<Vector2> { P(1, .93f), P(.95f, 1), P(.05f, 1), P(0, .93f), P(0, .31f), P(.08f, .22f), P(.5f, 0), P(.92f, .22f), P(1, .31f) };
        }
    }
}

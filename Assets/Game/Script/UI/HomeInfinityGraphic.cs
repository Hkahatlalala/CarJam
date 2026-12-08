using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>Fresh native glossy heart, with an optional raised infinity ribbon.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class HomeInfinityGraphic : MaskableGraphic
    {
        [SerializeField] private bool infinite = true;
        public bool IsInfinite => infinite;

        public void Configure(bool value)
        {
            if (infinite == value) return;
            infinite = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect r = HomeVectorMesh.Fit(rectTransform.rect, 1.05f);
            var shape = new List<Vector2>(144);
            for (int i = 0; i < 144; i++)
            {
                float t = i * Mathf.PI * 2 / 144;
                float x = 16 * Mathf.Pow(Mathf.Sin(t), 3), y = 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t);
                shape.Add(new Vector2(x / 32f, (y + 2.5f) / 29f));
            }
            Vector2 scale = new Vector2(r.width * .98f, r.height * .98f);
            var outer = HomeVectorMesh.Transform(shape, r.center, scale);
            HomeVectorMesh.Contour(mesh, HomeVectorMesh.Offset(outer, Vector2.down * r.height * .025f), new Color(.35f, 0, .015f, .13f), new Color(.28f, 0, .015f, .24f), color);
            HomeVectorMesh.Contour(mesh, outer, HomeVectorMesh.Hex(0xff574e), HomeVectorMesh.Hex(0xc5081f), color);
            var face = HomeVectorMesh.Transform(shape, r.center + Vector2.up * r.height * .005f, scale * .96f);
            HomeVectorMesh.Contour(mesh, face, HomeVectorMesh.Hex(0xff625b), HomeVectorMesh.Hex(0xef122b), color);
            HomeVectorMesh.SoftEllipse(mesh, HomeVectorMesh.Relative(r, .14f, .65f, .29f, .13f), new Color(1, 1, 1, .42f), color);
            HomeVectorMesh.SoftEllipse(mesh, HomeVectorMesh.Relative(r, .19f, .72f, .17f, .055f), new Color(1, 1, 1, .30f), color);
            if (!infinite) return;

            var ribbon = new List<Vector2>(160);
            for (int i = 0; i < 160; i++)
            {
                float t = i * Mathf.PI * 2 / 160;
                ribbon.Add(r.center + new Vector2(Mathf.Cos(t) * r.width * .305f, Mathf.Sin(2 * t) * r.height * .155f - r.height * .025f));
            }
            HomeVectorMesh.Stroke(mesh, HomeVectorMesh.Offset(ribbon, Vector2.down * r.height * .022f), r.height * .132f, new Color(.56f, .08f, .03f, .32f), new Color(.44f, 0, .01f, .32f), color);
            HomeVectorMesh.Stroke(mesh, ribbon, r.height * .132f, HomeVectorMesh.Hex(0xfff8dc), HomeVectorMesh.Hex(0xcbb17d), color);
            HomeVectorMesh.Stroke(mesh, HomeVectorMesh.Offset(ribbon, Vector2.up * r.height * .005f), r.height * .106f, HomeVectorMesh.Hex(0xffffeb), HomeVectorMesh.Hex(0xffe8b7), color);
        }
    }
}

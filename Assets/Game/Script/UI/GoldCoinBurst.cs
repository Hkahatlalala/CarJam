using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    // Pooled native UI geometry: overlapping blinks remain independent even at low FPS.
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class GoldCoinBurst : MaskableGraphic
    {
        private readonly float[] starts = new float[12];
        private int cursor;
        public int BurstCount { get; private set; }
        protected override void OnEnable() { base.OnEnable(); raycastTarget = false; for (int i = 0; i < starts.Length; i++) starts[i] = -100; }
        public void Burst() { starts[cursor] = Time.unscaledTime; cursor = (cursor + 1) % starts.Length; BurstCount++; SetVerticesDirty(); }
        private void Update() { for (int i = 0; i < starts.Length; i++) if (Time.unscaledTime - starts[i] < .45f) { SetVerticesDirty(); return; } }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 0; i < starts.Length; i++)
            {
                float t = (Time.unscaledTime - starts[i]) / .45f;
                if (t < 0 || t >= 1) continue;
                float alpha = 1 - t;
                if (t < .22f)
                {
                    int first = mesh.currentVertCount;
                    mesh.AddVert(Vector2.zero, new Color(1, .98f, .72f, .42f * (1 - t / .22f)), Vector2.zero);
                    for (int j = 0; j < 32; j++) { float a = j * Mathf.PI * 2 / 32; mesh.AddVert(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 47, Color.clear, Vector2.zero); }
                    for (int j = 0; j < 32; j++) mesh.AddTriangle(first, first + 1 + j, first + 1 + (j + 1) % 32);
                }
                for (int j = 0; j < 8; j++)
                {
                    float angle = j * Mathf.PI * .25f + i * .27f;
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 point = direction * Mathf.Lerp(25, 92, 1 - (1 - t) * (1 - t));
                    float size = (j % 2 == 0 ? 9 : 6) * (1 - t);
                    int first = mesh.currentVertCount;
                    mesh.AddVert(point, new Color(1, 1, .9f, alpha), Vector2.zero);
                    mesh.AddVert(point + Vector2.up * size, new Color(1, .88f, .25f, 0), Vector2.zero);
                    mesh.AddVert(point + Vector2.right * size * .55f, new Color(1, .88f, .25f, .1f * alpha), Vector2.zero);
                    mesh.AddVert(point - Vector2.up * size, new Color(1, .88f, .25f, 0), Vector2.zero);
                    mesh.AddVert(point - Vector2.right * size * .55f, new Color(1, .88f, .25f, .1f * alpha), Vector2.zero);
                    for (int k = 0; k < 4; k++) mesh.AddTriangle(first, first + 1 + k, first + 1 + (k + 1) % 4);
                }
            }
        }
    }
}

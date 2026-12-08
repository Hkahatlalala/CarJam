using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class HeartIconGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect box = rectTransform.rect;
            mesh.AddVert(new Vector3(box.center.x, box.center.y - box.height * .1f), color, Vector2.zero);
            const int segments = 48;
            for (int i = 0; i <= segments; i++)
            {
                float t = i * Mathf.PI * 2 / segments;
                float x = 16 * Mathf.Pow(Mathf.Sin(t), 3);
                float y = 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t);
                mesh.AddVert(new Vector3(box.center.x + x / 32 * box.width, box.center.y + (y + 2.5f) / 29 * box.height), color, Vector2.zero);
                if (i > 0) mesh.AddTriangle(0, i, i + 1);
            }
        }
    }
}

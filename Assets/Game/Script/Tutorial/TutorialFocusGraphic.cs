using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    // Presentation only: the original target button and four blocking masks retain input ownership.
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialFocusGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect r = rectTransform.rect;
            Add(r.xMin, r.yMin, 0, 0); Add(r.xMin, r.yMax, 0, 1);
            Add(r.xMax, r.yMax, 1, 1); Add(r.xMax, r.yMin, 1, 0);
            mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(0, 2, 3);
            void Add(float x, float y, float u, float v)
            {
                UIVertex vertex = UIVertex.simpleVert;
                vertex.position = new Vector3(x, y); vertex.color = color;
                vertex.uv0 = new Vector4(u, v, 0, 0);
                vertex.uv1 = new Vector4(11, 28, r.width, r.height);
                mesh.AddVert(vertex);
            }
        }
    }
}

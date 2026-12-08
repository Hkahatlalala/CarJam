using UnityEngine;
using UnityEngine.UI;

namespace CarJam
{
    [AddComponentMenu("CarJam/UI/Tutorial Arrow")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialArrowGraphic : MaskableGraphic
    {
        [SerializeField] private Color outlineColor = Color.white;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            Add(r.xMin, r.yMin, 0, 0); Add(r.xMin, r.yMax, 0, 1);
            Add(r.xMax, r.yMax, 1, 1); Add(r.xMax, r.yMin, 1, 0);
            mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(0, 2, 3);
            void Add(float x, float y, float u, float v)
            {
                UIVertex vertex = UIVertex.simpleVert;
                vertex.position = new Vector3(x, y); vertex.color = color;
                vertex.uv0 = new Vector4(u, v, outlineColor.a, 0);
                vertex.uv1 = new Vector4(14, 0, r.width, r.height);
                mesh.AddVert(vertex);
            }
        }
    }
}

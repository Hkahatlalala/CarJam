using UnityEngine;
using UnityEngine.UI;
namespace CarJam
{
    // Whole analytic cloud; no source screenshot pixels or stretched edge strips.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HomeCloudGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var r=rectTransform.rect;mesh.AddVert(new Vector3(r.xMin,r.yMin),color,new Vector2(0,0));mesh.AddVert(new Vector3(r.xMin,r.yMax),color,new Vector2(0,1));mesh.AddVert(new Vector3(r.xMax,r.yMax),color,new Vector2(1,1));mesh.AddVert(new Vector3(r.xMax,r.yMin),color,new Vector2(1,0));mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);
        }
    }
}

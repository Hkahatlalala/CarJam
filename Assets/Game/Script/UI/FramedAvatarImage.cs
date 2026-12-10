using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace CarJam
{
    /// <summary>Contains the visible portrait inside the frame; sprite changes preserve the same centre and margin.</summary>
    public sealed class FramedAvatarImage : Image
    {
        [SerializeField] private HomeSkinAssets skin;
        public void Configure(HomeSkinAssets assets) { skin = assets; preserveAspect = true; raycastTarget = false; SetVerticesDirty(); }
        public Rect PortraitBounds
        {
            get
            {
                if (skin != null && skin.homeAvatars != null && skin.homeAvatarBounds != null)
                    for (int i = 0; i < skin.homeAvatars.Length && i < skin.homeAvatarBounds.Length; i++)
                        if (skin.homeAvatars[i] == sprite && skin.homeAvatarBounds[i].width > 0) return skin.homeAvatarBounds[i];
                return new Rect(0, 0, 1, 1);
            }
        }
        public Rect SafePortraitRect
        {
            get
            {
                Rect r = GetPixelAdjustedRect();
                // This rectangle is wholly inside the rounded opening, including its corners.
                return new Rect(r.xMin + r.width * .17f, r.yMin + r.height * .19f, r.width * .66f, r.height * .63f);
            }
        }
        public Rect DrawingRect
        {
            get
            {
                Rect available = SafePortraitRect, bounds = PortraitBounds;
                if (sprite == null) return available;
                Vector2 pixels = Vector2.Scale(bounds.size, sprite.rect.size);
                float scale = Mathf.Min(available.width / Mathf.Max(1, pixels.x), available.height / Mathf.Max(1, pixels.y));
                Vector2 size = pixels * scale;
                return new Rect(available.center - size * .5f, size);
            }
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); if (sprite == null) return;
            Rect r = DrawingRect, bounds = PortraitBounds; Vector4 uv = DataUtility.GetOuterUV(sprite);
            float left = Mathf.Lerp(uv.x, uv.z, bounds.xMin), right = Mathf.Lerp(uv.x, uv.z, bounds.xMax);
            float bottom = Mathf.Lerp(uv.y, uv.w, bounds.yMin), top = Mathf.Lerp(uv.y, uv.w, bounds.yMax);
            mesh.AddVert(new Vector3(r.xMin, r.yMin), color, new Vector2(left, bottom));
            mesh.AddVert(new Vector3(r.xMin, r.yMax), color, new Vector2(left, top));
            mesh.AddVert(new Vector3(r.xMax, r.yMax), color, new Vector2(right, top));
            mesh.AddVert(new Vector3(r.xMax, r.yMin), color, new Vector2(right, bottom));
            mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(2, 3, 0);
        }
    }
}

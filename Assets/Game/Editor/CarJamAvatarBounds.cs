#if UNITY_EDITOR
using System.Collections.Generic;
using CarJam;
using UnityEditor;
using UnityEngine;

namespace CarJamEditor
{
    internal static class CarJamAvatarBounds
    {
        // Ignore detached atlas specks. Use the main connected portrait and retain padding for its soft edge.
        public static void Refresh(HomeSkinAssets skin)
        {
            var texture = skin.homeAvatars[0].texture;
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
            bool readable = importer.isReadable;
            try
            {
                if (!readable) { importer.isReadable = true; importer.SaveAndReimport(); }
                var pixels = texture.GetPixels32(); skin.homeAvatarBounds = new Rect[skin.homeAvatars.Length];
                for (int i = 0; i < skin.homeAvatars.Length; i++) skin.homeAvatarBounds[i] = MainPortrait(pixels, texture.width, texture.height, skin.homeAvatars[i].rect);
                EditorUtility.SetDirty(skin);
            }
            finally { if (!readable) { importer.isReadable = false; importer.SaveAndReimport(); } }
        }
        private static Rect MainPortrait(Color32[] pixels, int width, int height, Rect sprite)
        {
            int ox = Mathf.CeilToInt(sprite.x), oy = Mathf.CeilToInt(sprite.y);
            int w = Mathf.FloorToInt(sprite.xMax) - ox, h = Mathf.FloorToInt(sprite.yMax) - oy;
            var visited = new bool[w * h]; var queue = new Queue<int>(); int best = 0;
            int minX = 0, minY = 0, maxX = w - 1, maxY = h - 1;
            for (int start = 0; start < visited.Length; start++)
            {
                if (visited[start] || pixels[(oy + start / w) * width + ox + start % w].a < 90) continue;
                int count = 0, lx = w, ly = h, rx = 0, ry = 0;
                visited[start] = true; queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    int p = queue.Dequeue(), x = p % w, y = p / w; count++;
                    lx = Mathf.Min(lx, x); rx = Mathf.Max(rx, x); ly = Mathf.Min(ly, y); ry = Mathf.Max(ry, y);
                    Visit(x - 1, y); Visit(x + 1, y); Visit(x, y - 1); Visit(x, y + 1);
                }
                if (count > best) { best = count; minX = lx; minY = ly; maxX = rx; maxY = ry; }
            }
            const int padding = 8;
            float left = Mathf.Max(sprite.x, ox + minX - padding), bottom = Mathf.Max(sprite.y, oy + minY - padding);
            float right = Mathf.Min(sprite.xMax, ox + maxX + padding + 1), top = Mathf.Min(sprite.yMax, oy + maxY + padding + 1);
            return new Rect((left - sprite.x) / sprite.width, (bottom - sprite.y) / sprite.height, (right - left) / sprite.width, (top - bottom) / sprite.height);
            void Visit(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h) return;
                int p = y * w + x; if (visited[p]) return; visited[p] = true;
                if (pixels[(oy + y) * width + ox + x].a >= 90) queue.Enqueue(p);
            }
        }
    }
}
#endif

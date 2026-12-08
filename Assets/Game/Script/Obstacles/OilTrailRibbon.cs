using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarJam
{
    /// <summary>One connected, short-lived strip per car. No colliders or per-frame allocations.</summary>
    [DisallowMultipleComponent]
    public sealed class OilTrailRibbon : MonoBehaviour
    {
        private const int Capacity = 192;
        private struct Point
        {
            public Vector3 Local;
            public RoadTile Tile;
            public Transform Art;
            public double Born;
            public float Along;
            public Vector3 World
            {
                get
                {
                    if (Tile == null) return Local;
                    Transform art = Art != null ? Art : Tile.transform.Find("TileVisuals");
                    return Tile.transform.TransformPoint(Local + Vector3.up * (art != null ? art.localPosition.y : 0f));
                }
            }
            public Vector3 OnRoad(Vector3 position)
            {
                if (Tile == null) return position;
                Vector3 local = Tile.transform.InverseTransformPoint(position);
                Vector2 p = new Vector2(local.x, local.z);
                Vector2 closest = new Vector2(0f, Mathf.Clamp(p.y, -.5f, .5f));
                if (Tile.Type == RoadType.L)
                {
                    closest = new Vector2(0, Mathf.Clamp(p.y, .28f, .5f));
                    Pick(new Vector2(Mathf.Clamp(p.x, .28f, .5f), 0));
                    float angle = Mathf.Atan2(p.y - .28f, p.x - .28f);
                    if (angle < 0f) angle += Mathf.PI * 2f;
                    angle = Mathf.Clamp(angle, Mathf.PI, Mathf.PI * 1.5f);
                    Pick(new Vector2(.28f + Mathf.Cos(angle) * .28f, .28f + Mathf.Sin(angle) * .28f));
                }
                else if (Tile.Type == RoadType.Cross || Tile.Type == RoadType.T)
                    Pick(new Vector2(Mathf.Clamp(p.x, Tile.Type == RoadType.Cross ? -.5f : 0f, .5f), 0));
                Vector2 offset = p - closest;
                if (offset.sqrMagnitude > .185f * .185f) p = closest + offset.normalized * .185f;
                local.x = p.x; local.z = p.y;
                return Tile.transform.TransformPoint(local);
                void Pick(Vector2 candidate) { if ((p - candidate).sqrMagnitude < (p - closest).sqrMagnitude) closest = candidate; }
            }
        }
        private readonly List<Vector3> route = new List<Vector3>(64);
        private readonly List<Vector3> centres = new List<Vector3>(Capacity + 1);
        private readonly Point[] samples = new Point[Capacity];
        private readonly List<Point> points = new List<Point>(Capacity + 1);
        private readonly List<Vector3> vertices = new List<Vector3>(Capacity * 2 + 32);
        private readonly List<Vector2> uv = new List<Vector2>(Capacity * 2 + 32);
        private readonly List<Color32> colors = new List<Color32>(Capacity * 2 + 32);
        private readonly List<int> triangles = new List<int>(Capacity * 6 + 64);
        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private Point head;
        private int first, count;
        private bool hasHead;
        private float halfWidth;
        private float along;
        public int SampleCount => count;

        public void Configure(Material material, float worldUnitsPerTile)
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "Continuous oil trail" }; mesh.MarkDynamic();
                gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                meshRenderer = gameObject.AddComponent<MeshRenderer>();
                meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
                meshRenderer.receiveShadows = false;
            }
            meshRenderer.sharedMaterial = material;
            halfWidth = worldUnitsPerTile * .1216f;
            Clear();
        }

        public void Sample(Vector3 position, Vector3 forward, GridManager grid, double now)
        {
            float lag = grid.WorldUnitsPerTile * .26f;
            if (route.Count == 0) route.Add(position - forward * lag);
            if ((route[route.Count - 1] - position).sqrMagnitude > .000001f) route.Add(position);
            Vector3 rear = position;
            float remaining = lag;
            int keepFrom = 0;
            for (int i = route.Count - 1; i > 0; i--)
            {
                float distance = Vector3.Distance(route[i], route[i - 1]);
                if (distance >= remaining)
                { rear = Vector3.Lerp(route[i], route[i - 1], remaining / Mathf.Max(distance, .00001f)); keepFrom = i - 1; break; }
                remaining -= distance; rear = route[i - 1];
            }
            if (keepFrom > 0) route.RemoveRange(0, keepFrom);
            if (route.Count > 96)
                for (int i = route.Count - 2; i > 0; i -= 2) route.RemoveAt(i);
            position = rear;
            RoadTile tile = grid.GetTile(grid.WorldToCoordinate(position));
            if (tile == null) return;
            Vector3 local = tile.transform.InverseTransformPoint(position); local.y = .096f;
            var point = new Point { Local = local, Tile = tile, Art = tile.transform.Find("TileVisuals"), Born = now, Along = along };
            if (count == 0 || Vector3.SqrMagnitude(samples[(first + count - 1) % Capacity].World - point.World) >=
                grid.WorldUnitsPerTile * grid.WorldUnitsPerTile * .001225f)
            {
                if (count > 0) along += Vector3.Distance(samples[(first + count - 1) % Capacity].World, point.World) / grid.WorldUnitsPerTile;
                point.Along = along;
                if (count == Capacity) { first = (first + 1) % Capacity; count--; }
                samples[(first + count) % Capacity] = point; count++;
            }
            head = point; hasHead = true;
        }

        public void Rebuild(double now)
        {
            while (count > 0 && now - samples[first].Born >= OilLeakSystem.TrailLifetimeSeconds)
            { samples[first] = default; first = (first + 1) % Capacity; count--; }
            points.Clear();
            for (int i = 0; i < count; i++) points.Add(samples[(first + i) % Capacity]);
            if (hasHead && now - head.Born < OilLeakSystem.TrailLifetimeSeconds &&
                (points.Count == 0 || (head.World - points[points.Count - 1].World).sqrMagnitude > .000001f)) points.Add(head);
            vertices.Clear(); uv.Clear(); colors.Clear(); triangles.Clear();
            if (points.Count >= 2)
            {
                centres.Clear();
                for (int i = 0; i < points.Count; i++)
                {
                    // Convex smoothing rounds a turn toward the road, never extrapolating the swinging rear bumper.
                    Vector3 centre = points[i].World;
                    if (i > 0 && i < points.Count - 1)
                    {
                        centre = Vector3.zero;
                        for (int k = -3; k <= 3; k++) centre += points[Mathf.Clamp(i + k, 0, points.Count - 1)].World * (4 - Mathf.Abs(k));
                        centre /= 16f;
                    }
                    centres.Add(points[i].OnRoad(centre));
                }
                float distance = 0f;
                for (int i = 0; i < points.Count; i++)
                {
                    Vector3 centre = centres[i];
                    Vector3 direction = Tangent(i);
                    Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
                    float phase = points[i].Along;
                    float width = halfWidth * (1f + .13f * Mathf.Sin(phase * 7.1f) + .06f * Mathf.Sin(phase * 13.7f));
                    centre = points[i].OnRoad(centre + side * (halfWidth * .18f * Mathf.Sin(phase * 8.3f)));
                    if (i > 0) distance += Vector3.Distance(points[i - 1].World, centre);
                    Add(points[i].OnRoad(centre - side * width), new Vector2(0f, distance), points[i].Born, now);
                    Add(points[i].OnRoad(centre + side * width), new Vector2(1f, distance), points[i].Born, now);
                    if (i == 0) continue;
                    int a = (i - 1) * 2, b = i * 2;
                    triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                    triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
                }
                Cap(0, -Tangent(0), 0f, now);
                Cap(points.Count - 1, Tangent(points.Count - 1), distance, now);
            }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
            meshRenderer.enabled = vertices.Count > 0;
        }

        private Vector3 Tangent(int i)
        {
            Vector3 direction = centres[Mathf.Min(i + 1, points.Count - 1)] - centres[Mathf.Max(0, i - 1)];
            direction.y = 0f;
            return direction.sqrMagnitude > .000001f ? direction.normalized : Vector3.forward;
        }
        private void Cap(int index, Vector3 direction, float distance, double now)
        {
            Vector3 centre = centres[index], side = Vector3.Cross(Vector3.up, direction);
            float width = Vector3.Distance(transform.TransformPoint(vertices[index * 2]), transform.TransformPoint(vertices[index * 2 + 1])) * .5f;
            centre = (transform.TransformPoint(vertices[index * 2]) + transform.TransformPoint(vertices[index * 2 + 1])) * .5f;
            int start = vertices.Count;
            Add(centre, new Vector2(.5f, distance), points[index].Born, now);
            for (int step = 0; step <= 8; step++)
            {
                float angle = step * Mathf.PI / 8f;
                Vector3 edge = points[index].OnRoad(centre + (side * Mathf.Cos(angle) + direction * Mathf.Sin(angle)) * width);
                if (step == 0) edge = transform.TransformPoint(vertices[index * 2 + (index == 0 ? 0 : 1)]);
                if (step == 8) edge = transform.TransformPoint(vertices[index * 2 + (index == 0 ? 1 : 0)]);
                Add(edge,
                    new Vector2(.5f + .5f * Mathf.Cos(angle), distance), points[index].Born, now);
                if (step == 0) continue;
                triangles.Add(start); triangles.Add(start + step); triangles.Add(start + step + 1);
            }
        }
        private void Add(Vector3 position, Vector2 texture, double born, double now)
        {
            vertices.Add(transform.InverseTransformPoint(position)); uv.Add(texture);
            byte life = (byte)Mathf.RoundToInt(Mathf.Clamp01(1f - (float)(now - born) / OilLeakSystem.TrailLifetimeSeconds) * 255f);
            colors.Add(new Color32(255, 255, 255, life));
        }
        public void Clear()
        {
            System.Array.Clear(samples, 0, samples.Length); first = count = 0; hasHead = false; head = default;
            points.Clear(); centres.Clear(); route.Clear(); along = 0f;
            if (mesh != null) mesh.Clear();
            if (meshRenderer != null) meshRenderer.enabled = false;
        }
        private void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}

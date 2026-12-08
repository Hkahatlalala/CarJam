using System.Collections.Generic;
using UnityEngine;

namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class GridManager : MonoBehaviour
    {
        [Header("Grid")]
        [SerializeField] private Transform gridRoot;
        [SerializeField, Min(0.0001f)] private float cellSize = 1f;
        [SerializeField, Min(0f)] private float alignmentTolerance = 0.01f;
        [SerializeField] private bool rebuildOnAwake = true;

        private readonly Dictionary<Vector2Int, RoadTile> tilesByCoordinate =
            new Dictionary<Vector2Int, RoadTile>();
        private readonly List<RoadTile> tiles = new List<RoadTile>();
        private readonly HashSet<RoadTile> rockTiles = new HashSet<RoadTile>();
        private readonly Queue<RoadTile> bfsQueue = new Queue<RoadTile>(64);
        private readonly Dictionary<RoadTile,int> bfsDistances = new Dictionary<RoadTile,int>(64);

        private Vector2 lowerLeftLocalOrigin;
        private bool hasOrigin;

        public Transform GridRoot => gridRoot;
        public float CellSize => cellSize;
        public float WorldUnitsPerTile => gridRoot != null
            ? gridRoot.TransformVector(Vector3.right * cellSize).magnitude
            : cellSize;
        public IReadOnlyList<RoadTile> Tiles => tiles;
        public Vector2 LowerLeftLocalOrigin => lowerLeftLocalOrigin;
        public bool IsBuilt => hasOrigin && tilesByCoordinate.Count > 0;

        private void Awake()
        {
            if (rebuildOnAwake)
            {
                Rebuild();
            }
        }

        private void OnValidate()
        {
            cellSize = Mathf.Max(0.0001f, cellSize);
            alignmentTolerance = Mathf.Max(0f, alignmentTolerance);
        }

        public bool Rebuild()
        {
            tilesByCoordinate.Clear();
            tiles.Clear();
            rockTiles.Clear();
            bfsQueue.Clear();bfsDistances.Clear();
            hasOrigin = false;

            if (gridRoot == null)
            {
                Debug.LogError("GridManager requires a Grid Root reference.", this);
                return false;
            }

            if (cellSize <= Mathf.Epsilon)
            {
                Debug.LogError("GridManager Cell Size must be greater than zero.", this);
                return false;
            }

            var discoveredTiles = gridRoot.GetComponentsInChildren<RoadTile>(true);
            if (discoveredTiles.Length == 0)
            {
                Debug.LogError("Grid Root does not contain any RoadTile components.", this);
                return false;
            }

            var minimumX = float.PositiveInfinity;
            var minimumZ = float.PositiveInfinity;
            var homeCount = 0;
            foreach (var tile in discoveredTiles)
            {
                if (tile == null)
                {
                    continue;
                }

                var localPosition = gridRoot.InverseTransformPoint(tile.transform.position);
                minimumX = Mathf.Min(minimumX, localPosition.x);
                minimumZ = Mathf.Min(minimumZ, localPosition.z);
            }

            if (float.IsInfinity(minimumX) || float.IsInfinity(minimumZ))
            {
                Debug.LogError("Grid Root does not contain any valid RoadTile components.", this);
                return false;
            }

            lowerLeftLocalOrigin = new Vector2(minimumX, minimumZ);
            hasOrigin = true;

            var valid = true;
            var tilesLayer = LayerMask.NameToLayer("Tiles");
            if (tilesLayer < 0)
            {
                Debug.LogError("Required layer 'Tiles' does not exist.", this);
                valid = false;
            }

            foreach (var tile in discoveredTiles)
            {
                if (tile == null)
                {
                    continue;
                }

                tiles.Add(tile);
                if (tile.GetComponentInChildren<RockObstacle>(true) != null) rockTiles.Add(tile);
                tile.RefreshHomeStatus();
                if (tile.IsHome)
                {
                    homeCount++;
                    HomeGoal goal = tile.HomeGoal;
                    Collider goalCollider = goal != null ? goal.GetComponent<Collider>() : null;
                    if (goal == null || goal.Tile != tile || goalCollider == null ||
                        !goalCollider.isTrigger)
                    {
                        Debug.LogError(
                            $"Home tile '{tile.name}' requires a child HomeGoal on a trigger Collider.",
                            tile);
                        valid = false;
                    }
                }

                if (tilesLayer >= 0 && tile.gameObject.layer != tilesLayer)
                {
                    Debug.LogError(
                        $"RoadTile '{tile.name}' root must use the 'Tiles' layer.",
                        tile);
                    valid = false;
                }

                if (!tile.TryGetComponent<BoxCollider>(out _))
                {
                    Debug.LogError(
                        $"RoadTile '{tile.name}' root requires a BoxCollider for tile raycasts.",
                        tile);
                    valid = false;
                }

                var localPosition = gridRoot.InverseTransformPoint(tile.transform.position);
                var coordinate = LocalPositionToCoordinate(localPosition);
                tile.SetCoordinate(coordinate);

                var expectedX = lowerLeftLocalOrigin.x + coordinate.x * cellSize;
                var expectedZ = lowerLeftLocalOrigin.y + coordinate.y * cellSize;
                if (Mathf.Abs(localPosition.x - expectedX) > alignmentTolerance ||
                    Mathf.Abs(localPosition.z - expectedZ) > alignmentTolerance)
                {
                    Debug.LogError(
                        $"RoadTile '{tile.name}' at local ({localPosition.x:F3}, {localPosition.z:F3}) " +
                        $"is not aligned to Cell Size {cellSize:F3} from lower-left origin " +
                        $"({lowerLeftLocalOrigin.x:F3}, {lowerLeftLocalOrigin.y:F3}).",
                        tile);
                    valid = false;
                }

                if (tilesByCoordinate.TryGetValue(coordinate, out var existingTile))
                {
                    Debug.LogError(
                        $"Duplicate grid coordinate {coordinate}: '{existingTile.name}' and " +
                        $"'{tile.name}'.",
                        tile);
                    valid = false;
                    continue;
                }

                tilesByCoordinate.Add(coordinate, tile);
            }

            if (homeCount == 0)
            {
                Debug.LogError(
                    "Grid requires at least one Home tile with a child HomeGoal component.",
                    this);
                valid = false;
            }

            return valid;
        }

        public bool RebuildGrid()
        {
            return Rebuild();
        }

        public RoadTile GetTile(Vector2Int coordinate)
        {
            tilesByCoordinate.TryGetValue(coordinate, out var tile);
            return tile;
        }

        public bool TryGetTile(Vector2Int coordinate, out RoadTile tile)
        {
            return tilesByCoordinate.TryGetValue(coordinate, out tile);
        }

        public RoadTile GetNeighbour(RoadTile tile, Direction direction)
        {
            if (tile == null)
            {
                return null;
            }

            return GetTile(tile.Coordinate + direction.ToOffset());
        }

        public bool AreConnected(RoadTile tile, Direction direction)
        {
            var neighbour = GetNeighbour(tile, direction);
            return CanEnterByRoad(neighbour) && tile.IsOpen(direction) && neighbour.IsOpen(direction.Opposite());
        }

        public bool AreConnected(RoadTile tileA, RoadTile tileB)
        {
            if (tileA == null || tileB == null ||
                !TryGetDirection(tileB.Coordinate - tileA.Coordinate, out var direction))
            {
                return false;
            }

            if (GetNeighbour(tileA, direction) != tileB)
            {
                return false;
            }

            return CanEnterByRoad(tileB) && tileA.IsOpen(direction) && tileB.IsOpen(direction.Opposite());
        }

        public static bool CanEnterByRoad(RoadTile tile) => tile != null &&
            (tile.Portal == null || tile.Portal.IsEntrance) &&
            (tile.Mechanic == null || !tile.Mechanic.IsClosedDoor);
        public static RoadTile TraversalArrival(RoadTile tile) => tile != null && tile.Portal != null && tile.Portal.IsEntrance
            ? tile.Portal.Destination != null ? tile.Portal.Destination.Tile : null : tile;

        public IEnumerable<RoadTile> GetConnectedNeighbours(RoadTile tile)
        {
            if (tile == null)
            {
                yield break;
            }

            foreach (var direction in DirectionUtility.All)
            {
                var neighbour = GetNeighbour(tile, direction);
                if (neighbour != null && AreConnected(tile, neighbour))
                {
                    yield return neighbour;
                }
            }
        }

        public Vector2Int WorldToCoordinate(Vector3 worldPosition)
        {
            return TryWorldToCoordinate(worldPosition, out var coordinate)
                ? coordinate
                : Vector2Int.zero;
        }

        public bool TryWorldToCoordinate(Vector3 worldPosition, out Vector2Int coordinate)
        {
            if (gridRoot == null || !hasOrigin || cellSize <= Mathf.Epsilon)
            {
                coordinate = Vector2Int.zero;
                return false;
            }

            var localPosition = gridRoot.InverseTransformPoint(worldPosition);
            coordinate = LocalPositionToCoordinate(localPosition);
            return true;
        }

        public Vector3 GetTileCenter(RoadTile tile)
        {
            return tile != null ? tile.transform.position : Vector3.zero;
        }

        public Vector3 GetTileCenter(RoadTile tile, float y)
        {
            var center = GetTileCenter(tile);
            center.y = y;
            return center;
        }

        public Vector3 GetCoordinateCenter(Vector2Int coordinate, float y)
        {
            if (gridRoot == null || !hasOrigin)
            {
                return new Vector3(0f, y, 0f);
            }

            var localCenter = new Vector3(
                lowerLeftLocalOrigin.x + coordinate.x * cellSize,
                0f,
                lowerLeftLocalOrigin.y + coordinate.y * cellSize);
            var worldCenter = gridRoot.TransformPoint(localCenter);
            worldCenter.y = y;
            return worldCenter;
        }

        public Vector3 GetTileEdge(RoadTile tile, Direction direction, float y)
        {
            var center = GetTileCenter(tile, y);
            if (gridRoot == null)
            {
                return center + direction.ToWorldVector() * (cellSize * 0.5f);
            }

            return center + gridRoot.TransformVector(
                direction.ToWorldVector() * (cellSize * 0.5f));
        }

        public Vector3 GetWorldDirection(Direction direction)
        {
            var localDirection = direction.ToWorldVector();
            return gridRoot != null
                ? gridRoot.TransformDirection(localDirection).normalized
                : localDirection;
        }

        public Vector3 DirectionToWorld(Direction direction)
        {
            return GetWorldDirection(direction);
        }

        public Vector3 WorldDirection(Direction direction)
        {
            return GetWorldDirection(direction);
        }

        public bool TryGetDirectionFromWorld(Vector3 worldDirection, out Direction direction)
        {
            var localDirection = gridRoot != null
                ? gridRoot.InverseTransformDirection(worldDirection)
                : worldDirection;
            return DirectionUtility.TryGetClosestDirection(localDirection, out direction);
        }

        // Thuat toan BFS de tim duong ngan nhat den Home tile
        public bool TryGetShortestDistanceToHome(RoadTile start, RoadTile blocked, out int distance)
        {
            return TryGetShortestDistanceToHome(start, blocked, null, out distance);
        }

        // Unity main thread only: each search completes synchronously before another car can use the buffers.
        public bool TryGetShortestDistanceToHome(RoadTile start, RoadTile blocked, CarController car, out int distance)
        {
            distance = -1;
            if (start == null || start == blocked || rockTiles.Contains(start) || !CanEnterByRoad(start) || GetTile(start.Coordinate) != start) return false;
            start = TraversalArrival(start);
            if (start == null || start == blocked || rockTiles.Contains(start)) return false;
            if (IsAcceptedHome(start, car)) { distance = 0; return true; }
            bfsQueue.Clear();bfsDistances.Clear();
            try
            {
                bfsQueue.Enqueue(start);bfsDistances.Add(start,0);
                while (bfsQueue.Count > 0)
                {
                    RoadTile current=bfsQueue.Dequeue();int currentDistance=bfsDistances[current];
                    if (IsAcceptedHome(current, car)) { distance = currentDistance; return true; }
                    for(int i=0;i<DirectionUtility.All.Count;i++)
                    {
                        Direction direction=DirectionUtility.All[i];RoadTile neighbour=GetNeighbour(current,direction);
                        if(!CanEnterByRoad(neighbour)||neighbour==blocked||rockTiles.Contains(neighbour)||
                            !current.IsOpen(direction)||!neighbour.IsOpen(direction.Opposite())) continue;
                        int nextDistance=currentDistance+1;
                        neighbour = TraversalArrival(neighbour);
                        if (neighbour == null || neighbour == blocked || rockTiles.Contains(neighbour) || bfsDistances.ContainsKey(neighbour)) continue;
                        bfsDistances.Add(neighbour,nextDistance);bfsQueue.Enqueue(neighbour);
                    }
                }
                return false;
            }
            finally { bfsQueue.Clear();bfsDistances.Clear(); }
        }

        private static bool IsAcceptedHome(RoadTile tile,CarController car)
        {
            return tile.IsHome && (car==null || tile.HomeGoal.CanAccept(car));
        }

        public bool TryGetShortestDistanceToHome(RoadTile start, out int distance)
        {
            return TryGetShortestDistanceToHome(start, null, out distance);
        }

        private Vector2Int LocalPositionToCoordinate(Vector3 localPosition)
        {
            return new Vector2Int(
                Mathf.RoundToInt((localPosition.x - lowerLeftLocalOrigin.x) / cellSize),
                Mathf.RoundToInt((localPosition.z - lowerLeftLocalOrigin.y) / cellSize));
        }

        private static bool TryGetDirection(Vector2Int offset, out Direction direction)
        {
            return DirectionUtility.TryFromOffset(offset, out direction);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace CarJam
{
    /// <summary>Searches virtual rotations, then verifies the car's actual junction choices before changing the board.</summary>
    public static class ShowLineRoutePlanner
    {
        public sealed class Plan
        {
            public readonly Dictionary<RoadTile, int> ClockwiseTurns = new Dictionary<RoadTile, int>();
            public readonly List<RoadTile> Tiles = new List<RoadTile>();
        }

        public static bool TryFind(GameManager game, CarController car, out Plan plan)
        {
            plan = null;
            if (game == null || game.GridManager == null || car == null || car.StartTile == null ||
                car.IsFinished || !game.Cars.ContainsReference(car)) return false;
            return new Search(game, car).Find(out plan);
        }

        private static bool ContainsReference(this IReadOnlyList<CarController> cars, CarController car)
        {
            for (int i = 0; i < cars.Count; i++) if (cars[i] == car) return true;
            return false;
        }

        private sealed class Search
        {
            private readonly GameManager game;
            private readonly GridManager grid;
            private readonly CarController car;
            private readonly Direction startHeading;
            private readonly HashSet<RoadTile> rocks = new HashSet<RoadTile>();
            private readonly HashSet<RoadTile> otherStarts = new HashSet<RoadTile>();
            private readonly HashSet<RoadTile> visited = new HashSet<RoadTile>();
            private readonly Dictionary<RoadTile, int> turns = new Dictionary<RoadTile, int>();
            private readonly Queue<RoadTile> queue = new Queue<RoadTile>();
            private readonly Dictionary<RoadTile, int> distances = new Dictionary<RoadTile, int>();
            private readonly List<RoadTile> homes = new List<RoadTile>();
            private readonly HashSet<int> searchDoors = new HashSet<int>();
            private readonly HashSet<int> traceDoors = new HashSet<int>();
            private int states, candidates;
            private Plan result;

            internal Search(GameManager game, CarController car)
            {
                this.game = game; grid = game.GridManager; this.car = car;
                grid.TryGetDirectionFromWorld(car.transform.forward, out startHeading);
                foreach (RoadTile tile in grid.Tiles)
                {
                    if (tile.GetComponentInChildren<RockObstacle>(true) != null) rocks.Add(tile);
                    if (Accepted(tile)) homes.Add(tile);
                }
                foreach (CarController other in game.Cars)
                    if (other != car && other.StartTile != null) otherStarts.Add(other.StartTile);
            }

            internal bool Find(out Plan plan)
            {
                if (homes.Count > 0) Visit(car.StartTile, startHeading, 0);
                plan = result;
                return plan != null;
            }

            private bool Visit(RoadTile tile, Direction arrival, int depth, bool teleported = false)
            {
                // Fixed caps bound the synchronous search even on large unsolvable maps.
                if (++states > 16000 || candidates >= 128 || tile == null || !tile.isActiveAndEnabled ||
                    rocks.Contains(tile) || visited.Contains(tile) || tile.IsAnimating || (!teleported && !RoadAllowed(tile, searchDoors)) ||
                    (game.OilLeaks != null && game.OilLeaks.IsHazardous(tile, car))) return false;
                if (car.HasBomb && depth > car.RemainingBombSteps) return false;
                visited.Add(tile);
                bool openedHere = tile.Mechanic != null && tile.Mechanic.Kind == DoorButtonKind.Button && searchDoors.Add(tile.Mechanic.Id);
                int options = tile.IsRotatable && !otherStarts.Contains(tile) ? 4 : 1;
                for (int count = 0; count < options; count++)
                {
                    turns[tile] = count;
                    if (depth > 0 && !teleported && !Open(tile, arrival.Opposite())) continue;
                    if (Accepted(tile))
                    {
                        candidates++;
                        if (TryTrace(out List<RoadTile> route))
                        {
                            result = new Plan();
                            result.Tiles.AddRange(route);
                            foreach (var entry in turns) result.ClockwiseTurns.Add(entry.Key, entry.Value);
                            return true;
                        }
                        continue;
                    }
                    if (car.HasBomb && depth >= car.RemainingBombSteps) continue;
                    if (tile.Portal != null && tile.Portal.IsEntrance)
                    {
                        RoadTile exitTile = tile.Portal.Destination != null ? tile.Portal.Destination.Tile : null;
                        if (Visit(exitTile, arrival, depth, true)) return true;
                        continue;
                    }
                    var exits = new List<Direction>(4);
                    if (depth == 0)
                    {
                        Direction heading = startHeading.RotateClockwise(count);
                        if (Open(tile, heading)) exits.Add(heading);
                    }
                    else
                    {
                        foreach (Direction direction in DirectionUtility.All)
                            if (direction != arrival.Opposite() && Open(tile, direction)) exits.Add(direction);
                        exits.Sort((a, b) => Heuristic(tile, a).CompareTo(Heuristic(tile, b)));
                    }
                    foreach (Direction exit in exits)
                        if (Visit(grid.GetNeighbour(tile, exit), exit, depth + 1)) return true;
                }
                if (openedHere) searchDoors.Remove(tile.Mechanic.Id);
                turns.Remove(tile); visited.Remove(tile);
                return false;
            }

            private int Heuristic(RoadTile tile, Direction direction)
            {
                Vector2Int next = tile.Coordinate + direction.ToOffset();
                int best = int.MaxValue;
                foreach (RoadTile home in homes)
                {
                    Vector2Int delta = home.Coordinate - next;
                    best = Mathf.Min(best, Mathf.Abs(delta.x) + Mathf.Abs(delta.y));
                }
                return best;
            }

            private bool Open(RoadTile tile, Direction direction)
            {
                if (tile == null) return false;
                turns.TryGetValue(tile, out int count);
                return tile.IsOpen(direction.RotateCounterClockwise(count));
            }
            private bool Connected(RoadTile tile, Direction direction, RoadTile next) =>
                RoadAllowed(next, traceDoors) && Open(tile, direction) && Open(next, direction.Opposite());
            private static bool RoadAllowed(RoadTile tile, HashSet<int> opened) => tile != null &&
                (tile.Portal == null || tile.Portal.IsEntrance) && (tile.Mechanic == null ||
                !tile.Mechanic.IsClosedDoor || opened.Contains(tile.Mechanic.Id));
            private bool Accepted(RoadTile tile) => tile.IsHome && tile.HomeGoal.CanAccept(car);

            private bool TryTrace(out List<RoadTile> route)
            {
                route = new List<RoadTile>(); traceDoors.Clear();
                RoadTile current = car.StartTile;
                Direction heading = startHeading.RotateClockwise(turns[current]);
                // Accepted routes never revisit a tile, so the runtime's second-visit fallback cannot diverge.
                int step = 0;
                for (int guard = 0; guard <= grid.Tiles.Count * 2; guard++)
                {
                    if (current == null || rocks.Contains(current) || route.Contains(current) ||
                        (game.OilLeaks != null && game.OilLeaks.IsHazardous(current, car))) return false;
                    route.Add(current);
                    if (current.Mechanic != null && current.Mechanic.Kind == DoorButtonKind.Button) traceDoors.Add(current.Mechanic.Id);
                    if (Accepted(current)) return true;
                    if (car.HasBomb && step >= car.RemainingBombSteps) return false;
                    if (current.Portal != null && current.Portal.IsEntrance)
                    {
                        current = GridManager.TraversalArrival(current);
                        continue;
                    }
                    Direction exit = heading;
                    if (step > 0)
                    {
                        bool foundRoute = false, foundConnected = false, foundOpen = false;
                        int bestDistance = int.MaxValue, bestPriority = int.MaxValue;
                        Direction connectedExit = heading, openExit = heading;
                        int connectedPriority = int.MaxValue, openPriority = int.MaxValue;
                        foreach (Direction direction in DirectionUtility.All)
                        {
                            if (direction == heading.Opposite() || !Open(current, direction)) continue;
                            int priority = Priority(heading, direction);
                            if (priority < openPriority) { openPriority = priority; openExit = direction; foundOpen = true; }
                            RoadTile next = grid.GetNeighbour(current, direction);
                            if (!Connected(current, direction, next)) continue;
                            if (priority < connectedPriority) { connectedPriority = priority; connectedExit = direction; foundConnected = true; }
                            if (Distance(next, current, out int distance) &&
                                (!foundRoute || distance < bestDistance || distance == bestDistance && priority < bestPriority))
                            {
                                foundRoute = true; bestDistance = distance; bestPriority = priority; exit = direction;
                            }
                        }
                        if (!foundRoute) exit = foundConnected ? connectedExit : foundOpen ? openExit : heading;
                    }
                    RoadTile target = grid.GetNeighbour(current, exit);
                    if (!Connected(current, exit, target)) return false;
                    current = target; heading = exit; step++;
                }
                return false;
            }

            private bool Distance(RoadTile start, RoadTile blocked, out int distance)
            {
                distance = -1; queue.Clear(); distances.Clear();
                if (start == null || start == blocked || rocks.Contains(start) || !RoadAllowed(start, traceDoors)) return false;
                start = GridManager.TraversalArrival(start);
                if (start == null || start == blocked || rocks.Contains(start)) return false;
                queue.Enqueue(start); distances.Add(start, 0);
                while (queue.Count > 0)
                {
                    RoadTile tile = queue.Dequeue(); int value = distances[tile];
                    if (Accepted(tile)) { distance = value; return true; }
                    foreach (Direction direction in DirectionUtility.All)
                    {
                        RoadTile next = grid.GetNeighbour(tile, direction);
                        if (next == null || next == blocked || rocks.Contains(next) ||
                            !Connected(tile, direction, next)) continue;
                        next = GridManager.TraversalArrival(next);
                        if (next == null || next == blocked || rocks.Contains(next) || distances.ContainsKey(next)) continue;
                        distances.Add(next, value + 1); queue.Enqueue(next);
                    }
                }
                return false;
            }
            private static int Priority(Direction heading, Direction direction) =>
                direction == heading ? 0 : direction == heading.Right() ? 1 : direction == heading.Left() ? 2 : 3;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CarJam
{
    public enum Direction
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }

    public static class DirectionUtility
    {
        private static readonly IReadOnlyList<Direction> CardinalDirections =
            Array.AsReadOnly(new[]
            {
                Direction.North,
                Direction.East,
                Direction.South,
                Direction.West
            });

        public static IReadOnlyList<Direction> All => CardinalDirections;

        public static Direction Opposite(this Direction direction)
        {
            return direction.RotateClockwise(2);
        }

        public static Direction Clockwise(this Direction direction)
        {
            return direction.RotateClockwise(1);
        }

        public static Direction CounterClockwise(this Direction direction)
        {
            return direction.RotateClockwise(-1);
        }

        public static Direction Right(this Direction direction)
        {
            return direction.Clockwise();
        }

        public static Direction Left(this Direction direction)
        {
            return direction.CounterClockwise();
        }

        public static Direction RotateClockwise(this Direction direction, int quarterTurns)
        {
            Validate(direction);
            return (Direction)(((int)direction + NormalizeQuarterTurns(quarterTurns)) % 4);
        }

        public static Direction RotateCounterClockwise(this Direction direction, int quarterTurns)
        {
            return direction.RotateClockwise(-quarterTurns);
        }

        public static Vector2Int ToOffset(this Direction direction)
        {
            switch (direction)
            {
                case Direction.North:
                    return Vector2Int.up;
                case Direction.East:
                    return Vector2Int.right;
                case Direction.South:
                    return Vector2Int.down;
                case Direction.West:
                    return Vector2Int.left;
                default:
                    throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown direction.");
            }
        }

        public static Vector2Int ToCoordinateOffset(this Direction direction)
        {
            return direction.ToOffset();
        }

        public static Vector3 ToWorldVector(this Direction direction)
        {
            switch (direction)
            {
                case Direction.North:
                    return Vector3.forward;
                case Direction.East:
                    return Vector3.right;
                case Direction.South:
                    return Vector3.back;
                case Direction.West:
                    return Vector3.left;
                default:
                    throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown direction.");
            }
        }

        public static float ToYawDegrees(this Direction direction)
        {
            Validate(direction);
            return (int)direction * 90f;
        }

        public static Quaternion ToWorldRotation(this Direction direction)
        {
            return Quaternion.Euler(0f, direction.ToYawDegrees(), 0f);
        }

        public static bool TryFromOffset(Vector2Int offset, out Direction direction)
        {
            if (offset == Vector2Int.up)
            {
                direction = Direction.North;
                return true;
            }

            if (offset == Vector2Int.right)
            {
                direction = Direction.East;
                return true;
            }

            if (offset == Vector2Int.down)
            {
                direction = Direction.South;
                return true;
            }

            if (offset == Vector2Int.left)
            {
                direction = Direction.West;
                return true;
            }

            direction = Direction.North;
            return false;
        }

        public static bool TryGetClosestDirection(Vector3 vector, out Direction direction)
        {
            var planar = new Vector2(vector.x, vector.z);
            if (planar.sqrMagnitude <= Mathf.Epsilon)
            {
                direction = Direction.North;
                return false;
            }

            if (Mathf.Abs(planar.x) > Mathf.Abs(planar.y))
            {
                direction = planar.x >= 0f ? Direction.East : Direction.West;
            }
            else
            {
                direction = planar.y >= 0f ? Direction.North : Direction.South;
            }

            return true;
        }

        public static int NormalizeQuarterTurns(int quarterTurns)
        {
            var normalized = quarterTurns % 4;
            return normalized < 0 ? normalized + 4 : normalized;
        }

        private static void Validate(Direction direction)
        {
            if ((int)direction < (int)Direction.North || (int)direction > (int)Direction.West)
            {
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown direction.");
            }
        }
    }
}

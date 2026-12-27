using System;

namespace BlueSpheres.Core
{
    public enum CellType
    {
        Empty = 0,
        BlueSphere = 1,
        RedSphere = 2,
        BumperSphere = 3,
        Ring = 4
    }

    public enum CardinalDirection
    {
        North = 0, // +Z
        East = 1,  // +X
        South = 2, // -Z
        West = 3   // -X
    }

    public enum StageColorTheme
    {
        Orange = 0,
        Red = 1,
        Green = 2,
        Blue = 3
    }

    public enum GameStatus
    {
        Ready = 0,
        Playing = 1,
        Won = 2,
        Lost = 3
    }

    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public readonly int X;
        public readonly int Y;

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static GridCoord Wrap(int x, int y, int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            int wx = ((x % width) + width) % width;
            int wy = ((y % height) + height) % height;
            return new GridCoord(wx, wy);
        }

        public static GridCoord FromContinuous(float x, float y, int width, int height)
        {
            int cx = (int)Math.Floor(x + 0.5f);
            int cy = (int)Math.Floor(y + 0.5f);
            return Wrap(cx, cy, width, height);
        }

        /// <summary>
        /// Wraps a continuous axis value into [-0.5, size - 0.5) so wrap boundaries always lie
        /// exactly between cell centers and never split an item's collider.
        /// </summary>
        public static float WrapContinuous(float value, int size)
        {
            if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            float shifted = value + 0.5f;
            float wrapped = ((shifted % size) + size) % size;
            return wrapped - 0.5f;
        }

        /// <summary>
        /// Returns the shortest signed delta from <paramref name="from"/> to <paramref name="to"/>
        /// on a periodic axis of length <paramref name="size"/>, in [-size/2, size/2].
        /// </summary>
        public static float ToroidalDelta(float from, float to, int size)
        {
            if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            float delta = (to - from) % size;
            float half = size * 0.5f;
            if (delta > half) delta -= size;
            else if (delta < -half) delta += size;
            return delta;
        }

        public static readonly GridCoord[] FourNeighbors =
        {
            new GridCoord(0, 1),
            new GridCoord(1, 0),
            new GridCoord(0, -1),
            new GridCoord(-1, 0)
        };

        public static readonly GridCoord[] EightNeighbors =
        {
            new GridCoord(0, 1),
            new GridCoord(1, 1),
            new GridCoord(1, 0),
            new GridCoord(1, -1),
            new GridCoord(0, -1),
            new GridCoord(-1, -1),
            new GridCoord(-1, 0),
            new GridCoord(-1, 1)
        };

        public GridCoord OffsetWrapped(int dx, int dy, int width, int height)
        {
            return Wrap(X + dx, Y + dy, width, height);
        }

        public bool Equals(GridCoord other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public static bool operator ==(GridCoord left, GridCoord right) => left.Equals(right);
        public static bool operator !=(GridCoord left, GridCoord right) => !left.Equals(right);
        public override string ToString() => $"({X}, {Y})";
    }

    public static class CardinalDirectionExtensions
    {
        public static CardinalDirection TurnRight(this CardinalDirection dir)
        {
            return (CardinalDirection)(((int)dir + 1) & 3);
        }

        public static CardinalDirection TurnLeft(this CardinalDirection dir)
        {
            return (CardinalDirection)(((int)dir + 3) & 3);
        }

        public static CardinalDirection Opposite(this CardinalDirection dir)
        {
            return (CardinalDirection)(((int)dir + 2) & 3);
        }

        public static GridCoord ToStep(this CardinalDirection dir)
        {
            switch (dir)
            {
                case CardinalDirection.North: return new GridCoord(0, 1);
                case CardinalDirection.East: return new GridCoord(1, 0);
                case CardinalDirection.South: return new GridCoord(0, -1);
                case CardinalDirection.West: return new GridCoord(-1, 0);
                default: return new GridCoord(0, 1);
            }
        }

        public static float ToYawDegrees(this CardinalDirection dir)
        {
            return (int)dir * 90f;
        }
    }
}

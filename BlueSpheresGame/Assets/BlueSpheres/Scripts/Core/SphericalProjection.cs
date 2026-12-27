using System;

namespace BlueSpheres.Core
{
    public readonly struct Vec3
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }

    /// <summary>
    /// Maps flat toroidal 2D coordinates (relative to the player at the north pole)
    /// onto a 3D sphere of radius R tangent to (0, 0, 0).
    /// Matches SphericalCheckerboard.shader vertex deformation identically.
    /// </summary>
    public static class SphericalProjection
    {
        public const float DefaultSphereRadius = 11f;
        public const float DefaultMaxHorizonRadians = 1.48f; // ~85 degrees

        public static Vec3 ProjectRelative(
            float dx,
            float dz,
            float localY,
            float sphereRadius,
            out float polarAngleRadians)
        {
            if (sphereRadius <= 0.01f) throw new ArgumentOutOfRangeException(nameof(sphereRadius));

            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            polarAngleRadians = d / sphereRadius;

            if (d < 1e-5f)
            {
                return new Vec3(0f, localY, 0f);
            }

            float r = sphereRadius + localY;
            float sinTheta = (float)Math.Sin(polarAngleRadians);
            float cosTheta = (float)Math.Cos(polarAngleRadians);
            float horizScale = (r * sinTheta) / d;

            return new Vec3(
                dx * horizScale,
                r * cosTheta - sphereRadius,
                dz * horizScale);
        }

        public static Vec3 ProjectToroidal(
            float playerX,
            float playerZ,
            float itemX,
            float itemZ,
            float localY,
            int boardWidth,
            int boardHeight,
            float sphereRadius,
            out float polarAngleRadians)
        {
            float dx = GridCoord.ToroidalDelta(playerX, itemX, boardWidth);
            float dz = GridCoord.ToroidalDelta(playerZ, itemZ, boardHeight);
            return ProjectRelative(dx, dz, localY, sphereRadius, out polarAngleRadians);
        }

        public static bool IsVisibleOverHorizon(float polarAngleRadians, float maxHorizonRadians = DefaultMaxHorizonRadians)
        {
            return polarAngleRadians <= maxHorizonRadians;
        }
    }
}

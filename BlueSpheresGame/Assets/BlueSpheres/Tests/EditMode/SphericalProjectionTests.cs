using System;
using BlueSpheres.Core;
using NUnit.Framework;

namespace BlueSpheres.Tests.EditMode
{
    public sealed class SphericalProjectionTests
    {
        [Test]
        public void ProjectedPoints_LieOnExactSphereSurface()
        {
            const float radius = 11f;
            const float localY = 0.42f;

            Vec3 p = SphericalProjection.ProjectRelative(3.5f, 6.2f, localY, radius, out float polarAngle);

            float dx = p.X;
            float dy = p.Y + radius;
            float dz = p.Z;
            float distFromCenter = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);

            Assert.AreEqual(radius + localY, distFromCenter, 1e-3f);
            Assert.IsTrue(SphericalProjection.IsVisibleOverHorizon(polarAngle));
        }

        [Test]
        public void OriginPoint_ProjectsDirectlyAbovePole()
        {
            Vec3 p = SphericalProjection.ProjectRelative(0f, 0f, 0.5f, 11f, out float polarAngle);

            Assert.AreEqual(0f, p.X, 1e-5f);
            Assert.AreEqual(0.5f, p.Y, 1e-5f);
            Assert.AreEqual(0f, p.Z, 1e-5f);
            Assert.AreEqual(0f, polarAngle, 1e-5f);
        }

        [Test]
        public void ToroidalDelta_SelectsShortestWrappedDistance()
        {
            float delta = GridCoord.ToroidalDelta(from: 31f, to: 1f, size: 32);
            Assert.AreEqual(2f, delta, 1e-4f);

            float reverseDelta = GridCoord.ToroidalDelta(from: 1f, to: 31f, size: 32);
            Assert.AreEqual(-2f, reverseDelta, 1e-4f);
        }
    }
}

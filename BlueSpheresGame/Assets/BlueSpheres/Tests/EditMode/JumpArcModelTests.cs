using BlueSpheres.Core;
using NUnit.Framework;

namespace BlueSpheres.Tests.EditMode
{
    public sealed class JumpArcModelTests
    {
        [Test]
        public void WellTimedJump_ClearsTwoConsecutiveSpheresFrontally()
        {
            var jump = new JumpArcModel(jumpDistanceInCells: 2.4f, peakHeight: 1.6f, safeClearanceHeight: 0.4f);

            // Player jumps at z = 0.30, approaching spheres centered at z = 1.0 and z = 2.0 (trigger radius 0.40 -> [0.6, 1.4] & [1.6, 2.4])
            float z = 0.30f;
            Assert.IsTrue(jump.TryStartJump());

            const float step = 0.02f;
            bool collidedWithSphere = false;
            while (jump.IsJumping)
            {
                z += step;
                jump.Advance(step);

                bool horizontallyOverSphere1 = z >= 0.60f && z <= 1.40f;
                bool horizontallyOverSphere2 = z >= 1.60f && z <= 2.40f;

                if ((horizontallyOverSphere1 || horizontallyOverSphere2) && !jump.IsClearingSpheres)
                {
                    collidedWithSphere = true;
                }
            }

            Assert.IsFalse(collidedWithSphere, "A well-timed jump should safely clear 2 consecutive spheres");
            Assert.Greater(z, 2.40f, "Player should land beyond the second sphere");
            Assert.AreEqual(0f, jump.CurrentHeight, 1e-4f);
        }

        [Test]
        public void SingleJump_CannotClearThreeConsecutiveSpheres()
        {
            // Exhaustively test takeoff positions before 3 consecutive spheres at z = 1, 2, 3
            for (float takeoffZ = 0.0f; takeoffZ <= 0.60f; takeoffZ += 0.05f)
            {
                var jump = new JumpArcModel(jumpDistanceInCells: 2.4f, peakHeight: 1.6f, safeClearanceHeight: 0.4f);
                float z = takeoffZ;
                jump.TryStartJump();

                bool hitAny = false;
                while (z <= 3.5f)
                {
                    z += 0.02f;
                    jump.Advance(0.02f);

                    bool over1 = z >= 0.60f && z <= 1.40f;
                    bool over2 = z >= 1.60f && z <= 2.40f;
                    bool over3 = z >= 2.60f && z <= 3.40f;
                    if ((over1 || over2 || over3) && !jump.IsClearingSpheres)
                    {
                        hitAny = true;
                        break;
                    }
                }

                Assert.IsTrue(hitAny, $"Jump from z={takeoffZ:0.00} should not be able to clear 3 consecutive spheres");
            }
        }

        [Test]
        public void CannotDoubleJumpWhileAirborne_CanJumpAgainAfterLanding()
        {
            var jump = new JumpArcModel(jumpDistanceInCells: 2.4f);
            Assert.IsTrue(jump.TryStartJump());
            jump.Advance(1.0f);
            Assert.IsFalse(jump.TryStartJump());

            jump.Advance(1.5f);
            Assert.IsFalse(jump.IsJumping);
            Assert.IsTrue(jump.TryStartJump());
        }
    }
}

using BlueSpheres.Core;
using NUnit.Framework;

namespace BlueSpheres.Tests.EditMode
{
    public sealed class SpeedProgressionTests
    {
        [Test]
        public void SpeedRampsOverTime_AndClampsAt150Percent()
        {
            var speed = new SpeedProgression(baseSpeed: 4f, maxSpeedMultiplier: 1.5f, rampDurationSeconds: 60f);

            Assert.AreEqual(1.0f, speed.CurrentSpeedMultiplier, 1e-4f);
            Assert.AreEqual(4.0f, speed.TargetForwardSpeed, 1e-4f);

            speed.Update(30f);
            Assert.AreEqual(1.25f, speed.CurrentSpeedMultiplier, 1e-4f);
            Assert.AreEqual(5.0f, speed.TargetForwardSpeed, 1e-4f);

            speed.Update(30f);
            Assert.AreEqual(1.5f, speed.CurrentSpeedMultiplier, 1e-4f);
            Assert.AreEqual(6.0f, speed.TargetForwardSpeed, 1e-4f);

            // Further elapsed time must never exceed 150%
            speed.Update(300f);
            Assert.AreEqual(1.5f, speed.CurrentSpeedMultiplier, 1e-4f);
            Assert.AreEqual(6.0f, speed.TargetForwardSpeed, 1e-4f);
        }

        [Test]
        public void BumperBounce_ReversesVelocityBriefly_ThenRecoversForwardSpeed()
        {
            var speed = new SpeedProgression(
                baseSpeed: 4f,
                maxSpeedMultiplier: 1.5f,
                rampDurationSeconds: 100f,
                bumperKnockbackMultiplier: 1.25f,
                bumperRecoverySeconds: 0.5f);

            speed.TriggerBumperBounce();

            Assert.IsTrue(speed.IsBouncing);
            Assert.Less(speed.CurrentSignedVelocity, 0f, "Initial bumper velocity must move backward");
            Assert.AreEqual(-5.0f, speed.CurrentSignedVelocity, 1e-3f);

            // Step half way through recovery: still decelerating / reversing toward forward
            speed.Update(0.25f, countTowardRamp: false);
            Assert.IsTrue(speed.IsBouncing);

            // Complete recovery: velocity returns to full forward speed
            speed.Update(0.30f, countTowardRamp: false);
            Assert.IsFalse(speed.IsBouncing);
            Assert.AreEqual(4.0f, speed.CurrentSignedVelocity, 1e-3f);
        }
    }
}

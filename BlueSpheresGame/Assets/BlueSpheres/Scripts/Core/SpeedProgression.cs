using System;

namespace BlueSpheres.Core
{
    /// <summary>
    /// Controls continuous speed ramp over time (100% -> 150% of initial speed)
    /// and temporary knockback + fast forward recovery when hitting a Bumper Sphere.
    /// </summary>
    public sealed class SpeedProgression
    {
        public float BaseSpeed { get; }
        public float MaxSpeedMultiplier { get; }
        public float RampDurationSeconds { get; }
        public float BumperKnockbackMultiplier { get; }
        public float BumperRecoverySeconds { get; }

        public float ElapsedSeconds { get; private set; }
        public bool IsBouncing => _bounceRemainingSeconds > 0f;

        private float _bounceRemainingSeconds;
        private float _bounceInitialVelocity;

        public SpeedProgression(
            float baseSpeed = 4.5f,
            float maxSpeedMultiplier = 1.5f,
            float rampDurationSeconds = 90f,
            float bumperKnockbackMultiplier = 1.25f,
            float bumperRecoverySeconds = 0.5f)
        {
            if (baseSpeed <= 0f) throw new ArgumentOutOfRangeException(nameof(baseSpeed));
            if (maxSpeedMultiplier < 1f) throw new ArgumentOutOfRangeException(nameof(maxSpeedMultiplier));
            if (rampDurationSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(rampDurationSeconds));
            if (bumperKnockbackMultiplier <= 0f) throw new ArgumentOutOfRangeException(nameof(bumperKnockbackMultiplier));
            if (bumperRecoverySeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(bumperRecoverySeconds));

            BaseSpeed = baseSpeed;
            MaxSpeedMultiplier = maxSpeedMultiplier;
            RampDurationSeconds = rampDurationSeconds;
            BumperKnockbackMultiplier = bumperKnockbackMultiplier;
            BumperRecoverySeconds = bumperRecoverySeconds;
        }

        public float CurrentSpeedMultiplier
        {
            get
            {
                float t = ElapsedSeconds / RampDurationSeconds;
                if (t < 0f) t = 0f;
                else if (t > 1f) t = 1f;
                return 1f + (MaxSpeedMultiplier - 1f) * t;
            }
        }

        public float TargetForwardSpeed => BaseSpeed * CurrentSpeedMultiplier;

        public float CurrentSignedVelocity
        {
            get
            {
                float forward = TargetForwardSpeed;
                if (_bounceRemainingSeconds <= 0f)
                {
                    return forward;
                }

                float progress = 1f - (_bounceRemainingSeconds / BumperRecoverySeconds);
                if (progress < 0f) progress = 0f;
                else if (progress > 1f) progress = 1f;

                return _bounceInitialVelocity + (forward - _bounceInitialVelocity) * progress;
            }
        }

        public void Reset()
        {
            ElapsedSeconds = 0f;
            _bounceRemainingSeconds = 0f;
            _bounceInitialVelocity = 0f;
        }

        public void TriggerBumperBounce()
        {
            _bounceInitialVelocity = -TargetForwardSpeed * BumperKnockbackMultiplier;
            _bounceRemainingSeconds = BumperRecoverySeconds;
        }

        public float Update(float deltaTime, bool countTowardRamp = true)
        {
            if (deltaTime < 0f) deltaTime = 0f;

            if (countTowardRamp)
            {
                ElapsedSeconds += deltaTime;
            }

            if (_bounceRemainingSeconds > 0f)
            {
                _bounceRemainingSeconds -= deltaTime;
                if (_bounceRemainingSeconds < 0f)
                {
                    _bounceRemainingSeconds = 0f;
                }
            }

            return CurrentSignedVelocity;
        }
    }
}

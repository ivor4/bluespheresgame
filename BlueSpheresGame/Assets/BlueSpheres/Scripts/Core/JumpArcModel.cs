using System;

namespace BlueSpheres.Core
{
    /// <summary>
    /// Parabolic jump arc driven by horizontal cell distance traveled.
    /// Tuned so a well-timed jump clears exactly 2 consecutive spheres ahead (~2.08 cells safe clearance),
    /// while 3 consecutive spheres cannot be cleared.
    /// </summary>
    public sealed class JumpArcModel
    {
        public float JumpDistanceInCells { get; }
        public float PeakHeight { get; }
        public float SafeClearanceHeight { get; }

        public bool IsJumping { get; private set; }
        public float TraveledCells { get; private set; }
        public float NormalizedProgress => IsJumping ? Math.Min(1f, TraveledCells / JumpDistanceInCells) : 0f;
        public float CurrentHeight { get; private set; }
        public bool IsClearingSpheres => IsJumping && CurrentHeight >= SafeClearanceHeight;

        public JumpArcModel(
            float jumpDistanceInCells = 2.4f,
            float peakHeight = 1.6f,
            float safeClearanceHeight = 0.4f)
        {
            if (jumpDistanceInCells <= 0f) throw new ArgumentOutOfRangeException(nameof(jumpDistanceInCells));
            if (peakHeight <= 0f) throw new ArgumentOutOfRangeException(nameof(peakHeight));
            if (safeClearanceHeight < 0f || safeClearanceHeight >= peakHeight)
                throw new ArgumentOutOfRangeException(nameof(safeClearanceHeight));

            JumpDistanceInCells = jumpDistanceInCells;
            PeakHeight = peakHeight;
            SafeClearanceHeight = safeClearanceHeight;
        }

        public bool TryStartJump()
        {
            if (IsJumping) return false;
            IsJumping = true;
            TraveledCells = 0f;
            CurrentHeight = 0f;
            return true;
        }

        public void Reset()
        {
            IsJumping = false;
            TraveledCells = 0f;
            CurrentHeight = 0f;
        }

        public float Advance(float horizontalDistanceDelta)
        {
            if (!IsJumping) return 0f;

            TraveledCells += Math.Abs(horizontalDistanceDelta);
            if (TraveledCells >= JumpDistanceInCells)
            {
                Reset();
                return 0f;
            }

            float t = TraveledCells / JumpDistanceInCells;
            CurrentHeight = 4f * PeakHeight * t * (1f - t);
            return CurrentHeight;
        }
    }
}

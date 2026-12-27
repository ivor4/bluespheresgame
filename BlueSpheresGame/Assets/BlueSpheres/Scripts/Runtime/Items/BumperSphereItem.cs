using BlueSpheres.Core;
using UnityEngine;

namespace BlueSpheres.Runtime.Items
{
    /// <summary>
    /// Bumper / Spring Sphere. Pushes the player backward briefly before they recover forward speed.
    /// </summary>
    public sealed class BumperSphereItem : StageItemBase
    {
        private float _bounceAnimTimer;
        private const float BounceAnimDuration = 0.25f;

        public override void Initialize(GridCoord coord, CellType type)
        {
            base.Initialize(coord, CellType.BumperSphere);
            _bounceAnimTimer = 0f;
        }

        public void PlayBounceFeedback()
        {
            _bounceAnimTimer = BounceAnimDuration;
        }

        private void Update()
        {
            if (_bounceAnimTimer > 0f)
            {
                _bounceAnimTimer = Mathf.Max(0f, _bounceAnimTimer - Time.deltaTime);
            }
        }

        protected override Vector3 GetVisualLocalScale()
        {
            if (_bounceAnimTimer <= 0f) return Vector3.one;
            float t = _bounceAnimTimer / BounceAnimDuration;
            float pulse = Mathf.Sin(t * Mathf.PI * 2f) * 0.22f * t;
            return new Vector3(1f + pulse, 1f - pulse, 1f);
        }
    }
}

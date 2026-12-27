using BlueSpheres.Core;
using UnityEngine;

namespace BlueSpheres.Runtime.Items
{
    /// <summary>
    /// Collectible spinning Ring spawned either directly in the map or by enclosing a solid cluster of Blue Spheres.
    /// </summary>
    public sealed class RingItem : StageItemBase
    {
        [Header("Ring Animation")]
        [SerializeField] private Sprite[] spinFrames;
        [SerializeField] private float framesPerSecond = 10f;
        [SerializeField] private float bobAmplitude = 0.05f;
        [SerializeField] private float bobFrequency = 3.5f;

        private float _animTime;

        public void SetSpinFrames(Sprite[] frames)
        {
            spinFrames = frames;
        }

        public override void Initialize(GridCoord coord, CellType type)
        {
            base.Initialize(coord, CellType.Ring);
            _animTime = (coord.X * 0.37f + coord.Y * 0.61f) % 1f;
        }

        private void Update()
        {
            _animTime += Time.deltaTime;
            if (spriteRenderer != null && spinFrames != null && spinFrames.Length > 0)
            {
                int frame = Mathf.FloorToInt(_animTime * framesPerSecond) % spinFrames.Length;
                if (frame < 0) frame += spinFrames.Length;
                spriteRenderer.sprite = spinFrames[frame];
            }
        }

        protected override float GetExtraVisualHeightOffset()
        {
            return Mathf.Sin(_animTime * bobFrequency) * bobAmplitude;
        }
    }
}

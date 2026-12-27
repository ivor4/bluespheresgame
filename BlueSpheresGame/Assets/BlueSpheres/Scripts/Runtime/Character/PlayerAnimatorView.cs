using UnityEngine;

namespace BlueSpheres.Runtime.Character
{
    /// <summary>
    /// Animates the player's retro 2D sprite (run cycle scaled by speed, curled jump spin, bounce tilt)
    /// and scales the ground shadow under the character during jumps.
    /// </summary>
    public sealed class PlayerAnimatorView : MonoBehaviour
    {
        [Header("Scene Children")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform shadowTransform;

        [Header("Sprites")]
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Sprite[] jumpFrames;

        [Header("Tuning")]
        [SerializeField] private float baseHeightOffset = 0.52f;
        [SerializeField] private float baseRunFps = 10f;
        [SerializeField] private float jumpSpinFps = 16f;
        [SerializeField] private float baseShadowScale = 0.72f;

        private float _animTimer;

        public void Configure(
            Transform visual,
            SpriteRenderer renderer,
            Transform shadow,
            Sprite[] runSprites,
            Sprite[] jumpSprites)
        {
            visualRoot = visual;
            spriteRenderer = renderer;
            shadowTransform = shadow;
            runFrames = runSprites;
            jumpFrames = jumpSprites;
        }

        public void UpdateVisualState(
            float dt,
            float jumpHeight,
            bool isJumping,
            float speedMultiplier,
            bool isBouncing)
        {
            _animTimer += dt * Mathf.Max(0.75f, speedMultiplier);

            if (visualRoot != null)
            {
                float bob = isJumping ? 0f : Mathf.Abs(Mathf.Sin(_animTimer * baseRunFps * 0.5f * Mathf.PI)) * 0.05f;
                visualRoot.localPosition = new Vector3(0f, baseHeightOffset + jumpHeight + bob, 0f);
                float stretch = isBouncing ? 0.9f : 1f;
                visualRoot.localScale = new Vector3(1.05f, 1.05f * stretch, 1f);
            }

            if (shadowTransform != null)
            {
                shadowTransform.localPosition = new Vector3(0f, 0.03f, 0f);
                float scaleFactor = Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(jumpHeight / 1.6f));
                shadowTransform.localScale = Vector3.one * (baseShadowScale * scaleFactor);
            }

            if (spriteRenderer == null) return;

            if (isJumping && jumpFrames != null && jumpFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(_animTimer * jumpSpinFps) % jumpFrames.Length;
                spriteRenderer.sprite = jumpFrames[idx];
            }
            else if (runFrames != null && runFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(_animTimer * baseRunFps) % runFrames.Length;
                spriteRenderer.sprite = runFrames[idx];
            }
        }

        public void UpdateBillboard(Transform cameraTransform)
        {
            if (visualRoot != null && cameraTransform != null)
            {
                visualRoot.rotation = cameraTransform.rotation;
            }
        }
    }
}

using BlueSpheres.Core;
using UnityEngine;

namespace BlueSpheres.Runtime.Items
{
    /// <summary>
    /// Base component for every grid item prefab.
    /// Root transform sits in the logical 2D XZ plane with a SphereCollider (trigger),
    /// while its Visual and Shadow children are projected onto the 3D spherical surface.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public abstract class StageItemBase : MonoBehaviour
    {
        [Header("Visual Projection")]
        [SerializeField] protected Transform visualRoot;
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected Transform shadowTransform;
        [SerializeField] protected float visualHeightOffset = 0.42f;
        [SerializeField] protected float shadowHeightOffset = 0.03f;
        [SerializeField] protected float visualBaseScale = 0.9f;

        private SphereCollider _collider;

        public GridCoord Coord { get; private set; }
        public CellType ItemType { get; private set; }

        protected virtual void Awake()
        {
            EnsureCollider();
        }

        public void EnsureCollider()
        {
            if (_collider == null)
            {
                _collider = GetComponent<SphereCollider>();
            }
            if (_collider != null)
            {
                _collider.isTrigger = true;
            }
        }

        public virtual void Initialize(GridCoord coord, CellType type)
        {
            EnsureCollider();
            Coord = coord;
            ItemType = type;
            transform.position = new Vector3(coord.X, 0f, coord.Y);
            transform.rotation = Quaternion.identity;
        }

        public void ConfigureVisualReferences(
            Transform visual,
            SpriteRenderer renderer,
            Transform shadow,
            float heightOffset = 0.42f,
            float baseScale = 0.9f)
        {
            visualRoot = visual;
            spriteRenderer = renderer;
            shadowTransform = shadow;
            visualHeightOffset = heightOffset;
            visualBaseScale = baseScale;
        }

        public virtual void UpdateSphericalVisual(
            float playerX,
            float playerZ,
            int boardWidth,
            int boardHeight,
            float sphereRadius,
            Transform cameraTransform)
        {
            if (visualRoot == null) return;

            Vec3 proj = SphericalProjection.ProjectToroidal(
                playerX,
                playerZ,
                Coord.X,
                Coord.Y,
                visualHeightOffset + GetExtraVisualHeightOffset(),
                boardWidth,
                boardHeight,
                sphereRadius,
                out float polarAngle);

            bool visible = SphericalProjection.IsVisibleOverHorizon(polarAngle);
            if (visualRoot.gameObject.activeSelf != visible)
            {
                visualRoot.gameObject.SetActive(visible);
            }

            if (shadowTransform != null && shadowTransform.gameObject.activeSelf != visible)
            {
                shadowTransform.gameObject.SetActive(visible);
            }

            if (!visible) return;

            visualRoot.position = new Vector3(playerX + proj.X, proj.Y, playerZ + proj.Z);
            if (cameraTransform != null)
            {
                visualRoot.rotation = cameraTransform.rotation;
            }

            float horizonScale = Mathf.Lerp(1f, 0.72f, Mathf.Clamp01((polarAngle - 0.9f) / 0.58f));
            visualRoot.localScale = GetVisualLocalScale() * (visualBaseScale * horizonScale);

            if (shadowTransform != null)
            {
                Vec3 shadowProj = SphericalProjection.ProjectToroidal(
                    playerX,
                    playerZ,
                    Coord.X,
                    Coord.Y,
                    shadowHeightOffset,
                    boardWidth,
                    boardHeight,
                    sphereRadius,
                    out _);

                shadowTransform.position = new Vector3(playerX + shadowProj.X, shadowProj.Y, playerZ + shadowProj.Z);
                Vector3 surfaceNormal = new Vector3(shadowProj.X, shadowProj.Y + sphereRadius, shadowProj.Z).normalized;
                if (surfaceNormal.sqrMagnitude > 0.001f)
                {
                    shadowTransform.rotation = Quaternion.LookRotation(-surfaceNormal, Vector3.forward);
                }
            }
        }

        protected virtual float GetExtraVisualHeightOffset() => 0f;
        protected virtual Vector3 GetVisualLocalScale() => Vector3.one;
    }
}

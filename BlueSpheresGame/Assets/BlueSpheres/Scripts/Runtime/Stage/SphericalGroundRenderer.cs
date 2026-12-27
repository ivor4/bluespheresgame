using BlueSpheres.Core;
using UnityEngine;

namespace BlueSpheres.Runtime.Stage
{
    /// <summary>
    /// Generates and drives the curved spherical checkerboard ground mesh centered beneath the player.
    /// Uses BlueSpheres/SphericalCheckerboard URP shader so the logical 2D grid manifests as a 3D planet.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SphericalGroundRenderer : MonoBehaviour
    {
        private static readonly int ColorAId = Shader.PropertyToID("_ColorA");
        private static readonly int ColorBId = Shader.PropertyToID("_ColorB");
        private static readonly int HorizonColorId = Shader.PropertyToID("_HorizonColor");
        private static readonly int SphereRadiusId = Shader.PropertyToID("_SphereRadius");
        private static readonly int PlayerGridPosId = Shader.PropertyToID("_PlayerGridPos");

        [SerializeField] private Material groundMaterial = null;
        [SerializeField] private int gridResolution = 96;
        [SerializeField] private float meshExtentMultiplier = 1.6f;

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Material _runtimeMaterial;
        private float _sphereRadius = SphericalProjection.DefaultSphereRadius;
        private StageColorTheme _activeTheme = StageColorTheme.Orange;

        public StageColorTheme ActiveTheme => _activeTheme;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_meshFilter == null) _meshFilter = GetComponent<MeshFilter>();
            if (_meshRenderer == null) _meshRenderer = GetComponent<MeshRenderer>();

            if (_runtimeMaterial == null)
            {
                if (groundMaterial != null)
                {
                    _runtimeMaterial = new Material(groundMaterial);
                }
                else
                {
                    Shader shader = Shader.Find("BlueSpheres/SphericalCheckerboard");
                    if (shader != null)
                    {
                        _runtimeMaterial = new Material(shader);
                    }
                }

                if (_runtimeMaterial != null)
                {
                    _meshRenderer.sharedMaterial = _runtimeMaterial;
                }
            }

            if (_meshFilter.sharedMesh == null)
            {
                RebuildMesh(_sphereRadius);
            }
        }

        public void Configure(float sphereRadius, StageColorTheme theme, Camera skyCamera = null)
        {
            EnsureInitialized();
            _sphereRadius = Mathf.Max(2f, sphereRadius);
            RebuildMesh(_sphereRadius);
            SetTheme(theme, skyCamera);
        }

        public void SetTheme(StageColorTheme theme, Camera skyCamera = null)
        {
            EnsureInitialized();
            _activeTheme = theme;
            StageThemeColors colors = StageThemePalette.GetColors(theme);

            if (_runtimeMaterial != null)
            {
                _runtimeMaterial.SetColor(ColorAId, colors.WhiteTile);
                _runtimeMaterial.SetColor(ColorBId, colors.AccentTile);
                _runtimeMaterial.SetColor(HorizonColorId, colors.HorizonSky);
                _runtimeMaterial.SetFloat(SphereRadiusId, _sphereRadius);
            }

            if (skyCamera != null)
            {
                skyCamera.clearFlags = CameraClearFlags.SolidColor;
                skyCamera.backgroundColor = colors.HorizonSky;
            }
        }

        public void UpdatePlayerPosition(float logicalX, float logicalZ)
        {
            transform.position = new Vector3(logicalX, 0f, logicalZ);
            if (_runtimeMaterial != null)
            {
                _runtimeMaterial.SetVector(PlayerGridPosId, new Vector4(logicalX, logicalZ, 0f, 0f));
                _runtimeMaterial.SetFloat(SphereRadiusId, _sphereRadius);
            }
        }

        private void RebuildMesh(float radius)
        {
            int res = Mathf.Clamp(gridResolution, 24, 160);
            float halfExtent = radius * meshExtentMultiplier;

            int vertCountPerSide = res + 1;
            var vertices = new Vector3[vertCountPerSide * vertCountPerSide];
            var triangles = new int[res * res * 6];

            int vIndex = 0;
            for (int z = 0; z < vertCountPerSide; z++)
            {
                float tz = (float)z / res;
                float pz = Mathf.Lerp(-halfExtent, halfExtent, tz);
                for (int x = 0; x < vertCountPerSide; x++)
                {
                    float tx = (float)x / res;
                    float px = Mathf.Lerp(-halfExtent, halfExtent, tx);
                    vertices[vIndex++] = new Vector3(px, 0f, pz);
                }
            }

            int tIndex = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int i0 = z * vertCountPerSide + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + vertCountPerSide;
                    int i3 = i2 + 1;

                    triangles[tIndex++] = i0;
                    triangles[tIndex++] = i2;
                    triangles[tIndex++] = i1;

                    triangles[tIndex++] = i1;
                    triangles[tIndex++] = i2;
                    triangles[tIndex++] = i3;
                }
            }

            var mesh = new Mesh { name = "SphericalCheckerboardMesh" };
            mesh.indexFormat = vertices.Length > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            // Generous bounds so vertex-curved mesh is never frustum-culled
            mesh.bounds = new Bounds(new Vector3(0f, -radius * 0.5f, 0f), Vector3.one * (radius * 4f));

            _meshFilter.sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            if (_runtimeMaterial != null)
            {
                if (Application.isPlaying) Destroy(_runtimeMaterial);
                else DestroyImmediate(_runtimeMaterial);
            }
        }
    }
}

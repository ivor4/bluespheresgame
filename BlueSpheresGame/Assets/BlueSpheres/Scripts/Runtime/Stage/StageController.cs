using System.Collections.Generic;
using BlueSpheres.Core;
using BlueSpheres.Runtime.Character;
using BlueSpheres.Runtime.Items;
using BlueSpheres.Runtime.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlueSpheres.Runtime.Stage
{
    /// <summary>
    /// Coordinates the stage lifecycle: builds the BlueSpheresBoard from a StageLayoutAsset,
    /// spawns/updates item prefabs, bridges Player collisions with board rules, drives spherical
    /// visuals, and updates UI.
    /// </summary>
    public sealed class StageController : MonoBehaviour
    {
        [Header("Stage Configuration")]
        [SerializeField] private StageLayoutAsset stageLayout;

        [Header("Scene References")]
        [SerializeField] private SphericalGroundRenderer groundRenderer;
        [SerializeField] private StageCameraRig cameraRig;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private PlayerController player;
        [SerializeField] private HudView hudView;
        [SerializeField] private GameStateOverlay stateOverlay;

        [Header("Item Prefabs")]
        [SerializeField] private BlueSphereItem blueSpherePrefab;
        [SerializeField] private RedSphereItem redSpherePrefab;
        [SerializeField] private BumperSphereItem bumperSpherePrefab;
        [SerializeField] private RingItem ringPrefab;

        [Header("Item Container")]
        [SerializeField] private Transform itemsRoot;

        private BlueSpheresBoard _board;
        private readonly Dictionary<GridCoord, StageItemBase> _spawnedItems = new Dictionary<GridCoord, StageItemBase>();
        private float _sphereRadius = SphericalProjection.DefaultSphereRadius;
        private StageColorTheme _currentTheme = StageColorTheme.Orange;

        public BlueSpheresBoard Board => _board;
        public float SphereRadius => _sphereRadius;
        public StageColorTheme CurrentTheme => _currentTheme;
        public PlayerController Player => player;

        private void Start()
        {
            InitializeStage();
        }

        public void ConfigureRuntimeReferences(
            StageLayoutAsset layout,
            SphericalGroundRenderer ground,
            StageCameraRig camRig,
            Camera cam,
            PlayerController playerController,
            BlueSphereItem bluePrefab,
            RedSphereItem redPrefab,
            BumperSphereItem bumperPrefab,
            RingItem ringItemPrefab,
            HudView hud = null,
            GameStateOverlay overlay = null)
        {
            stageLayout = layout;
            groundRenderer = ground;
            cameraRig = camRig;
            mainCamera = cam;
            player = playerController;
            blueSpherePrefab = bluePrefab;
            redSpherePrefab = redPrefab;
            bumperSpherePrefab = bumperPrefab;
            ringPrefab = ringItemPrefab;
            hudView = hud;
            stateOverlay = overlay;
        }

        public void InitializeStage()
        {
            ClearSpawnedItems();

            if (itemsRoot == null)
            {
                var container = new GameObject("StageItems");
                container.transform.SetParent(transform, false);
                itemsRoot = container.transform;
            }

            if (groundRenderer == null) groundRenderer = FindAnyObjectByType<SphericalGroundRenderer>();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (cameraRig == null) cameraRig = FindAnyObjectByType<StageCameraRig>();
            if (mainCamera == null) mainCamera = Camera.main;

            ParsedStageLayout parsed = stageLayout != null
                ? stageLayout.Parse()
                : StageLayoutParser.Parse(DefaultTestRoomMap.Rows);

            _sphereRadius = stageLayout != null ? stageLayout.sphereRadius : SphericalProjection.DefaultSphereRadius;
            _currentTheme = stageLayout != null ? stageLayout.colorTheme : StageColorTheme.Orange;

            if (_board != null)
            {
                UnsubscribeBoardEvents(_board);
            }

            _board = BlueSpheresBoard.FromCells(parsed.Cells, startPlaying: true);
            SubscribeBoardEvents(_board);

            for (int x = 0; x < _board.Width; x++)
            {
                for (int y = 0; y < _board.Height; y++)
                {
                    CellType cell = _board.GetCell(x, y);
                    if (cell != CellType.Empty)
                    {
                        SpawnItemForCell(new GridCoord(x, y), cell);
                    }
                }
            }

            if (groundRenderer != null)
            {
                groundRenderer.Configure(_sphereRadius, _currentTheme, mainCamera);
            }

            if (player != null)
            {
                CardinalDirection startDir = stageLayout != null ? stageLayout.startDirection : CardinalDirection.North;
                var speedModel = stageLayout != null
                    ? new SpeedProgression(
                        stageLayout.baseSpeed,
                        stageLayout.maxSpeedMultiplier,
                        stageLayout.speedRampDurationSeconds,
                        stageLayout.bumperKnockbackMultiplier,
                        stageLayout.bumperRecoverySeconds)
                    : new SpeedProgression();

                var jumpModel = stageLayout != null
                    ? new JumpArcModel(
                        stageLayout.jumpDistanceInCells,
                        stageLayout.jumpPeakHeight,
                        stageLayout.jumpSafeClearanceHeight)
                    : new JumpArcModel();

                player.Initialize(this, _board.Width, _board.Height, parsed.StartCoord, startDir, speedModel, jumpModel);
            }

            if (cameraRig != null && player != null)
            {
                cameraRig.SetTarget(player.transform);
                cameraRig.SyncImmediate(player.LogicalPosition3D, player.VisualYawDegrees);
            }

            if (stateOverlay != null)
            {
                stateOverlay.BindRestartAction(RestartStage);
                stateOverlay.Hide();
            }

            RefreshHud();
            SyncVisualProjection();
        }

        public void RestartStage()
        {
            InitializeStage();
        }

        public void SetColorTheme(StageColorTheme theme)
        {
            _currentTheme = theme;
            if (groundRenderer != null)
            {
                groundRenderer.SetTheme(theme, mainCamera);
            }
            RefreshHud();
        }

        public CellInteractionResult HandlePlayerTouchedItem(StageItemBase item)
        {
            if (_board == null || item == null || _board.Status != GameStatus.Playing)
            {
                return CellInteractionResult.None;
            }

            CellInteractionResult result = _board.StepOnCell(item.Coord);

            if (result.Kind == CellInteractionKind.BumperHit && item is BumperSphereItem bumper)
            {
                bumper.PlayBounceFeedback();
            }

            return result;
        }

        public StageItemBase GetSpawnedItemAt(GridCoord coord)
        {
            return _spawnedItems.TryGetValue(coord, out StageItemBase item) ? item : null;
        }

        private void Update()
        {
            HandleDebugAndQuickKeys();
            RefreshHudSpeedOnly();
        }

        private void LateUpdate()
        {
            SyncVisualProjection();
        }

        public void SyncVisualProjection()
        {
            if (_board == null || player == null) return;

            Vector3 playerPos = player.LogicalPosition3D;

            if (groundRenderer != null)
            {
                groundRenderer.UpdatePlayerPosition(playerPos.x, playerPos.z);
            }

            if (cameraRig != null)
            {
                cameraRig.SyncImmediate(playerPos, player.VisualYawDegrees);
            }

            Transform camTransform = mainCamera != null ? mainCamera.transform : (cameraRig != null ? cameraRig.transform : null);
            player.UpdateVisualBillboard(camTransform);

            foreach (KeyValuePair<GridCoord, StageItemBase> kvp in _spawnedItems)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.UpdateSphericalVisual(
                        playerPos.x,
                        playerPos.z,
                        _board.Width,
                        _board.Height,
                        _sphereRadius,
                        camTransform);
                }
            }
        }

        private void HandleDebugAndQuickKeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) SetColorTheme(StageColorTheme.Orange);
            else if (kb.digit2Key.wasPressedThisFrame) SetColorTheme(StageColorTheme.Red);
            else if (kb.digit3Key.wasPressedThisFrame) SetColorTheme(StageColorTheme.Green);
            else if (kb.digit4Key.wasPressedThisFrame) SetColorTheme(StageColorTheme.Blue);
            else if (kb.rKey.wasPressedThisFrame) RestartStage();
        }

        private void SubscribeBoardEvents(BlueSpheresBoard board)
        {
            board.OnCellChanged += HandleBoardCellChanged;
            board.OnStatsChanged += RefreshHud;
            board.OnGameStatusChanged += HandleGameStatusChanged;
        }

        private void UnsubscribeBoardEvents(BlueSpheresBoard board)
        {
            board.OnCellChanged -= HandleBoardCellChanged;
            board.OnStatsChanged -= RefreshHud;
            board.OnGameStatusChanged -= HandleGameStatusChanged;
        }

        private void HandleBoardCellChanged(GridCoord coord, CellType previous, CellType current)
        {
            RemoveItemAt(coord);
            if (current != CellType.Empty)
            {
                SpawnItemForCell(coord, current);
            }
        }

        private void HandleGameStatusChanged(GameStatus status)
        {
            if (status == GameStatus.Won || status == GameStatus.Lost)
            {
                if (player != null)
                {
                    player.SetMovementEnabled(false);
                }

                if (stateOverlay != null && _board != null)
                {
                    bool perfect = status == GameStatus.Won && _board.RemainingRings == 0 && _board.CollectedRings > 0;
                    stateOverlay.Show(status, _board.Score, _board.CollectedRings, perfect);
                }
            }
        }

        private void RefreshHud()
        {
            if (hudView == null || _board == null) return;
            float speedMult = player != null ? player.CurrentSpeedMultiplier : 1f;
            hudView.UpdateHud(
                _board.RemainingBlueSpheres,
                _board.CollectedRings,
                _board.Score,
                speedMult,
                _currentTheme);
        }

        private void RefreshHudSpeedOnly()
        {
            if (hudView == null || _board == null || player == null) return;
            hudView.UpdateSpeed(player.CurrentSpeedMultiplier);
        }

        private void SpawnItemForCell(GridCoord coord, CellType type)
        {
            StageItemBase prefab = GetPrefabForType(type);
            if (prefab == null) return;

            StageItemBase instance = Instantiate(prefab, itemsRoot);
            instance.name = $"{type}_{coord.X}_{coord.Y}";
            instance.Initialize(coord, type);
            _spawnedItems[coord] = instance;
        }

        private StageItemBase GetPrefabForType(CellType type)
        {
            switch (type)
            {
                case CellType.BlueSphere: return blueSpherePrefab;
                case CellType.RedSphere: return redSpherePrefab;
                case CellType.BumperSphere: return bumperSpherePrefab;
                case CellType.Ring: return ringPrefab;
                default: return null;
            }
        }

        private void RemoveItemAt(GridCoord coord)
        {
            if (_spawnedItems.TryGetValue(coord, out StageItemBase existing))
            {
                _spawnedItems.Remove(coord);
                if (existing != null)
                {
                    if (Application.isPlaying) Destroy(existing.gameObject);
                    else DestroyImmediate(existing.gameObject);
                }
            }
        }

        private void ClearSpawnedItems()
        {
            foreach (KeyValuePair<GridCoord, StageItemBase> kvp in _spawnedItems)
            {
                if (kvp.Value != null)
                {
                    if (Application.isPlaying) Destroy(kvp.Value.gameObject);
                    else DestroyImmediate(kvp.Value.gameObject);
                }
            }
            _spawnedItems.Clear();
        }

        private void OnDestroy()
        {
            if (_board != null)
            {
                UnsubscribeBoardEvents(_board);
            }
        }
    }
}

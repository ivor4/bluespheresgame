using System.Collections.Generic;
using System.IO;
using BlueSpheres.Core;
using BlueSpheres.Runtime.Character;
using BlueSpheres.Runtime.Items;
using BlueSpheres.Runtime.Stage;
using BlueSpheres.Runtime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BlueSpheres.Editor
{
    /// <summary>
    /// Builds all native Unity assets for BlueSpheresGame:
    /// retro sprites, URP spherical ground material, prefabs with logical 2D/3D colliders,
    /// TestRoomLayout ScriptableObject, and the playable TestRoom.unity scene.
    /// </summary>
    public static class ProjectSetupBuilder
    {
        public const string PrefabsFolder = "Assets/BlueSpheres/Prefabs";
        public const string MaterialsFolder = "Assets/BlueSpheres/Materials";
        public const string DataFolder = "Assets/BlueSpheres/Data";
        public const string TestRoomScenePath = "Assets/Scenes/TestRoom.unity";

        [MenuItem("BlueSpheres/Generate All Assets & TestRoom")]
        public static void GenerateAllMenu()
        {
            GenerateAll();
            Debug.Log("[BlueSpheres] All sprites, prefabs, TestRoomLayout, and TestRoom.unity generated successfully!");
        }

        /// <summary>
        /// Entry point for Unity batchmode CLI execution (-executeMethod).
        /// </summary>
        public static void GenerateAllFromBatchmode()
        {
            GenerateAll();
            AssetDatabase.SaveAssets();
            Debug.Log("[BlueSpheres] Batchmode generation completed.");
        }

        public static void GenerateAll()
        {
            Directory.CreateDirectory(PrefabsFolder);
            Directory.CreateDirectory(MaterialsFolder);
            Directory.CreateDirectory(DataFolder);
            Directory.CreateDirectory("Assets/Scenes");

            GeneratedSpriteSet sprites = SpriteAssetGenerator.GenerateAllSprites();
            Material groundMat = CreateOrUpdateGroundMaterial();

            CreateItemPrefab<BlueSphereItem>(
                $"{PrefabsFolder}/BlueSphere.prefab", "BlueSphere", sprites.BlueSphere, sprites.Shadow, 0.42f, 0.90f);

            CreateItemPrefab<RedSphereItem>(
                $"{PrefabsFolder}/RedSphere.prefab", "RedSphere", sprites.RedSphere, sprites.Shadow, 0.42f, 0.90f);

            CreateItemPrefab<BumperSphereItem>(
                $"{PrefabsFolder}/BumperSphere.prefab", "BumperSphere", sprites.BumperSphere, sprites.Shadow, 0.42f, 0.94f);

            CreateRingPrefab(
                $"{PrefabsFolder}/Ring.prefab", sprites.RingFrames, sprites.Shadow);

            CreatePlayerPrefab(
                $"{PrefabsFolder}/Player.prefab", sprites);

            CreateGroundPrefab(
                $"{PrefabsFolder}/SphericalGround.prefab", groundMat);

            CreateHudCanvasPrefab(
                $"{PrefabsFolder}/HUDCanvas.prefab", sprites);

            CreateOrUpdateTestRoomLayout();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildTestRoomScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static Material CreateOrUpdateGroundMaterial()
        {
            string matPath = $"{MaterialsFolder}/SphericalGroundMat.mat";
            Shader shader = Shader.Find("BlueSpheres/SphericalCheckerboard");
            if (shader == null)
            {
                Debug.LogError("[BlueSpheres] Shader 'BlueSpheres/SphericalCheckerboard' not found.");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }

        private static T CreateItemPrefab<T>(
            string path,
            string name,
            Sprite mainSprite,
            Sprite shadowSprite,
            float heightOffset,
            float baseScale) where T : StageItemBase
        {
            var root = new GameObject(name);
            try
            {
                var col = root.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.20f;
                col.center = new Vector3(0f, 0.20f, 0f);

                var visualGo = new GameObject("Visual");
                visualGo.transform.SetParent(root.transform, false);
                var sr = visualGo.AddComponent<SpriteRenderer>();
                sr.sprite = mainSprite;
                sr.sortingOrder = 10;

                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(root.transform, false);
                shadowGo.transform.localScale = Vector3.one * 0.72f;
                var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
                shadowSr.sprite = shadowSprite;
                shadowSr.sortingOrder = 2;

                var item = root.AddComponent<T>();
                item.ConfigureVisualReferences(visualGo.transform, sr, shadowGo.transform, heightOffset, baseScale);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                return saved.GetComponent<T>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static RingItem CreateRingPrefab(string path, Sprite[] ringFrames, Sprite shadowSprite)
        {
            var root = new GameObject("Ring");
            try
            {
                var col = root.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.22f;
                col.center = new Vector3(0f, 0.22f, 0f);

                var visualGo = new GameObject("Visual");
                visualGo.transform.SetParent(root.transform, false);
                var sr = visualGo.AddComponent<SpriteRenderer>();
                sr.sprite = ringFrames != null && ringFrames.Length > 0 ? ringFrames[0] : null;
                sr.sortingOrder = 11;

                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(root.transform, false);
                shadowGo.transform.localScale = Vector3.one * 0.55f;
                var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
                shadowSr.sprite = shadowSprite;
                shadowSr.sortingOrder = 2;

                var item = root.AddComponent<RingItem>();
                item.ConfigureVisualReferences(visualGo.transform, sr, shadowGo.transform, 0.48f, 0.85f);
                item.SetSpinFrames(ringFrames);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                return saved.GetComponent<RingItem>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static PlayerController CreatePlayerPrefab(string path, GeneratedSpriteSet sprites)
        {
            var root = new GameObject("Player");
            try
            {
                var rb = root.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;

                var col = root.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.20f;
                col.center = new Vector3(0f, 0.20f, 0f);

                var visualGo = new GameObject("Visual");
                visualGo.transform.SetParent(root.transform, false);
                visualGo.transform.localPosition = new Vector3(0f, 0.52f, 0f);
                var sr = visualGo.AddComponent<SpriteRenderer>();
                sr.sprite = sprites.RunnerRunFrames != null && sprites.RunnerRunFrames.Length > 0
                    ? sprites.RunnerRunFrames[0]
                    : null;
                sr.sortingOrder = 20;

                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(root.transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shadowGo.transform.localScale = Vector3.one * 0.72f;
                var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
                shadowSr.sprite = sprites.Shadow;
                shadowSr.sortingOrder = 3;

                var animView = root.AddComponent<PlayerAnimatorView>();
                animView.Configure(visualGo.transform, sr, shadowGo.transform, sprites.RunnerRunFrames, sprites.RunnerJumpFrames);

                var controller = root.AddComponent<PlayerController>();
                InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
                controller.ConfigureReferences(inputAsset, animView);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                return saved.GetComponent<PlayerController>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static SphericalGroundRenderer CreateGroundPrefab(string path, Material groundMat)
        {
            var root = new GameObject("SphericalGround");
            try
            {
                root.AddComponent<MeshFilter>();
                var mr = root.AddComponent<MeshRenderer>();
                mr.sharedMaterial = groundMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                var renderer = root.AddComponent<SphericalGroundRenderer>();
                var so = new SerializedObject(renderer);
                so.FindProperty("groundMaterial").objectReferenceValue = groundMat;
                so.ApplyModifiedPropertiesWithoutUndo();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                return saved.GetComponent<SphericalGroundRenderer>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateHudCanvasPrefab(string path, GeneratedSpriteSet sprites)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("HUDCanvas");
            try
            {
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;

                var scaler = root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;

                root.AddComponent<GraphicRaycaster>();

                // Top Bar background
                GameObject topBar = CreateUiPanel("TopBar", root.transform,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -12f), new Vector2(-40f, 96f),
                    new Color(0.04f, 0.06f, 0.16f, 0.72f));

                // Left: Blue Spheres Counter
                CreateUiIcon("BlueIcon", topBar.transform, sprites.BlueSphere,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(58f, 58f));
                Text blueText = CreateUiText("BlueCountText", topBar.transform, font, "000", 42, FontStyle.Bold,
                    TextAnchor.MiddleLeft, new Color(0.45f, 0.80f, 1f, 1f),
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(165f, 0f), new Vector2(140f, 64f));

                // Center: Score, Speed, Theme
                Text scoreText = CreateUiText("ScoreText", topBar.transform, font, "SCORE 000000", 30, FontStyle.Bold,
                    TextAnchor.MiddleCenter, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(460f, 40f));

                Text speedText = CreateUiText("SpeedText", topBar.transform, font, "SPEED 100%", 24, FontStyle.Bold,
                    TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.35f, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-150f, -20f), new Vector2(240f, 34f));

                Text themeText = CreateUiText("ThemeText", topBar.transform, font, "FLOOR: ORANGE  [1-4]", 24, FontStyle.Bold,
                    TextAnchor.MiddleCenter, new Color(1f, 0.65f, 0.30f, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(165f, -20f), new Vector2(360f, 34f));

                // Right: Rings Counter
                CreateUiIcon("RingIcon", topBar.transform, sprites.RingFrames[0],
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-165f, 0f), new Vector2(56f, 56f));
                Text ringsText = CreateUiText("RingsCountText", topBar.transform, font, "000", 42, FontStyle.Bold,
                    TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.25f, 1f),
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-72f, 0f), new Vector2(120f, 64f));

                // Bottom Controls Hint Bar
                GameObject hintBar = CreateUiPanel("ControlsHint", root.transform,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 16f), new Vector2(1080f, 44f),
                    new Color(0.04f, 0.06f, 0.16f, 0.65f));
                CreateUiText("HintText", hintBar.transform, font,
                    "TURN: [A/D or Arrows]   |   JUMP (2 Spheres): [Space]   |   FLOOR COLOR: [1-4]   |   RESTART: [R]",
                    21, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.90f, 0.92f, 0.98f, 0.95f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060f, 38f));

                // Center Win / Game Over Overlay Panel
                GameObject overlayPanel = CreateUiPanel("StateOverlayPanel", root.transform,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(760f, 340f),
                    new Color(0.04f, 0.05f, 0.14f, 0.92f));

                Text titleText = CreateUiText("TitleText", overlayPanel.transform, font, "STAGE CLEAR!", 62, FontStyle.Bold,
                    TextAnchor.MiddleCenter, new Color(0.25f, 0.95f, 0.45f, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 92f), new Vector2(700f, 80f));

                Text summaryText = CreateUiText("SummaryText", overlayPanel.transform, font,
                    "SCORE: 000000 | RINGS: 000", 28, FontStyle.Normal,
                    TextAnchor.MiddleCenter, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(700f, 90f));

                GameObject btnGo = CreateUiPanel("RestartButton", overlayPanel.transform,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -104f), new Vector2(280f, 64f),
                    new Color(0.14f, 0.46f, 0.94f, 1f));
                Button restartBtn = btnGo.AddComponent<Button>();
                CreateUiText("ButtonLabel", btnGo.transform, font, "RESTART [R]", 28, FontStyle.Bold,
                    TextAnchor.MiddleCenter, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 56f));

                overlayPanel.SetActive(false);

                var hudView = root.AddComponent<HudView>();
                hudView.ConfigureReferences(blueText, ringsText, scoreText, speedText, themeText);

                var stateOverlay = root.AddComponent<GameStateOverlay>();
                stateOverlay.ConfigureReferences(overlayPanel, titleText, summaryText, restartBtn);

                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static StageLayoutAsset CreateOrUpdateTestRoomLayout()
        {
            string assetPath = $"{DataFolder}/TestRoomLayout.asset";
            StageLayoutAsset layout = AssetDatabase.LoadAssetAtPath<StageLayoutAsset>(assetPath);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<StageLayoutAsset>();
                AssetDatabase.CreateAsset(layout, assetPath);
            }

            layout.stageName = "Blue Spheres Test Room";
            layout.colorTheme = StageColorTheme.Orange;
            layout.sphereRadius = SphericalProjection.DefaultSphereRadius;
            layout.startDirection = CardinalDirection.North;
            layout.baseSpeed = 4.5f;
            layout.maxSpeedMultiplier = 1.5f;
            layout.speedRampDurationSeconds = 90f;
            layout.bumperKnockbackMultiplier = 1.25f;
            layout.bumperRecoverySeconds = 0.5f;
            layout.jumpDistanceInCells = 2.4f;
            layout.jumpPeakHeight = 1.6f;
            layout.jumpSafeClearanceHeight = 0.4f;
            layout.asciiMap = DefaultTestRoomMap.AsMultilineString();

            EditorUtility.SetDirty(layout);
            return layout;
        }

        private static void BuildTestRoomScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Load fresh prefab & layout asset references AFTER NewScene so none are invalidated
            StageLayoutAsset layout = AssetDatabase.LoadAssetAtPath<StageLayoutAsset>($"{DataFolder}/TestRoomLayout.asset");
            GameObject groundPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/SphericalGround.prefab");
            GameObject playerPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Player.prefab");
            GameObject hudPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/HUDCanvas.prefab");
            GameObject bluePrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/BlueSphere.prefab");
            GameObject redPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/RedSphere.prefab");
            GameObject bumperPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/BumperSphere.prefab");
            GameObject ringPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Ring.prefab");

            if (layout == null || groundPrefabGo == null || playerPrefabGo == null || hudPrefabGo == null ||
                bluePrefabGo == null || redPrefabGo == null || bumperPrefabGo == null || ringPrefabGo == null)
            {
                throw new System.InvalidOperationException(
                    "[BlueSpheres] One or more required assets could not be loaded from AssetDatabase before building TestRoom.");
            }

            // Directional Light
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Main Camera with StageCameraRig
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 56f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = StageThemePalette.GetColors(layout.colorTheme).HorizonSky;
            camGo.AddComponent<AudioListener>();
            var camRig = camGo.AddComponent<StageCameraRig>();

            // Prefab instances (always pass GameObject asset to PrefabUtility.InstantiatePrefab)
            var groundGo = (GameObject)PrefabUtility.InstantiatePrefab(groundPrefabGo);
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefabGo);
            var hudInst = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefabGo);

            var groundInst = groundGo != null ? groundGo.GetComponent<SphericalGroundRenderer>() : null;
            var playerInst = playerGo != null ? playerGo.GetComponent<PlayerController>() : null;

            if (groundInst == null || playerInst == null || hudInst == null)
            {
                throw new System.InvalidOperationException(
                    "[BlueSpheres] Failed to instantiate SphericalGround, Player, or HUDCanvas prefabs into TestRoom.");
            }

            ParsedStageLayout parsed = layout.Parse();
            Vector3 startPos = new Vector3(parsed.StartCoord.X, 0f, parsed.StartCoord.Y);
            playerInst.transform.position = startPos;
            groundInst.transform.position = startPos;
            camRig.SyncImmediate(startPos, layout.startDirection.ToYawDegrees());

            // Stage Controller
            var stageGo = new GameObject("StageController");
            var stageController = stageGo.AddComponent<StageController>();
            stageController.ConfigureRuntimeReferences(
                layout,
                groundInst,
                camRig,
                cam,
                playerInst,
                bluePrefabGo.GetComponent<BlueSphereItem>(),
                redPrefabGo.GetComponent<RedSphereItem>(),
                bumperPrefabGo.GetComponent<BumperSphereItem>(),
                ringPrefabGo.GetComponent<RingItem>(),
                hudInst.GetComponent<HudView>(),
                hudInst.GetComponent<GameStateOverlay>());
            EditorUtility.SetDirty(stageController);

            // EventSystem using New Input System UI Module
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, TestRoomScenePath);
            RegisterSceneInBuildSettings(TestRoomScenePath);
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject CreateUiPanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static void CreateUiIcon(
            string name,
            Transform parent,
            Sprite sprite,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
        }

        private static Text CreateUiText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            TextAnchor alignment,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }
    }
}

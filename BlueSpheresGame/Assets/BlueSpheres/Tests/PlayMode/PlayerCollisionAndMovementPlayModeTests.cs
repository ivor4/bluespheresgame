using System.Collections;
using BlueSpheres.Core;
using BlueSpheres.Runtime.Character;
using BlueSpheres.Runtime.Items;
using BlueSpheres.Runtime.Stage;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BlueSpheres.Tests.PlayMode
{
    public sealed class PlayerCollisionAndMovementPlayModeTests
    {
        private GameObject _root;
        private StageController _stage;
        private PlayerController _player;
        private StageLayoutAsset _layout;
        private GameObject _prefabsHolder;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            if (_prefabsHolder != null) Object.DestroyImmediate(_prefabsHolder);
            if (_layout != null) Object.DestroyImmediate(_layout);
        }

        private void BuildMiniStage(string[] mapRows, float baseSpeed = 4.5f)
        {
            _root = new GameObject("PlayModeTestStage");
            _prefabsHolder = new GameObject("RuntimeTestPrefabs");
            _prefabsHolder.SetActive(false);

            var bluePrefab = CreateRuntimeItemTemplate<BlueSphereItem>("BlueTemplate");
            var redPrefab = CreateRuntimeItemTemplate<RedSphereItem>("RedTemplate");
            var bumperPrefab = CreateRuntimeItemTemplate<BumperSphereItem>("BumperTemplate");
            var ringPrefab = CreateRuntimeItemTemplate<RingItem>("RingTemplate");

            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(_root.transform, false);
            var rb = playerGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var col = playerGo.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.20f;
            col.center = new Vector3(0f, 0.20f, 0f);
            _player = playerGo.AddComponent<PlayerController>();

            _layout = ScriptableObject.CreateInstance<StageLayoutAsset>();
            _layout.baseSpeed = baseSpeed;
            _layout.maxSpeedMultiplier = 1.5f;
            _layout.speedRampDurationSeconds = 90f;
            _layout.bumperKnockbackMultiplier = 1.25f;
            _layout.bumperRecoverySeconds = 0.45f;
            _layout.jumpDistanceInCells = 2.4f;
            _layout.jumpPeakHeight = 1.6f;
            _layout.jumpSafeClearanceHeight = 0.4f;
            _layout.startDirection = CardinalDirection.North;
            _layout.asciiMap = string.Join("\n", mapRows);

            var stageGo = new GameObject("StageController");
            stageGo.transform.SetParent(_root.transform, false);
            _stage = stageGo.AddComponent<StageController>();
            _stage.ConfigureRuntimeReferences(
                _layout,
                ground: null,
                camRig: null,
                cam: null,
                playerController: _player,
                bluePrefab: bluePrefab,
                redPrefab: redPrefab,
                bumperPrefab: bumperPrefab,
                ringItemPrefab: ringPrefab);
        }

        private T CreateRuntimeItemTemplate<T>(string name) where T : StageItemBase
        {
            var go = new GameObject(name);
            go.transform.SetParent(_prefabsHolder.transform, false);
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.20f;
            col.center = new Vector3(0f, 0.20f, 0f);
            return go.AddComponent<T>();
        }

        [UnityTest]
        public IEnumerator PlayerMovesForward_CollectsBlueSphere_AndSurvivesConversionToRed()
        {
            BuildMiniStage(new[]
            {
                ".......B",
                "........",
                "........",
                "....B...",
                "........",
                "....S...",
                "........",
                "........"
            }, baseSpeed: 5f);

            yield return null; // Start() runs

            Assert.AreEqual(2, _stage.Board.RemainingBlueSpheres);

            // Wait enough physics frames for player to move from Y=2 through Y=4 (Blue Sphere) and beyond
            float elapsed = 0f;
            while (elapsed < 0.85f)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }

            Assert.AreEqual(1, _stage.Board.RemainingBlueSpheres, "Blue sphere should have been collected");
            Assert.AreEqual(CellType.RedSphere, _stage.Board.GetCell(4, 4), "Collected blue sphere must turn Red");
            Assert.AreEqual(GameStatus.Playing, _stage.Board.Status, "Player must not die on the blue sphere it just converted to red");
        }

        [UnityTest]
        public IEnumerator PlayerHitsExistingRedSphere_TriggersGameOver()
        {
            BuildMiniStage(new[]
            {
                ".......B",
                "........",
                "........",
                "....R...",
                "........",
                "....S...",
                "........",
                "........"
            }, baseSpeed: 5f);

            yield return null;

            float elapsed = 0f;
            while (elapsed < 0.7f && _stage.Board.Status == GameStatus.Playing)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }

            Assert.AreEqual(GameStatus.Lost, _stage.Board.Status);
        }

        [UnityTest]
        public IEnumerator PlayerJumpsOverTwoConsecutiveRedSpheres_SafelyClearsBoth()
        {
            BuildMiniStage(new[]
            {
                ".......B",
                "........",
                "....R...",
                "....R...",
                "........",
                "....S...",
                "........",
                "........"
            }, baseSpeed: 5f);

            yield return null;

            // Advance until player is ~0.7 cells before first Red Sphere at Y=4 (player starts at Y=2 -> jump around Y=3.3)
            while (_player.LogicalPosition3D.z < 3.25f)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(_player.TriggerJump(), "Jump should initiate cleanly");

            // Advance past both Red Spheres (Y=4 and Y=5) until landing around Y=5.7
            float safety = 0f;
            while (_player.LogicalPosition3D.z < 5.75f && safety < 1.5f)
            {
                yield return new WaitForFixedUpdate();
                safety += Time.fixedDeltaTime;
            }

            Assert.AreEqual(GameStatus.Playing, _stage.Board.Status, "Well-timed jump must clear 2 consecutive Red Spheres");
            Assert.Greater(_player.LogicalPosition3D.z, 5.6f);
        }

        [UnityTest]
        public IEnumerator PlayerHitsBumperSphere_BouncesBackwardThenRecoversForward()
        {
            BuildMiniStage(new[]
            {
                ".......B",
                "........",
                "........",
                "....M...",
                "........",
                "....S...",
                "........",
                "........"
            }, baseSpeed: 5f);

            yield return null;

            bool observedNegativeVelocity = false;
            float elapsed = 0f;
            while (elapsed < 1.0f)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
                if (_player.CurrentSignedVelocity < -0.5f)
                {
                    observedNegativeVelocity = true;
                    break;
                }
            }

            Assert.IsTrue(observedNegativeVelocity, "Hitting Bumper Sphere must push player backward");

            // Wait for bumper recovery
            float recovery = 0f;
            while (recovery < 0.65f && _player.IsBouncing)
            {
                yield return new WaitForFixedUpdate();
                recovery += Time.fixedDeltaTime;
            }

            Assert.IsFalse(_player.IsBouncing);
            Assert.Greater(_player.CurrentSignedVelocity, 4.5f, "Player must recover forward speed after bounce");
        }

        [UnityTest]
        public IEnumerator QueuedTurnRight_ExecutesAtNextGridIntersection()
        {
            BuildMiniStage(new[]
            {
                ".......B",
                "........",
                "........",
                "........",
                "........",
                "....S...",
                "........",
                "........"
            }, baseSpeed: 4.5f);

            yield return null;

            yield return new WaitForFixedUpdate();
            _player.QueueTurnRight();

            float elapsed = 0f;
            while (_player.FacingDirection == CardinalDirection.North && elapsed < 0.6f)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }

            Assert.AreEqual(CardinalDirection.East, _player.FacingDirection);
            Assert.AreEqual(3f, _player.LogicalPosition3D.z, 0.05f, "Turn must snap cleanly to the grid intersection");
        }
    }
}

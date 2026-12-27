using BlueSpheres.Editor;
using BlueSpheres.Runtime.Character;
using BlueSpheres.Runtime.Stage;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlueSpheres.Tests.EditMode
{
    public sealed class TestRoomIntegrityTests
    {
        [Test]
        public void TestRoomScene_HasWiredPlayerGroundCameraHudAndItemPrefabs()
        {
            Scene previousScene = SceneManager.GetActiveScene();
            string previousPath = previousScene.path;

            Scene testRoom = EditorSceneManager.OpenScene(ProjectSetupBuilder.TestRoomScenePath, OpenSceneMode.Single);
            Assert.IsTrue(testRoom.IsValid(), "TestRoom.unity must exist and open cleanly");

            StageController stage = Object.FindAnyObjectByType<StageController>();
            Assert.IsNotNull(stage, "StageController must exist in TestRoom");

            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(player, "Player prefab instance must exist in TestRoom");

            SphericalGroundRenderer ground = Object.FindAnyObjectByType<SphericalGroundRenderer>();
            Assert.IsNotNull(ground, "SphericalGround prefab instance must exist in TestRoom");

            var so = new SerializedObject(stage);
            Assert.IsNotNull(so.FindProperty("stageLayout").objectReferenceValue, "stageLayout must be wired");
            Assert.IsNotNull(so.FindProperty("groundRenderer").objectReferenceValue, "groundRenderer must be wired");
            Assert.IsNotNull(so.FindProperty("player").objectReferenceValue, "player must be wired");
            Assert.IsNotNull(so.FindProperty("cameraRig").objectReferenceValue, "cameraRig must be wired");
            Assert.IsNotNull(so.FindProperty("mainCamera").objectReferenceValue, "mainCamera must be wired");
            Assert.IsNotNull(so.FindProperty("hudView").objectReferenceValue, "hudView must be wired");
            Assert.IsNotNull(so.FindProperty("stateOverlay").objectReferenceValue, "stateOverlay must be wired");
            Assert.IsNotNull(so.FindProperty("blueSpherePrefab").objectReferenceValue, "blueSpherePrefab must be wired");
            Assert.IsNotNull(so.FindProperty("redSpherePrefab").objectReferenceValue, "redSpherePrefab must be wired");
            Assert.IsNotNull(so.FindProperty("bumperSpherePrefab").objectReferenceValue, "bumperSpherePrefab must be wired");
            Assert.IsNotNull(so.FindProperty("ringPrefab").objectReferenceValue, "ringPrefab must be wired");

            if (!string.IsNullOrEmpty(previousPath) && previousPath != ProjectSetupBuilder.TestRoomScenePath)
            {
                EditorSceneManager.OpenScene(previousPath, OpenSceneMode.Single);
            }
        }
    }
}

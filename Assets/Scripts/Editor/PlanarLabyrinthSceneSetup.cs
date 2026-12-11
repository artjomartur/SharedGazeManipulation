using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using SharedGazeLabyrinth.Core;
using SharedGazeLabyrinth.Gaze;
using SharedGazeLabyrinth.Tracking;

namespace SharedGazeLabyrinth.Editor
{
    public static class PlanarLabyrinthSceneSetup
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = "Assets/Scenes/PlanarLabyrinth.unity";

        [MenuItem("Tools/Planar Labyrinth/Setup MR Physical Board Scene")]
        public static void SetupSceneMenu()
        {
            BuildScene(interactive: true);
        }

        /// <summary>
        /// Entry point for Unity -batchmode -executeMethod.
        /// </summary>
        public static void BuildSceneBatch()
        {
            BuildScene(interactive: false);
        }

        private static void BuildScene(bool interactive)
        {
            if (!Directory.Exists(SceneFolder))
            {
                Directory.CreateDirectory(SceneFolder);
                AssetDatabase.Refresh();
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Configure Main Camera inside an XR Origin / Camera Offset hierarchy (Passthrough-ready transparent black background)
            Camera mainCam = Camera.main;
            var xrOrigin = new GameObject("XR Origin (MR)");
            xrOrigin.transform.position = Vector3.zero;
            var cameraOffset = new GameObject("Camera Offset");
            cameraOffset.transform.SetParent(xrOrigin.transform, false);
            cameraOffset.transform.localPosition = new Vector3(0f, 1.36f, 0f);

            if (mainCam != null)
            {
                mainCam.transform.SetParent(cameraOffset.transform, false);
                mainCam.transform.localPosition = Vector3.zero;
                mainCam.transform.localRotation = Quaternion.identity;
                mainCam.nearClipPlane = 0.05f;
                mainCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                mainCam.clearFlags = CameraClearFlags.SolidColor;
            }

            // Create EventSystem for World-Space UI
            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();

            // Create Physical Board Tracker at tabletop position (no opaque virtual walls!)
            var boardGo = new GameObject("PhysicalBoardTracker");
            boardGo.transform.position = new Vector3(0f, 0.85f, 0.65f);
            var boardTracker = boardGo.AddComponent<PhysicalBoardTracker>();

            // Create Optical Gaze Pointer Controller
            var gazeGo = new GameObject("GazePointerController");
            var gaze = gazeGo.AddComponent<GazePointerController>();

            // Create Game Manager
            var gmGo = new GameObject("LabyrinthGameManager");
            var gm = gmGo.AddComponent<LabyrinthGameManager>();

            var so = new SerializedObject(gm);
            so.FindProperty("boardTracker").objectReferenceValue = boardTracker;
            so.FindProperty("gazeController").objectReferenceValue = gaze;
            so.FindProperty("mainCamera").objectReferenceValue = mainCam;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();

            Debug.Log($"[PlanarLabyrinthSceneSetup] MR Physical Board Scene saved to {ScenePath}");
            if (interactive)
            {
                EditorUtility.DisplayDialog(
                    "Planar Labyrinth MR Setup",
                    $"MR Scene created and saved at {ScenePath}.\n" +
                    "Enable OpenXR + Passthrough for your headset, and align PhysicalBoardTracker to your real table board.",
                    "OK");
            }
        }
    }
}

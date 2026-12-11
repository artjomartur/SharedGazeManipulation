using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SharedGazeLabyrinth.Tracking
{
    /// <summary>
    /// Represents the real physical labyrinth on the table.
    /// Virtual walls are NOT rendered; instead this aligns a coordinate plane to the physical board,
    /// tracks the physical ball/token (via external tracker or test input), and evaluates Start/Goal/Errors.
    /// </summary>
    public class PhysicalBoardTracker : MonoBehaviour
    {
        [Header("Physical Board Dimensions (Meters)")]
        [SerializeField] private float boardWidthMeters = 0.60f;
        [SerializeField] private float boardHeightMeters = 0.60f;

        [Header("Start & Goal Zones (Normalized 0..1 on Board)")]
        [SerializeField] private Vector2 startNormalized = new Vector2(0.10f, 0.10f);
        [SerializeField] private Vector2 goalNormalized = new Vector2(0.90f, 0.90f);
        [SerializeField] private float zoneRadiusMeters = 0.055f;

        [Header("Calibration Overlay & Test Mode")]
        [SerializeField] private bool showCalibrationOverlay = true;
        [SerializeField] private bool allowKeyboardTestToken = true;
        [SerializeField] private float testMoveSpeed = 0.35f;

        private GameObject overlayRoot;
        private GameObject trackedTokenMarker;
        private Vector2 tokenNormalized = new Vector2(0.10f, 0.10f);
        private bool goalTriggered;

        public float BoardWidthMeters => boardWidthMeters;
        public float BoardHeightMeters => boardHeightMeters;
        public Vector2 TokenNormalized => tokenNormalized;
        public Vector3 TokenWorldPosition => NormalizedToWorld(tokenNormalized, 0.01f);

        public event Action OnGoalReached;
        public event Action OnErrorReported;

        private void Awake()
        {
            BuildCalibrationOverlay();
            SetCalibrationOverlayVisible(showCalibrationOverlay);
        }

        private void Update()
        {
            if (allowKeyboardTestToken)
            {
                UpdateKeyboardTestToken();
            }

            if (trackedTokenMarker != null)
            {
                trackedTokenMarker.transform.position = TokenWorldPosition;
            }

            if (!goalTriggered)
            {
                float distToGoal = Vector3.Distance(
                    NormalizedToWorld(tokenNormalized, 0f),
                    NormalizedToWorld(goalNormalized, 0f));

                if (distToGoal <= zoneRadiusMeters)
                {
                    goalTriggered = true;
                    OnGoalReached?.Invoke();
                }
            }
        }

        /// <summary>
        /// Aligns the virtual tracking plane to two measured corners of the real physical board
        /// (e.g., touched with a VR controller or measured via AR marker).
        /// </summary>
        public void CalibrateFromTwoCorners(Vector3 bottomLeftWorld, Vector3 topRightWorld)
        {
            Vector3 center = (bottomLeftWorld + topRightWorld) * 0.5f;
            transform.position = center;

            Vector3 delta = topRightWorld - bottomLeftWorld;
            Vector3 flatForward = new Vector3(delta.x, 0f, delta.z);
            if (flatForward.sqrMagnitude > 0.0001f)
            {
                // Local +X = right, +Z = forward on table
                boardWidthMeters = Mathf.Max(0.10f, Mathf.Abs(delta.x));
                boardHeightMeters = Mathf.Max(0.10f, Mathf.Abs(delta.z));
            }

            RebuildOverlay();
        }

        /// <summary>
        /// Feed real-world 3D position of the tracked physical ball/token (e.g. from OptiTrack, OpenCV, Quest tracking).
        /// </summary>
        public void SetTrackedTokenWorldPos(Vector3 worldPos)
        {
            tokenNormalized = WorldToNormalized(worldPos);
        }

        /// <summary>
        /// Feed normalized (0..1, 0..1) 2D position of the tracked physical ball/token on the board.
        /// </summary>
        public void SetTrackedTokenNormalized(Vector2 norm01)
        {
            tokenNormalized = new Vector2(Mathf.Clamp01(norm01.x), Mathf.Clamp01(norm01.y));
        }

        /// <summary>
        /// Call from external tracking/sensor or experimenter hotkey when the participant makes a labyrinth error.
        /// </summary>
        public void ReportExternalError()
        {
            OnErrorReported?.Invoke();
        }

        public void ResetTrialState()
        {
            goalTriggered = false;
            tokenNormalized = startNormalized;
        }

        public void SetCalibrationOverlayVisible(bool visible)
        {
            showCalibrationOverlay = visible;
            if (overlayRoot != null)
            {
                overlayRoot.SetActive(visible);
            }
        }

        public void ToggleCalibrationOverlay()
        {
            SetCalibrationOverlayVisible(!showCalibrationOverlay);
        }

        public Vector3 NormalizedToWorld(Vector2 norm01, float localY = 0f)
        {
            float lx = (norm01.x - 0.5f) * boardWidthMeters;
            float lz = (norm01.y - 0.5f) * boardHeightMeters;
            return transform.TransformPoint(new Vector3(lx, localY, lz));
        }

        public Vector2 WorldToNormalized(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            float nx = (local.x / Mathf.Max(0.001f, boardWidthMeters)) + 0.5f;
            float ny = (local.z / Mathf.Max(0.001f, boardHeightMeters)) + 0.5f;
            return new Vector2(Mathf.Clamp01(nx), Mathf.Clamp01(ny));
        }

        public Vector3 ClampWorldToBoard(Vector3 worldPos, float localY = 0.003f)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            float halfW = boardWidthMeters * 0.5f;
            float halfH = boardHeightMeters * 0.5f;
            local.x = Mathf.Clamp(local.x, -halfW, halfW);
            local.z = Mathf.Clamp(local.z, -halfH, halfH);
            local.y = localY;
            return transform.TransformPoint(local);
        }

        private void UpdateKeyboardTestToken()
        {
            Vector2 move = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            move.x = Input.GetAxisRaw("Horizontal");
            move.y = Input.GetAxisRaw("Vertical");
#endif
            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                tokenNormalized.x = Mathf.Clamp01(tokenNormalized.x + (move.x * testMoveSpeed * Time.deltaTime) / boardWidthMeters);
                tokenNormalized.y = Mathf.Clamp01(tokenNormalized.y + (move.y * testMoveSpeed * Time.deltaTime) / boardHeightMeters);
            }
        }

        private void RebuildOverlay()
        {
            if (overlayRoot != null)
            {
                Destroy(overlayRoot);
                overlayRoot = null;
            }
            BuildCalibrationOverlay();
            SetCalibrationOverlayVisible(showCalibrationOverlay);
        }

        private void BuildCalibrationOverlay()
        {
            if (overlayRoot != null) return;

            overlayRoot = new GameObject("CalibrationOverlay");
            overlayRoot.transform.SetParent(transform, false);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");

            // Thin wireframe border around the physical board
            float t = 0.008f;
            CreateBar("BorderTop", new Vector3(0f, 0.001f, boardHeightMeters * 0.5f), new Vector3(boardWidthMeters + t, 0.002f, t), unlit, new Color(0.3f, 0.9f, 1f, 0.7f));
            CreateBar("BorderBottom", new Vector3(0f, 0.001f, -boardHeightMeters * 0.5f), new Vector3(boardWidthMeters + t, 0.002f, t), unlit, new Color(0.3f, 0.9f, 1f, 0.7f));
            CreateBar("BorderLeft", new Vector3(-boardWidthMeters * 0.5f, 0.001f, 0f), new Vector3(t, 0.002f, boardHeightMeters + t), unlit, new Color(0.3f, 0.9f, 1f, 0.7f));
            CreateBar("BorderRight", new Vector3(boardWidthMeters * 0.5f, 0.001f, 0f), new Vector3(t, 0.002f, boardHeightMeters + t), unlit, new Color(0.3f, 0.9f, 1f, 0.7f));

            // Start & Goal calibration markers
            CreateMarker("StartCalibrationMarker", startNormalized, zoneRadiusMeters * 2f, unlit, new Color(0.2f, 0.9f, 0.5f, 0.6f));
            CreateMarker("GoalCalibrationMarker", goalNormalized, zoneRadiusMeters * 2f, unlit, new Color(1.0f, 0.78f, 0.2f, 0.6f));

            // Tracked token indicator (useful for verifying tracking alignment)
            trackedTokenMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            trackedTokenMarker.name = "TrackedTokenDebugMarker";
            trackedTokenMarker.transform.SetParent(overlayRoot.transform, false);
            trackedTokenMarker.transform.localScale = Vector3.one * 0.025f;
            DestroyCollider(trackedTokenMarker);
            trackedTokenMarker.GetComponent<Renderer>().sharedMaterial = new Material(unlit) { color = new Color(0.2f, 0.7f, 1f, 0.85f) };
        }

        private void CreateBar(string barName, Vector3 localPos, Vector3 scale, Shader shader, Color color)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = barName;
            bar.transform.SetParent(overlayRoot.transform, false);
            bar.transform.localPosition = localPos;
            bar.transform.localScale = scale;
            DestroyCollider(bar);
            bar.GetComponent<Renderer>().sharedMaterial = new Material(shader) { color = color };
        }

        private void CreateMarker(string markerName, Vector2 normPos, float diameter, Shader shader, Color color)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = markerName;
            marker.transform.SetParent(overlayRoot.transform, false);
            marker.transform.position = NormalizedToWorld(normPos, 0.001f);
            marker.transform.localScale = new Vector3(diameter, 0.001f, diameter);
            DestroyCollider(marker);
            marker.GetComponent<Renderer>().sharedMaterial = new Material(shader) { color = color };
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }
        }
    }
}

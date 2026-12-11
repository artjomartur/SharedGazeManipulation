using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using SharedGazeLabyrinth.Tracking;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SharedGazeLabyrinth.Gaze
{
    public enum GazeManipulationPhase
    {
        None = 0,
        OnlyAManipulated = 1,
        OnlyBManipulated = 2,
        BothManipulated = 3
    }

    /// <summary>
    /// Tracks Participant A (local HMD/eye gaze) and Partner B (external/simulated gaze),
    /// applies optional manipulation independently to A and/or B, and renders optical gaze reticles
    /// directly onto the real physical board plane.
    /// </summary>
    public class GazePointerController : MonoBehaviour
    {
        [Header("Optical Gaze Display (Meters)")]
        [SerializeField] private float pointerLocalY = 0.003f;
        [SerializeField] private float pointerDiameter = 0.045f;
        [SerializeField] private float dwellRadius = 0.09f;
        [SerializeField] private float smoothSpeed = 12f;
        [SerializeField] private float manipulationOffsetMeters = 0.12f;

        [Header("Visibility & Simulation")]
        [SerializeField] private bool showLocalPointerA = true;
        [SerializeField] private bool showPartnerPointerB = true;
        [SerializeField] private bool simulatePartnerGazeWhenNoExternalInput = true;

        private GameObject pointerAObj;
        private GameObject pointerBObj;
        private PhysicalBoardTracker board;
        private Camera mainCam;

        private Vector3 trueWorldA;
        private Vector3 displayedWorldA;
        private Vector3 trueWorldB;
        private Vector3 displayedWorldB;

        private bool hasExternalPartnerGaze;
        private Vector3 externalPartnerWorldPos;
        private bool isDwellingOnPartner;

        private readonly List<UnityEngine.XR.InputDevice> eyeDevices = new List<UnityEngine.XR.InputDevice>();

        public GazeManipulationPhase CurrentPhase { get; private set; } = GazeManipulationPhase.None;

        public bool IsPointerAManipulated =>
            CurrentPhase == GazeManipulationPhase.OnlyAManipulated ||
            CurrentPhase == GazeManipulationPhase.BothManipulated;

        public bool IsPointerBManipulated =>
            CurrentPhase == GazeManipulationPhase.OnlyBManipulated ||
            CurrentPhase == GazeManipulationPhase.BothManipulated;

        public Vector3 TrueWorldPosA => trueWorldA;
        public Vector3 DisplayedWorldPosA => displayedWorldA;
        public Vector3 TrueWorldPosB => trueWorldB;
        public Vector3 DisplayedWorldPosB => displayedWorldB;

        public float DwellTimeSeconds { get; private set; }
        public int GlanceCount { get; private set; }
        public bool IsTracking { get; set; }

        public void Initialize(PhysicalBoardTracker physicalBoard, Camera cam)
        {
            board = physicalBoard;
            mainCam = cam != null ? cam : Camera.main;

            EnsurePointerVisuals();
            ResetMetrics();
        }

        public void SetPhase(GazeManipulationPhase phase)
        {
            CurrentPhase = phase;
        }

        public void ResetMetrics()
        {
            DwellTimeSeconds = 0f;
            GlanceCount = 0;
            isDwellingOnPartner = false;
            hasExternalPartnerGaze = false;

            if (board != null)
            {
                Vector3 center = board.transform.position;
                trueWorldA = center;
                displayedWorldA = center;
                trueWorldB = center;
                displayedWorldB = center;
            }
        }

        /// <summary>
        /// Feed Partner B's real gaze point in 3D world space (e.g., from networked second headset / eye tracker).
        /// </summary>
        public void SetExternalPartnerGazeWorldPos(Vector3 worldPos)
        {
            hasExternalPartnerGaze = true;
            externalPartnerWorldPos = board != null ? board.ClampWorldToBoard(worldPos, pointerLocalY) : worldPos;
        }

        /// <summary>
        /// Feed Partner B's real gaze point in normalized board coordinates (0..1, 0..1).
        /// </summary>
        public void SetExternalPartnerGazeNormalized(Vector2 norm01)
        {
            if (board == null) return;
            hasExternalPartnerGaze = true;
            externalPartnerWorldPos = board.NormalizedToWorld(norm01, pointerLocalY);
        }

        private void Update()
        {
            if (board == null) return;

            UpdateLocalGazeA();
            UpdatePartnerGazeB();

            if (IsTracking)
            {
                // Measure how often & how long Participant A's TRUE gaze looks at Partner B's DISPLAYED pointer
                float dist = Vector3.Distance(
                    new Vector3(trueWorldA.x, 0f, trueWorldA.z),
                    new Vector3(displayedWorldB.x, 0f, displayedWorldB.z));

                if (dist <= dwellRadius)
                {
                    DwellTimeSeconds += Time.deltaTime;
                    if (!isDwellingOnPartner)
                    {
                        isDwellingOnPartner = true;
                        GlanceCount++;
                    }
                }
                else if (dist > dwellRadius * 1.15f)
                {
                    isDwellingOnPartner = false;
                }
            }
        }

        private void UpdateLocalGazeA()
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null) return;

            Vector3 boardCenter = board.transform.TransformPoint(new Vector3(0f, pointerLocalY, 0f));
            Plane boardPlane = new Plane(board.transform.up, boardCenter);

            if (TryGetXREyeFixationWorld(out Vector3 eyeFixationWorld))
            {
                trueWorldA = board.ClampWorldToBoard(eyeFixationWorld, pointerLocalY);
            }
            else
            {
                Ray ray = XRSettings.isDeviceActive
                    ? new Ray(mainCam.transform.position, mainCam.transform.forward)
                    : mainCam.ScreenPointToRay(ReadPointerScreenPosition());

                if (boardPlane.Raycast(ray, out float enter))
                {
                    trueWorldA = board.ClampWorldToBoard(ray.GetPoint(enter), pointerLocalY);
                }
            }

            Vector3 targetDisplayedA = IsPointerAManipulated
                ? ApplyManipulation(trueWorldA, phaseOffsetRad: 0f)
                : trueWorldA;

            displayedWorldA = Vector3.Lerp(displayedWorldA, targetDisplayedA, Time.deltaTime * smoothSpeed);

            if (pointerAObj != null)
            {
                pointerAObj.SetActive(showLocalPointerA);
                pointerAObj.transform.position = displayedWorldA;
            }
        }

        private void UpdatePartnerGazeB()
        {
            if (hasExternalPartnerGaze)
            {
                trueWorldB = externalPartnerWorldPos;
            }
            else if (simulatePartnerGazeWhenNoExternalInput)
            {
                // Gentle scan ahead of the tracked physical token for single-user testing
                Vector3 tokenPos = board.TokenWorldPosition;
                float t = Time.time * 0.7f;
                Vector3 simOffset = new Vector3(Mathf.Cos(t) * 0.08f, 0f, Mathf.Sin(t * 0.8f) * 0.08f);
                trueWorldB = board.ClampWorldToBoard(tokenPos + simOffset, pointerLocalY);
            }

            Vector3 targetDisplayedB = IsPointerBManipulated
                ? ApplyManipulation(trueWorldB, phaseOffsetRad: 1.8f)
                : trueWorldB;

            displayedWorldB = Vector3.Lerp(displayedWorldB, targetDisplayedB, Time.deltaTime * smoothSpeed);

            if (pointerBObj != null)
            {
                pointerBObj.SetActive(showPartnerPointerB);
                pointerBObj.transform.position = displayedWorldB;
            }
        }

        private Vector3 ApplyManipulation(Vector3 accurateWorldPos, float phaseOffsetRad)
        {
            float angle = Time.time * 0.85f + phaseOffsetRad;
            Vector3 local = board.transform.InverseTransformPoint(accurateWorldPos);
            local += new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * manipulationOffsetMeters;
            Vector3 shiftedWorld = board.transform.TransformPoint(local);
            return board.ClampWorldToBoard(shiftedWorld, pointerLocalY);
        }

        private bool TryGetXREyeFixationWorld(out Vector3 fixationWorld)
        {
            fixationWorld = Vector3.zero;
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.EyeTracking, eyeDevices);
            for (int i = 0; i < eyeDevices.Count; i++)
            {
                if (eyeDevices[i].TryGetFeatureValue(UnityEngine.XR.CommonUsages.eyesData, out Eyes eyes) &&
                    eyes.TryGetFixationPoint(out Vector3 localFixation))
                {
                    Transform rigOrigin = mainCam != null && mainCam.transform.parent != null
                        ? mainCam.transform.parent
                        : null;
                    fixationWorld = rigOrigin != null ? rigOrigin.TransformPoint(localFixation) : localFixation;
                    return true;
                }
            }
            return false;
        }

        private void EnsurePointerVisuals()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");

            if (pointerAObj == null)
            {
                pointerAObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pointerAObj.name = "OpticalGazePointer_A";
                pointerAObj.transform.SetParent(transform, false);
                pointerAObj.transform.localScale = new Vector3(pointerDiameter, 0.0015f, pointerDiameter);
                DestroyCollider(pointerAObj);
                pointerAObj.GetComponent<Renderer>().sharedMaterial = new Material(unlit)
                {
                    color = new Color(0.15f, 0.90f, 1.0f, 0.95f)
                };
            }

            if (pointerBObj == null)
            {
                pointerBObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pointerBObj.name = "OpticalGazePointer_B";
                pointerBObj.transform.SetParent(transform, false);
                pointerBObj.transform.localScale = new Vector3(pointerDiameter * 1.25f, 0.0018f, pointerDiameter * 1.25f);
                DestroyCollider(pointerBObj);
                pointerBObj.GetComponent<Renderer>().sharedMaterial = new Material(unlit)
                {
                    color = new Color(1.0f, 0.25f, 0.70f, 0.95f)
                };
            }
        }

        private static Vector2 ReadPointerScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.position.ReadValue();
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return Vector2.zero;
#endif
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

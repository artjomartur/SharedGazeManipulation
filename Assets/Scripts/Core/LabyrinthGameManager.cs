using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using SharedGazeLabyrinth.Gaze;
using SharedGazeLabyrinth.Study;
using SharedGazeLabyrinth.Tracking;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SharedGazeLabyrinth.Core
{
    public class LabyrinthGameManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PhysicalBoardTracker boardTracker;
        [SerializeField] private GazePointerController gazeController;
        [SerializeField] private Camera mainCamera;

        [Header("Study / Evaluation Settings")]
        [SerializeField] private bool showPostPhaseQuestionnaire = true;
        [SerializeField] private bool showWorldHud = true;

        private readonly GazeManipulationPhase[] phaseOrder =
        {
            GazeManipulationPhase.None,
            GazeManipulationPhase.OnlyAManipulated,
            GazeManipulationPhase.OnlyBManipulated,
            GazeManipulationPhase.BothManipulated
        };

        private int currentPhaseIdx;
        private float elapsedTime;
        private int errorCount;
        private bool isPlayingPhase;

        // Post-phase questionnaire state
        private bool qManipulationNoticed;
        private int qTrustRating = 4;
        private int qCompetenceRating = 4;

        // World-Space VR UI references
        private Canvas worldCanvas;
        private GameObject hudPanel;
        private Text hudStatusText;
        private GameObject questionnairePanel;
        private Text qHeaderText;
        private Toggle qNoticedToggle;
        private Text qTrustText;
        private Text qCompText;
        private GameObject completionPanel;
        private Text completionInfoText;

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (boardTracker == null) boardTracker = FindAnyObjectByType<PhysicalBoardTracker>();
            if (gazeController == null) gazeController = FindAnyObjectByType<GazePointerController>();

            if (boardTracker != null)
            {
                boardTracker.OnGoalReached += HandleGoalReached;
                boardTracker.OnErrorReported += HandleErrorReported;
            }

            BuildWorldSpaceUI();
            StartPhase(0);
        }

        private void OnDestroy()
        {
            if (boardTracker != null)
            {
                boardTracker.OnGoalReached -= HandleGoalReached;
                boardTracker.OnErrorReported -= HandleErrorReported;
            }
        }

        private void Update()
        {
            if (isPlayingPhase)
            {
                elapsedTime += Time.deltaTime;
                RefreshHudText();
            }

            if (WasKeyPressedThisFrame(KeyCode.R))
            {
                StartPhase(currentPhaseIdx);
            }
            else if (WasKeyPressedThisFrame(KeyCode.N))
            {
                AdvancePhase();
            }
            else if (WasKeyPressedThisFrame(KeyCode.M) && gazeController != null)
            {
                int nextCond = ((int)gazeController.CurrentPhase + 1) % 4;
                gazeController.SetPhase((GazeManipulationPhase)nextCond);
                RefreshHudText();
            }
            else if (WasKeyPressedThisFrame(KeyCode.E))
            {
                HandleErrorReported();
            }
            else if (WasKeyPressedThisFrame(KeyCode.G))
            {
                HandleGoalReached();
            }
            else if (WasKeyPressedThisFrame(KeyCode.C) && boardTracker != null)
            {
                boardTracker.ToggleCalibrationOverlay();
            }
            else if (WasKeyPressedThisFrame(KeyCode.H))
            {
                showWorldHud = !showWorldHud;
                if (hudPanel != null) hudPanel.SetActive(showWorldHud);
            }
        }

        public void StartPhase(int phaseIndex)
        {
            if (questionnairePanel != null) questionnairePanel.SetActive(false);
            if (completionPanel != null) completionPanel.SetActive(false);

            currentPhaseIdx = Mathf.Clamp(phaseIndex, 0, phaseOrder.Length - 1);

            if (boardTracker != null)
            {
                boardTracker.ResetTrialState();
            }

            if (gazeController != null)
            {
                gazeController.Initialize(boardTracker, mainCamera);
                gazeController.SetPhase(phaseOrder[currentPhaseIdx]);
                gazeController.IsTracking = true;
            }

            PositionNonVRDesktopCamera();

            elapsedTime = 0f;
            errorCount = 0;
            isPlayingPhase = true;
            RefreshHudText();
        }

        private void HandleErrorReported()
        {
            if (!isPlayingPhase) return;
            errorCount++;
            RefreshHudText();
        }

        private void HandleGoalReached()
        {
            if (!isPlayingPhase) return;

            isPlayingPhase = false;
            if (gazeController != null)
            {
                gazeController.IsTracking = false;
            }

            if (showPostPhaseQuestionnaire && questionnairePanel != null)
            {
                qManipulationNoticed = false;
                qTrustRating = 4;
                qCompetenceRating = 4;
                if (qNoticedToggle != null) qNoticedToggle.isOn = false;
                qHeaderText.text = $"Phase {currentPhaseIdx + 1} Complete! (Time: {elapsedTime:F1}s | Errors: {errorCount})";
                RefreshQuestionnaireTexts();
                questionnairePanel.SetActive(true);
            }
            else
            {
                SaveCurrentPhaseRecord();
                AdvancePhase();
            }
        }

        private void SaveCurrentPhaseRecord()
        {
            var record = new PhaseTrialRecord
            {
                TimestampUtc = DateTime.UtcNow.ToString("o"),
                PhaseIndex = currentPhaseIdx + 1,
                Condition = gazeController != null ? gazeController.CurrentPhase : GazeManipulationPhase.None,
                PartnerPointerManipulated = gazeController != null && gazeController.IsPointerBManipulated,
                MazeSeed = currentPhaseIdx + 1,
                TaskCompletionTimeSeconds = elapsedTime,
                ErrorCount = errorCount,
                GlanceCount = gazeController != null ? gazeController.GlanceCount : 0,
                DwellTimeSeconds = gazeController != null ? gazeController.DwellTimeSeconds : 0f,
                ManipulationNoticed = qManipulationNoticed,
                TrustRating = qTrustRating,
                CompetenceRating = qCompetenceRating
            };

            StudyLogger.AppendRecord(record);
        }

        private void AdvancePhase()
        {
            if (currentPhaseIdx + 1 < phaseOrder.Length)
            {
                StartPhase(currentPhaseIdx + 1);
            }
            else
            {
                if (questionnairePanel != null) questionnairePanel.SetActive(false);
                if (completionPanel != null)
                {
                    completionInfoText.text = $"All 4 Phases Completed!\n\nCSV saved to:\n{StudyLogger.GetSessionFilePath()}";
                    completionPanel.SetActive(true);
                }
            }
        }

        private void PositionNonVRDesktopCamera()
        {
            if (XRSettings.isDeviceActive || mainCamera == null || boardTracker == null) return;

            Vector3 boardPos = boardTracker.transform.position;
            mainCamera.transform.position = boardPos + new Vector3(0f, 0.72f, -0.52f);
            mainCamera.transform.LookAt(boardPos);
        }

        private void RefreshHudText()
        {
            if (hudStatusText == null) return;
            string cond = gazeController != null ? gazeController.CurrentPhase.ToString() : "None";
            int glances = gazeController != null ? gazeController.GlanceCount : 0;
            float dwell = gazeController != null ? gazeController.DwellTimeSeconds : 0f;

            hudStatusText.text =
                $"<b>Physical Labyrinth MR — Phase {currentPhaseIdx + 1}/{phaseOrder.Length}</b>\n" +
                $"Gaze Condition: {cond}   |   Time: {elapsedTime:F1} s   |   Errors: {errorCount}\n" +
                $"Partner Glances: {glances}   |   Dwell Time: {dwell:F1} s\n" +
                "<size=16>[C] Calibration Overlay  [E] +Error  [G] Goal  [M] Gaze Mode  [H] Hide HUD</size>";
        }

        private void RefreshQuestionnaireTexts()
        {
            if (qTrustText != null) qTrustText.text = $"Partner Trustworthiness (1-7): {qTrustRating}";
            if (qCompText != null) qCompText.text = $"Partner Competence (1-7): {qCompetenceRating}";
        }

        private void BuildWorldSpaceUI()
        {
            if (worldCanvas != null) return;

            var canvasGo = new GameObject("MR_WorldSpace_HUD");
            Vector3 boardPos = boardTracker != null ? boardTracker.transform.position : new Vector3(0f, 0.85f, 0.65f);
            canvasGo.transform.position = boardPos + new Vector3(0f, 0.34f, 0.44f);
            canvasGo.transform.rotation = Quaternion.Euler(16f, 0f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.0010f;

            worldCanvas = canvasGo.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.worldCamera = mainCamera;

            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(820f, 520f);

            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            hudPanel = CreatePanel(canvasGo.transform, "HudPanel", new Vector2(0f, 165f), new Vector2(780f, 145f), new Color(0.08f, 0.10f, 0.15f, 0.85f));
            hudStatusText = CreateText(hudPanel.transform, "HudText", "", 21, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(740f, 125f));
            hudPanel.SetActive(showWorldHud);

            questionnairePanel = CreatePanel(canvasGo.transform, "QuestionnairePanel", new Vector2(0f, -65f), new Vector2(780f, 300f), new Color(0.10f, 0.12f, 0.18f, 0.96f));
            qHeaderText = CreateText(questionnairePanel.transform, "QHeader", "Phase Complete!", 24, TextAnchor.MiddleCenter, new Vector2(0f, 110f), new Vector2(740f, 40f));

            qNoticedToggle = CreateToggle(questionnairePanel.transform, "NoticedToggle", "Did you notice gaze pointer manipulation?", new Vector2(0f, 55f), val => qManipulationNoticed = val);

            qTrustText = CreateText(questionnairePanel.transform, "TrustLabel", "Partner Trustworthiness (1-7): 4", 20, TextAnchor.MiddleLeft, new Vector2(-110f, 0f), new Vector2(420f, 36f));
            CreateButton(questionnairePanel.transform, "TrustMinus", "-", new Vector2(180f, 0f), new Vector2(56f, 36f), () => { qTrustRating = Mathf.Max(1, qTrustRating - 1); RefreshQuestionnaireTexts(); });
            CreateButton(questionnairePanel.transform, "TrustPlus", "+", new Vector2(250f, 0f), new Vector2(56f, 36f), () => { qTrustRating = Mathf.Min(7, qTrustRating + 1); RefreshQuestionnaireTexts(); });

            qCompText = CreateText(questionnairePanel.transform, "CompLabel", "Partner Competence (1-7): 4", 20, TextAnchor.MiddleLeft, new Vector2(-110f, -50f), new Vector2(420f, 36f));
            CreateButton(questionnairePanel.transform, "CompMinus", "-", new Vector2(180f, -50f), new Vector2(56f, 36f), () => { qCompetenceRating = Mathf.Max(1, qCompetenceRating - 1); RefreshQuestionnaireTexts(); });
            CreateButton(questionnairePanel.transform, "CompPlus", "+", new Vector2(250f, -50f), new Vector2(56f, 36f), () => { qCompetenceRating = Mathf.Min(7, qCompetenceRating + 1); RefreshQuestionnaireTexts(); });

            CreateButton(questionnairePanel.transform, "SaveContinueBtn", "Save & Next Phase", new Vector2(0f, -110f), new Vector2(280f, 46f), () =>
            {
                SaveCurrentPhaseRecord();
                AdvancePhase();
            });
            questionnairePanel.SetActive(false);

            completionPanel = CreatePanel(canvasGo.transform, "CompletionPanel", new Vector2(0f, -65f), new Vector2(780f, 260f), new Color(0.10f, 0.14f, 0.18f, 0.96f));
            completionInfoText = CreateText(completionPanel.transform, "CompletionText", "", 21, TextAnchor.MiddleCenter, new Vector2(0f, 30f), new Vector2(720f, 140f));
            CreateButton(completionPanel.transform, "RestartBtn", "Restart Study", new Vector2(0f, -80f), new Vector2(240f, 46f), () => StartPhase(0));
            completionPanel.SetActive(false);
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor alignment, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = Color.white;
            txt.supportRichText = true;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return txt;
        }

        private static void CreateButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, Action onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.22f, 0.48f, 0.85f, 1f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            CreateText(go.transform, "Label", label, 20, TextAnchor.MiddleCenter, Vector2.zero, size);
        }

        private static Toggle CreateToggle(Transform parent, string name, string label, Vector2 anchoredPos, Action<bool> onChanged)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(620f, 36f);

            var toggle = go.AddComponent<Toggle>();

            var bg = CreatePanel(go.transform, "Background", new Vector2(-280f, 0f), new Vector2(30f, 30f), new Color(0.25f, 0.28f, 0.35f, 1f));
            var check = CreatePanel(bg.transform, "Checkmark", Vector2.zero, new Vector2(20f, 20f), new Color(0.25f, 0.85f, 0.55f, 1f));

            toggle.targetGraphic = bg.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = false;
            toggle.onValueChanged.AddListener(val => onChanged?.Invoke(val));

            CreateText(go.transform, "Label", label, 20, TextAnchor.MiddleLeft, new Vector2(25f, 0f), new Vector2(540f, 36f));
            return toggle;
        }

        private static bool WasKeyPressedThisFrame(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                return key switch
                {
                    KeyCode.R => kb.rKey.wasPressedThisFrame,
                    KeyCode.N => kb.nKey.wasPressedThisFrame,
                    KeyCode.M => kb.mKey.wasPressedThisFrame,
                    KeyCode.E => kb.eKey.wasPressedThisFrame,
                    KeyCode.G => kb.gKey.wasPressedThisFrame,
                    KeyCode.C => kb.cKey.wasPressedThisFrame,
                    KeyCode.H => kb.hKey.wasPressedThisFrame,
                    _ => false
                };
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SharedGazeLabyrinth.Labyrinth
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 0.45f;
        [SerializeField] private float wallHitCooldown = 0.55f;
        [SerializeField] private Color normalColor = new Color(0.25f, 0.65f, 1.0f, 1f);
        [SerializeField] private Color hitFlashColor = new Color(1.0f, 0.25f, 0.25f, 1f);

        private Rigidbody rb;
        private Renderer playerRenderer;
        private Material playerMat;
        private float lastWallHitTime = -10f;
        private float flashTimer;

        private readonly List<UnityEngine.XR.InputDevice> xrDevices = new List<UnityEngine.XR.InputDevice>();

        public bool CanMove { get; set; } = true;

        public event Action OnWallHit;
        public event Action OnGoalReached;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            playerRenderer = GetComponent<Renderer>();
            if (playerRenderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                playerMat = new Material(shader) { color = normalColor };
                playerRenderer.sharedMaterial = playerMat;
            }
        }

        public void ResetToPosition(Vector3 worldPos)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.position = worldPos;
            lastWallHitTime = -10f;
            flashTimer = 0f;
            if (playerMat != null)
            {
                playerMat.color = normalColor;
            }
        }

        private void Update()
        {
            if (flashTimer > 0f && playerMat != null)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f)
                {
                    playerMat.color = normalColor;
                }
            }
        }

        private void FixedUpdate()
        {
            if (!CanMove)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            Vector2 input = ReadMoveInput();
            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }
            Vector3 velocity = new Vector3(input.x, 0f, input.y) * moveSpeed;
            rb.linearVelocity = velocity;
        }

        private Vector2 ReadMoveInput()
        {
            Vector2 move = Vector2.zero;

            // 1. VR Controller Thumbstick (Left or Right hand primary2DAxis)
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, xrDevices);
            for (int i = 0; i < xrDevices.Count; i++)
            {
                if (xrDevices[i].TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 axis) &&
                    axis.sqrMagnitude > 0.04f)
                {
                    move += axis;
                }
            }

            if (move.sqrMagnitude > 0.04f)
            {
                return move;
            }

            // 2. Desktop Keyboard fallback (WASD / Arrow keys)
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                return move;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            move.x = Input.GetAxisRaw("Horizontal");
            move.y = Input.GetAxisRaw("Vertical");
#endif
            return move;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!CanMove) return;

            if (collision.gameObject.name == "MazeWall" && Time.time - lastWallHitTime >= wallHitCooldown)
            {
                lastWallHitTime = Time.time;
                flashTimer = 0.2f;
                if (playerMat != null)
                {
                    playerMat.color = hitFlashColor;
                }
                OnWallHit?.Invoke();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!CanMove) return;

            if (other.gameObject.name == "GoalZone")
            {
                OnGoalReached?.Invoke();
            }
        }
    }
}

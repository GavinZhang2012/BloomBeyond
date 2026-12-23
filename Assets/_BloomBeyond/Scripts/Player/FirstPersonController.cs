using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Player
{
    /// <summary>
    /// Simple first-person walking, jumping + mouse look.
    /// Uses Unity's CharacterController component, which is the equivalent of Godot's
    /// CharacterBody3D + move_and_slide(): it collides with walls but isn't pushed by physics.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Tooltip("The camera (child object). It tilts up/down; the body turns left/right.")]
        [SerializeField] private Transform cameraPivot;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float sprintSpeed = 6f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float jumpHeight = 0.9f;

        [Header("Look")]
        [SerializeField] private float lookSensitivity = 2f;
        [SerializeField, Range(10f, 89f)] private float maxLookAngle = 85f;

        /// <summary>Planet gravity: 1 = normal, 0.5 = floaty low gravity (Glimmermarsh).</summary>
        public float GravityScale { get; set; } = 1f;

        private CharacterController controller;
        private float pitch;              // Up/down camera angle.
        private float verticalVelocity;   // For gravity and jumping.

        private static bool InputLocked => Game.Instance != null && Game.Instance.InputLocked;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraPivot == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraPivot = cam.transform;
            }
        }

        // Start runs once, after every object's Awake. Good for things that affect the whole game.
        private void Start() => SetCursorLocked(true);

        private void Update()
        {
            // Esc frees the mouse (handy in the Editor); clicking the game view grabs it again.
            if (InputHelper.EscapePressed) SetCursorLocked(false);
            else if (Cursor.lockState != CursorLockMode.Locked && InputHelper.ClickPressed) SetCursorLocked(true);

            bool canControl = Cursor.lockState == CursorLockMode.Locked && !InputLocked;
            if (canControl) Look();
            Move(canControl ? InputHelper.Move : Vector2.zero, canControl && InputHelper.JumpPressed);
        }

        private void Look()
        {
            Vector2 delta = InputHelper.LookDelta * lookSensitivity;

            // Turn the whole body left/right (yaw)...
            transform.Rotate(0f, delta.x, 0f);

            // ...but only tilt the camera up/down (pitch), clamped so you can't flip over.
            pitch = Mathf.Clamp(pitch - delta.y, -maxLookAngle, maxLookAngle);
            if (cameraPivot != null) cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        private void Move(Vector2 input, bool jump)
        {
            float speed = InputHelper.SprintHeld ? sprintSpeed : walkSpeed;
            float g = gravity * GravityScale;

            // transform.forward / transform.right are the body's facing directions
            // (Godot: -transform.basis.z / transform.basis.x. Note Unity's forward is +Z!).
            Vector3 velocity = (transform.right * input.x + transform.forward * input.y) * speed;

            // Keep a tiny downward push while grounded so isGrounded stays reliable.
            if (controller.isGrounded)
            {
                if (verticalVelocity < 0f) verticalVelocity = -2f;
                // Jump speed needed to reach jumpHeight: v = sqrt(2 * h * |g|). Low gravity = higher jumps!
                if (jump) verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity) * Mathf.Lerp(1f, 1.15f, 1f - GravityScale);
            }
            verticalVelocity += g * Time.deltaTime;
            velocity.y = verticalVelocity;

            // CharacterController.Move wants a DISTANCE this frame, so multiply by deltaTime.
            controller.Move(velocity * Time.deltaTime);
        }

        /// <summary>Instantly moves the player (travel / respawn), facing the given direction.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            // A CharacterController overrides position changes while enabled, so switch it off briefly.
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            verticalVelocity = 0f;
            pitch = 0f;
            if (cameraPivot != null) cameraPivot.localEulerAngles = Vector3.zero;
        }

        /// <summary>Turns the view toward a point (used by the ending cutscene).</summary>
        public void LookAt(Vector3 point, float t)
        {
            Vector3 flat = point - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), t);
            pitch = Mathf.Lerp(pitch, -12f, t);
            if (cameraPivot != null) cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

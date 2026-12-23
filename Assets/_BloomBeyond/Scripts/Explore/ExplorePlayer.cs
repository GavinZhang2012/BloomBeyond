using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// Third-person movement for the planet stages (Super Mario Galaxy-ish).
    /// Uses Unity's CharacterController: a capsule that slides along walls and walks up slopes
    /// and steps, moved with Move() (Godot: CharacterBody3D + move_and_slide()).
    ///
    ///   WASD   move (relative to the camera)     Space  jump (hold = higher)
    ///   J      swing the leaf-blade (smash boulders, ring chimes)
    ///   Shift  dash (once you have it)           E      talk / interact (PlayerInteractor)
    ///
    /// Falling off the world or touching lava sends you back to the last checkpoint.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ExplorePlayer : MonoBehaviour
    {
        [Header("Move")]
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float groundAcceleration = 45f;
        [SerializeField] private float airAcceleration = 22f;
        [SerializeField] private float turnSpeed = 900f;

        [Header("Jump")]
        [SerializeField] private float jumpHeight = 2.3f;
        [SerializeField] private float gravity = 30f;
        [SerializeField] private float fallMultiplier = 1.3f;
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBuffer = 0.12f;

        [Header("Dash (once unlocked)")]
        [SerializeField] private float dashSpeed = 17f;
        [SerializeField] private float dashTime = 0.2f;
        [SerializeField] private float dashCooldown = 0.5f;

        [Header("Attack")]
        [SerializeField] private float attackReach = 0.9f;
        [SerializeField] private float attackRadius = 1.1f;
        [SerializeField] private float attackCooldown = 0.32f;
        [SerializeField] private GameObject slash;

        [Header("World")]
        [Tooltip("Below this height you've fallen off: back to the last checkpoint.")]
        [SerializeField] private float killY = -12f;
        [SerializeField] private Transform visual;
        [SerializeField] private Transform cameraTransform;

        public bool Grounded { get; private set; }
        public Vector3 Velocity => new Vector3(horizontal.x, vertical, horizontal.z);
        public bool CanDash => GameFlow.Instance != null && GameFlow.Instance.HasMove("dash");

        private CharacterController controller;
        private Vector3 horizontal;
        private float vertical;
        private float coyoteTimer, bufferTimer, nextAttack, dashEnds, nextDash;
        private bool jumpCut, airDashUsed, dashing, respawning;
        private Vector3 facingDir = Vector3.forward;
        private Vector3 checkpoint;
        private float checkpointYaw;
        private Vector2 squash = Vector2.one;
        private Vector3 visualBaseScale = Vector3.one;
        private float walkCycle;
        private readonly Collider[] hits = new Collider[24];
        private readonly HashSet<IHittable> hitThisSwing = new HashSet<IHittable>();

        private bool Locked => GameFlow.Instance != null && GameFlow.Instance.InputLocked;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (visual != null) visualBaseScale = visual.localScale;
            if (slash != null) slash.SetActive(false);
            facingDir = transform.forward;
            SetCheckpoint(transform.position, transform.eulerAngles.y);
        }

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        public void SetCheckpoint(Vector3 position, float yaw)
        {
            checkpoint = position;
            checkpointYaw = yaw;
        }

        // ================= Update =================

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || respawning) { UpdateVisual(); return; }

            Vector2 input = Locked ? Vector2.zero : InputHelper.Move;
            if (!Locked && InputHelper.JumpPressed) bufferTimer = jumpBuffer;
            bufferTimer -= dt;

            // Camera-relative direction: "up" on the keyboard = away from the camera.
            Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            camForward.y = 0f;
            camForward = camForward.sqrMagnitude > 0.001f ? camForward.normalized : Vector3.forward;
            Vector3 camRight = new Vector3(camForward.z, 0f, -camForward.x);
            Vector3 wish = camForward * input.y + camRight * input.x;
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            // ---- Dash ----
            if (!Locked && InputHelper.DashPressed && CanDash && !dashing && Time.time >= nextDash && (Grounded || !airDashUsed))
            {
                dashing = true;
                dashEnds = Time.time + dashTime;
                nextDash = Time.time + dashCooldown;
                if (!Grounded) airDashUsed = true;
                if (wish.sqrMagnitude > 0.01f) facingDir = wish.normalized;
                squash = new Vector2(1.3f, 0.75f);
                Sfx.Play(SfxType.Dash, 0.4f);
            }
            if (dashing)
            {
                horizontal = facingDir * dashSpeed;
                vertical = 0f;
                if (Time.time >= dashEnds) { dashing = false; horizontal = facingDir * moveSpeed; }
            }
            else
            {
                // ---- Run ----
                float accel = Grounded ? groundAcceleration : airAcceleration;
                horizontal = Vector3.MoveTowards(horizontal, wish * moveSpeed, accel * dt);
                if (wish.sqrMagnitude > 0.01f) facingDir = Vector3.RotateTowards(facingDir, wish.normalized, turnSpeed * Mathf.Deg2Rad * dt, 1f);

                // ---- Jump ----
                if (bufferTimer > 0f && coyoteTimer > 0f)
                {
                    vertical = Mathf.Sqrt(2f * gravity * jumpHeight);
                    bufferTimer = 0f;
                    coyoteTimer = 0f;
                    jumpCut = false;
                    squash = new Vector2(0.8f, 1.2f);
                    Sfx.Play(SfxType.Jump, 0.3f);
                }
                if (vertical > 0f && !jumpCut && (Locked || !InputHelper.JumpHeld))
                {
                    vertical *= jumpCutMultiplier;   // Let go early: short hop.
                    jumpCut = true;
                }
                vertical -= (vertical < 0f ? gravity * fallMultiplier : gravity) * dt;
                vertical = Mathf.Max(vertical, -30f);
            }

            bool wasGrounded = Grounded;
            CollisionFlags flags = controller.Move((horizontal + Vector3.up * vertical) * dt);
            Grounded = (flags & CollisionFlags.Below) != 0 || (controller.isGrounded && vertical <= 0f);
            if ((flags & CollisionFlags.Above) != 0 && vertical > 0f) vertical = 0f;   // Bonk your head.

            if (Grounded)
            {
                coyoteTimer = coyoteTime;
                airDashUsed = false;
                if (vertical < 0f) vertical = -3f;   // Keep feet glued to slopes.
                if (!wasGrounded)
                {
                    squash = new Vector2(1.25f, 0.8f);
                    Sfx.Play(SfxType.Land, 0.2f);
                }
            }
            else coyoteTimer -= dt;

            // ---- Attack ----
            if (!Locked && (InputHelper.AttackPressed || InputHelper.HeavyPressed) && Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                StartCoroutine(Swing());
            }

            CheckHazards();
            if (transform.position.y < killY) Respawn("You fell! Back to the checkpoint.");
            UpdateVisual();
        }

        private IEnumerator Swing()
        {
            Sfx.Play(SfxType.Swing, 0.3f);
            if (slash != null) slash.SetActive(true);
            hitThisSwing.Clear();
            for (float t = 0f; t < 0.12f; t += Time.deltaTime)
            {
                Vector3 center = transform.position + Vector3.up * 0.9f + facingDir * attackReach;
                int n = Physics.OverlapSphereNonAlloc(center, attackRadius, hits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
                for (int i = 0; i < n; i++)
                {
                    var target = hits[i].GetComponentInParent<IHittable>();
                    if (target == null || hitThisSwing.Contains(target)) continue;
                    hitThisSwing.Add(target);
                    target.Hit(transform.position);
                    Sfx.Play(SfxType.Hit, 0.4f);
                }
                yield return null;
            }
            if (slash != null) slash.SetActive(false);
        }

        private void CheckHazards()
        {
            int n = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.35f, 0.4f, hits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var hazard = hits[i].GetComponent<Hazard>();
                if (hazard != null) { Respawn(hazard.Message); return; }
            }
        }

        // ================= Respawn =================

        public void Respawn(string message)
        {
            if (respawning) return;
            StartCoroutine(RespawnRoutine(message));
        }

        private IEnumerator RespawnRoutine(string message)
        {
            respawning = true;
            Sfx.Play(SfxType.Hurt, 0.5f);
            if (!string.IsNullOrEmpty(message)) Hud.Toast(message, Hud.Coral);
            Hud.FadeTo(1f, 0.2f);
            yield return new WaitForSecondsRealtime(0.25f);
            Teleport(checkpoint, checkpointYaw);
            Hud.FadeTo(0f, 0.35f);
            yield return new WaitForSecondsRealtime(0.2f);
            respawning = false;
        }

        /// <summary>Moves the player instantly (the CharacterController must be off while we do it).</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            horizontal = Vector3.zero;
            vertical = 0f;
            dashing = false;
            facingDir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var cam = cameraTransform != null ? cameraTransform.GetComponent<OrbitCamera>() : null;
            if (cam != null) cam.SnapBehind(yaw);
        }

        // ================= Visual =================

        private void UpdateVisual()
        {
            if (visual == null) return;
            float dt = Time.deltaTime;
            if (facingDir.sqrMagnitude > 0.001f)
                visual.rotation = Quaternion.RotateTowards(visual.rotation, Quaternion.LookRotation(facingDir), 1080f * dt);

            float speed = new Vector2(horizontal.x, horizontal.z).magnitude;
            walkCycle += dt * speed * 2.2f;
            float bob = Grounded && speed > 0.5f && !dashing ? Mathf.Abs(Mathf.Sin(walkCycle)) * 0.08f : 0f;
            visual.localPosition = Vector3.up * bob;

            squash = Vector2.Lerp(squash, Vector2.one, 12f * dt);
            visual.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z * squash.x);
        }
    }
}

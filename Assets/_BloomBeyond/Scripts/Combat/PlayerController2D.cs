using System;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// 2D side-view movement for the battle arenas (Shovel Knight / Hollow Knight style).
    ///
    /// We don't use Unity's built-in gravity: this script sets the velocity itself every physics
    /// step, and the physics engine only handles bumping into walls and floors. That gives exact,
    /// snappy control. (Godot: a CharacterBody2D with your own velocity + move_and_slide().)
    ///
    /// Feel tricks included (all tweakable in the Inspector):
    ///   coyote time   - you can still jump for a moment after walking off a ledge
    ///   jump buffer   - pressing jump just before landing still jumps
    ///   variable jump - let go of Space early for a short hop
    ///   faster fall   - falling is a bit quicker than rising, so jumps feel less floaty
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Health))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Run")]
        [SerializeField] private float runSpeed = 7.5f;
        [SerializeField] private float groundAcceleration = 90f;
        [SerializeField] private float airAcceleration = 60f;

        [Header("Jump")]
        [SerializeField] private float jumpHeight = 3.4f;
        [SerializeField] private float gravity = 42f;
        [SerializeField] private float fallMultiplier = 1.6f;
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.45f;
        [SerializeField] private float maxFallSpeed = 20f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBuffer = 0.12f;

        [Header("Dash (unlocked later in the game)")]
        [SerializeField] private bool canDash;
        [SerializeField] private float dashSpeed = 17f;
        [SerializeField] private float dashTime = 0.15f;
        [SerializeField] private float dashCooldown = 0.45f;

        [Header("Getting hurt")]
        [SerializeField] private float knockbackSpeed = 8f;
        [SerializeField] private float hurtControlLock = 0.3f;

        [Header("Visual")]
        [Tooltip("The model. It turns to face left/right and squashes when jumping and landing.")]
        [SerializeField] private Transform visual;

        public int Facing { get; private set; } = 1;
        public bool Grounded { get; private set; }
        public bool IsDashing { get; private set; }
        public Health Health { get; private set; }
        public bool CanDash { get => canDash; set => canDash = value; }
        public event Action Jumped;
        public event Action Landed;

        private Rigidbody2D rb;
        private BoxCollider2D box;
        private Renderer[] renderers;
        private float inputX;
        private bool jumpHeld, wantDash;
        private float coyoteTimer, bufferTimer, controlLockedUntil, dashEndsAt, nextDashAt;
        private bool airDashUsed, jumpCut;
        private Vector3 visualBaseScale = Vector3.one;
        private Vector2 squash = Vector2.one;
        private float yaw = 120f, roll;

        private bool InputLocked => Health.IsDead || (GameFlow.Instance != null && GameFlow.Instance.InputLocked);
        private bool ControlLocked => Time.time < controlLockedUntil;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            Health = GetComponent<Health>();

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;   // We do gravity ourselves.
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;   // Smooth on screen between physics steps.
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sharedMaterial = new PhysicsMaterial2D("Player (no friction)") { friction = 0f, bounciness = 0f };   // Don't stick to walls.

            if (visual != null)
            {
                visualBaseScale = visual.localScale;
                renderers = visual.GetComponentsInChildren<Renderer>();
            }
            Health.Damaged += OnDamaged;
        }

        private void Update()
        {
            if (!InputLocked)
            {
                inputX = InputHelper.Move.x;
                // In the side view, W / Up arrow jump too (on planets W walks forward instead).
                jumpHeld = InputHelper.JumpHeld || InputHelper.UpHeld;
                if (InputHelper.JumpPressed || InputHelper.UpPressed) bufferTimer = jumpBuffer;
                if (InputHelper.DashPressed) wantDash = true;
                if (Mathf.Abs(inputX) > 0.1f && !IsDashing && !ControlLocked) Facing = inputX > 0f ? 1 : -1;
            }
            else
            {
                inputX = 0f;
                jumpHeld = false;
            }
            bufferTimer -= Time.deltaTime;
            UpdateVisual();
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            bool wasGrounded = Grounded;
            Grounded = CheckGround();
            if (Grounded)
            {
                coyoteTimer = coyoteTime;
                airDashUsed = false;
                if (!wasGrounded)
                {
                    squash = new Vector2(1.25f, 0.8f);
                    Sfx.Play(SfxType.Land, 0.25f);
                    Landed?.Invoke();
                }
            }
            else coyoteTimer -= dt;

            Vector2 v = rb.linearVelocity;

            // ---- Dash: a short, fixed-speed burst that ignores gravity ----
            if (IsDashing)
            {
                if (Time.time < dashEndsAt) { rb.linearVelocity = new Vector2(Facing * dashSpeed, 0f); return; }
                IsDashing = false;
                Health.Invincible = false;
                v = new Vector2(Facing * runSpeed, 0f);
            }
            if (wantDash)
            {
                wantDash = false;
                if (canDash && !InputLocked && !ControlLocked && Time.time >= nextDashAt && (Grounded || !airDashUsed))
                {
                    IsDashing = true;
                    dashEndsAt = Time.time + dashTime;
                    nextDashAt = Time.time + dashCooldown;
                    if (!Grounded) airDashUsed = true;
                    Health.Invincible = true;   // Dash through attacks.
                    squash = new Vector2(1.35f, 0.75f);
                    Sfx.Play(SfxType.Dash, 0.4f);
                    rb.linearVelocity = new Vector2(Facing * dashSpeed, 0f);
                    return;
                }
            }

            // ---- Run ----
            if (!ControlLocked)
            {
                float accel = Grounded ? groundAcceleration : airAcceleration;
                v.x = Mathf.MoveTowards(v.x, inputX * runSpeed, accel * dt);
            }

            // ---- Jump (buffer + coyote time) ----
            if (bufferTimer > 0f && coyoteTimer > 0f && !ControlLocked && !InputLocked)
            {
                v.y = Mathf.Sqrt(2f * gravity * jumpHeight);   // Physics: the speed needed to reach jumpHeight.
                bufferTimer = 0f;
                coyoteTimer = 0f;
                Grounded = false;
                jumpCut = false;
                squash = new Vector2(0.8f, 1.2f);
                Sfx.Play(SfxType.Jump, 0.3f);
                Jumped?.Invoke();
            }

            // ---- Gravity ----
            if (v.y > 0f && !jumpHeld && !jumpCut)
            {
                v.y *= jumpCutMultiplier;   // Released early: short hop.
                jumpCut = true;
            }
            float g = v.y < 0f ? gravity * fallMultiplier : gravity;
            v.y = Mathf.Max(v.y - g * dt, -maxFallSpeed);
            if (Grounded && v.y < 0f) v.y = -2f;   // Keep feet glued to the floor.

            rb.linearVelocity = v;
        }

        private bool CheckGround()
        {
            if (rb.linearVelocity.y > 0.05f) return false;   // Rising: not grounded (and lets us jump up through lily pads).
            Bounds b = box.bounds;
            RaycastHit2D hit = Physics2D.BoxCast(new Vector2(b.center.x, b.min.y + 0.05f), new Vector2(b.size.x * 0.9f, 0.05f),
                                                 0f, Vector2.down, 0.1f, Layers.WalkableMask);
            return hit.collider != null && hit.normal.y > 0.5f;
        }

        // ---------------- Called by other scripts ----------------

        /// <summary>Pogo / bounce upward (down-strike hit).</summary>
        public void Bounce(float speed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, speed);
            jumpCut = true;          // Letting go of Space must not cut the bounce short.
            airDashUsed = false;
            squash = new Vector2(0.8f, 1.2f);
        }

        /// <summary>Small push back after hitting something with the sword.</summary>
        public void Recoil(float speedX)
        {
            rb.linearVelocity = new Vector2(speedX, rb.linearVelocity.y);
            controlLockedUntil = Mathf.Max(controlLockedUntil, Time.time + 0.06f);
        }

        private void OnDamaged(DamageInfo info)
        {
            IsDashing = false;
            controlLockedUntil = Time.time + hurtControlLock;
            float dir = info.Direction.x >= 0f ? 1f : -1f;
            rb.linearVelocity = new Vector2(dir * knockbackSpeed, 7f);
            Sfx.Play(SfxType.Hurt, 0.6f);
            TimeControl.HitStop(0.08f);
            ArenaCamera.Shake(0.3f, 0.25f);
        }

        // ---------------- Visual: facing, squash & stretch, hurt blink ----------------

        private void UpdateVisual()
        {
            if (visual == null) return;
            float dt = Time.unscaledDeltaTime;

            // Models are built facing +Z (away from the camera). 120 degrees = facing right, turned slightly toward the camera.
            float targetYaw = Facing > 0 ? 120f : 240f;
            yaw = Mathf.MoveTowards(yaw, targetYaw, 1200f * dt);
            roll = Mathf.MoveTowards(roll, Health.IsDead ? 90f : 0f, 300f * dt);
            visual.localRotation = Quaternion.Euler(0f, 0f, roll * -Facing) * Quaternion.Euler(0f, yaw, 0f);

            squash = Vector2.Lerp(squash, Vector2.one, 12f * dt);
            visual.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z * squash.x);

            bool blink = Health.IsInvulnerable && !IsDashing && !Health.IsDead && !Health.Invincible;
            bool show = !blink || Mathf.Repeat(Time.unscaledTime, 0.14f) < 0.08f;
            foreach (Renderer r in renderers)
                if (r != null) r.enabled = show;
        }
    }
}

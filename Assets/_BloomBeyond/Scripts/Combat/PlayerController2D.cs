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

        [Header("Flash-Step (Shift; Corvus teaches it in the cold open)")]
        [SerializeField] private bool canDash;
        [SerializeField] private float flashStepSpeed = 32f;
        [SerializeField] private float flashStepTime = 0.09f;
        [SerializeField] private float dashCooldown = 0.45f;
        [SerializeField] private int afterimages = 3;
        [Tooltip("After a heavy L hit, pressing Shift within this many seconds zips to the enemy (chase).")]
        [SerializeField] private float chaseWindow = 0.7f;
        [Tooltip("How long the player hangs in the air after a chase or an air hit (for air combos).")]
        [SerializeField] private float chaseHang = 0.45f;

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
        /// <summary>The Breeze Dash (C / Shift) is unlocked: by PlayerSkills, or forced on for this scene.</summary>
        public bool CanDash { get => canDash || PlayerSkills.Has(Skill.Dash); set => canDash = value; }
        public event Action Jumped;
        public event Action Landed;
        /// <summary>Fired when a chase flash-step lands next to the enemy.</summary>
        public event Action Chased;

        /// <summary>Can't move or jump (charging the aura).</summary>
        public bool Rooted { get; set; }
        /// <summary>The glowing material the afterimages use (set by PlayerCombat).</summary>
        public Material GhostMaterial { get; set; }
        public bool Hanging => Time.time < hangUntil;

        private Rigidbody2D rb;
        private BoxCollider2D box;
        private Renderer[] renderers;
        private float inputX;
        private bool jumpHeld, wantDash;
        private float coyoteTimer, bufferTimer, controlLockedUntil, dashEndsAt, nextDashAt;
        private bool airDashUsed, jumpCut;
        private Vector2 dashVelocity;
        private int afterimagesLeft;
        private float nextAfterimageAt, hangUntil, chaseUntil;
        private Transform chaseTarget;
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
            if (!InputLocked && Rooted)
            {
                inputX = 0f;
                jumpHeld = false;
                if (InputHelper.DashPressed) wantDash = true;
            }
            else if (!InputLocked)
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

            // ---- Flash-Step: a very short, very fast burst that ignores gravity ----
            if (IsDashing)
            {
                if (afterimagesLeft > 0 && Time.time >= nextAfterimageAt) SpawnAfterimage();
                if (Time.time < dashEndsAt) { rb.linearVelocity = dashVelocity; return; }
                IsDashing = false;
                Health.Invincible = false;
                v = dashVelocity.sqrMagnitude > 0.01f ? new Vector2(Facing * runSpeed, 0f) : Vector2.zero;
            }
            if (wantDash)
            {
                wantDash = false;
                bool ready = CanDash && !InputLocked && Time.time >= nextDashAt;
                if (ready && chaseTarget != null && Time.time < chaseUntil && chaseTarget.gameObject.activeInHierarchy)
                {
                    FlashStepTo(chaseTarget);   // Chase-combo: zip to the enemy we just knocked away.
                    return;
                }
                if (ready && !ControlLocked && (Grounded || !airDashUsed))
                {
                    IsDashing = true;
                    dashVelocity = new Vector2(Facing * flashStepSpeed, 0f);
                    dashEndsAt = Time.time + flashStepTime;
                    nextDashAt = Time.time + dashCooldown;
                    if (!Grounded) airDashUsed = true;
                    Health.Invincible = true;   // Dash through attacks.
                    squash = new Vector2(1.35f, 0.75f);
                    afterimagesLeft = afterimages;
                    nextAfterimageAt = Time.time;
                    SpawnAfterimage();
                    Sfx.Play(SfxType.Dash, 0.4f);
                    rb.linearVelocity = dashVelocity;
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
            if (Hanging && !Grounded)
            {
                // Air-combo hang: float in place for a moment so the next hits can land.
                v.y = v.y < 0f ? 0f : Mathf.MoveTowards(v.y, 0f, gravity * dt);
            }
            else
            {
                float g = v.y < 0f ? gravity * fallMultiplier : gravity;
                v.y = Mathf.Max(v.y - g * dt, -maxFallSpeed);
            }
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

        /// <summary>Hang in the air for a moment (air combos). Does nothing on the ground.</summary>
        public void Hang(float seconds)
        {
            if (!Grounded) hangUntil = Mathf.Max(hangUntil, Time.time + seconds);
        }

        /// <summary>A heavy hit knocked this enemy away: Shift in the next moment chases it.</summary>
        public void SetChaseTarget(Transform target)
        {
            chaseTarget = target;
            chaseUntil = Time.time + chaseWindow;
        }

        /// <summary>Moves the player instantly (doors, respawns), stopping all motion.</summary>
        public void Teleport(Vector3 position, int face = 0)
        {
            position.z = 0f;
            rb.position = position;
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
            IsDashing = false;
            hangUntil = 0f;
            chaseTarget = null;
            if (face != 0) Facing = face > 0 ? 1 : -1;
        }

        /// <summary>Acts as if Shift was pressed (automated test).</summary>
        public void DevDash() => wantDash = true;

        private void FlashStepTo(Transform target)
        {
            Vector2 from = rb.position;
            Vector2 t = target.position;
            float side = Mathf.Sign(from.x - t.x);   // Arrive on the side we came from...
            if (side == 0f) side = -Facing;
            Vector2 dest = t + new Vector2(side * 1.2f, 0.8f);   // ...a bit above it, in mid-air.

            // Don't teleport into walls or the floor.
            Vector2 delta = dest - from;
            float dist = delta.magnitude;
            if (dist > 0.01f)
            {
                RaycastHit2D hit = Physics2D.BoxCast(from + box.offset, box.size * 0.9f, 0f, delta / dist, dist, Layers.SolidMask);
                if (hit.collider != null) dest = from + delta / dist * Mathf.Max(0f, hit.distance - 0.05f);
            }

            for (int i = 0; i < afterimages; i++)
                Afterimage.Spawn(visual, Vector3.Lerp(from, dest, i / (float)Mathf.Max(1, afterimages)), GhostMaterial);

            rb.position = dest;
            transform.position = dest;
            rb.linearVelocity = Vector2.zero;
            Facing = side > 0f ? -1 : 1;   // Face the enemy.
            chaseTarget = null;
            nextDashAt = Time.time + dashCooldown;
            airDashUsed = true;
            IsDashing = true;              // A blink of i-frames.
            dashVelocity = Vector2.zero;
            dashEndsAt = Time.time + 0.08f;
            afterimagesLeft = 0;
            Health.Invincible = true;
            hangUntil = Time.time + chaseHang;
            squash = new Vector2(0.75f, 1.3f);
            Sfx.Play(SfxType.Dash, 0.5f);
            ArenaCamera.Shake(0.12f, 0.1f);
            Chased?.Invoke();
        }

        private void SpawnAfterimage()
        {
            afterimagesLeft--;
            nextAfterimageAt = Time.time + flashStepTime / Mathf.Max(1, afterimages);
            Afterimage.Spawn(visual, rb.position, GhostMaterial);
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

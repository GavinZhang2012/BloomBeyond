using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Rigs;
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
    ///   J      punch combo: left jab, right cross, spinning kick (in the air: a flying kick)
    ///   K      ki blast: a bolt that flies ahead and hits the first thing it meets (targets, chimes, critters)
    ///   L      heavy: a shockwave haymaker that hits all around you (in the air: a ground SLAM)
    ///   Shift  dash (once you have it)           E      talk / interact (PlayerInteractor)
    ///
    /// The hero is the same code-built sci-fi fighter as in the 2D fights (HeroRig), animated from this script.
    /// Falling off the world or touching lava sends you back to the last checkpoint.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ExplorePlayer : MonoBehaviour, IHeroBody
    {
        [Header("Move")]
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float groundAcceleration = 45f;
        [SerializeField] private float airAcceleration = 22f;
        [SerializeField] private float turnSpeed = 900f;

        [Header("Jump")]
        [SerializeField] private float jumpApex = 2.8f;   // (Renamed from jumpHeight so old scenes pick up the floatier jump.)
        [SerializeField] private float fallGravity = 20f;     // Floatier than before: about 1 s in the air per jump.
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
        [Tooltip("Old leaf-blade slash effect (no longer used: the hero fights with fists and ki).")]
        [SerializeField] private GameObject slash;
        [SerializeField] private float comboWindow = 0.55f;
        [SerializeField] private float kiCooldown = 0.45f;
        [SerializeField] private float kiSpeed = 22f;
        [SerializeField] private float heavyCooldown = 0.9f;
        [SerializeField] private float heavyRadius = 2.4f;
        [SerializeField] private float slamSpeed = 26f;
        [Tooltip("Swap the old placeholder for the sci-fi hero rig.")]
        [SerializeField] private bool sciFiRig = true;

        [Header("World")]
        [Tooltip("Below this height you've fallen off: back to the last checkpoint.")]
        [SerializeField] private float killY = -12f;
        [SerializeField] private Transform visual;
        [SerializeField] private Transform cameraTransform;

        public bool Grounded { get; private set; }
        public Vector3 Velocity => new Vector3(horizontal.x, vertical, horizontal.z);
        public Vector3 Facing => facingDir;
        public bool CanDash => GameFlow.Instance != null && GameFlow.Instance.HasMove("dash");
        public HeroRig Rig { get; private set; }
        /// <summary>The Mixamo-animated toon hero (used when its model and animator are in Resources; else the code rig).</summary>
        public HeroAvatar Avatar { get; private set; }

        private CharacterController controller;
        private Vector3 horizontal;
        private float vertical;
        private float coyoteTimer, bufferTimer, nextAttack, dashEnds, nextDash, nextKi, nextHeavy, comboUntil, stunUntil;
        private int comboStep;
        private bool jumpCut, airDashUsed, dashing, respawning, slamming;
        private Vector3 facingDir = Vector3.forward;
        private Vector3 checkpoint;
        private float checkpointYaw;
        private Vector2 squash = Vector2.one;
        private Vector3 visualBaseScale = Vector3.one;
        private float walkCycle;
        private readonly Collider[] hits = new Collider[24];
        private readonly HashSet<IHittable> hitThisSwing = new HashSet<IHittable>();

        private bool Locked => GameFlow.Instance != null && GameFlow.Instance.InputLocked;

        // IHeroBody (the rig reads these).
        Transform IHeroBody.BodyRoot => transform;
        Vector2 IHeroBody.BodyVelocity => new Vector2(new Vector2(horizontal.x, horizontal.z).magnitude, vertical);
        bool IHeroBody.BodyGrounded => Grounded;
        bool IHeroBody.BodyDashing => dashing || slamming;
        bool IHeroBody.BodyPowering => false;
        Health IHeroBody.BodyHealth => null;
        Vector3 IHeroBody.BodyBack => -facingDir;
        bool IHeroBody.BodyPlanar => false;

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
            if (sciFiRig && visual != null)
            {
                Avatar = HeroAvatar.Build(visual, this);
                if (Avatar == null) Rig = HeroRig.Build(visual, this);
            }
            if (Rig == null && Avatar == null) BladeSkin.Apply(transform);   // Old model only: the blade color bought at the Bloom Station.
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            if (GetComponent<BloomTrail>() == null) gameObject.AddComponent<BloomTrail>();   // Healed worlds bloom where you walk.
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

            bool stunned = Time.time < stunUntil;
            Vector2 input = Locked || stunned ? Vector2.zero : InputHelper.Move;
            if (!Locked && !stunned && InputHelper.JumpPressed) bufferTimer = jumpBuffer;
            bufferTimer -= dt;

            // Camera-relative direction: "up" on the keyboard = away from the camera.
            Vector3 camForward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            camForward.y = 0f;
            camForward = camForward.sqrMagnitude > 0.001f ? camForward.normalized : Vector3.forward;
            Vector3 camRight = new Vector3(camForward.z, 0f, -camForward.x);
            Vector3 wish = camForward * input.y + camRight * input.x;
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            // ---- Dash ----
            if (!Locked && !slamming && InputHelper.DashPressed && CanDash && !dashing && Time.time >= nextDash && (Grounded || !airDashUsed))
            {
                dashing = true;
                dashEnds = Time.time + dashTime;
                nextDash = Time.time + dashCooldown;
                if (!Grounded) airDashUsed = true;
                if (wish.sqrMagnitude > 0.01f) facingDir = wish.normalized;
                squash = new Vector2(1.3f, 0.75f);
                Sfx.Play(SfxType.Dash, 0.4f);
                Fx3D.Burst(transform.position + Vector3.up * 0.8f, RigKit.RimBright, 0.9f, 0.18f);
                Rig?.Cartwheel();   // Every Shift is a cartwheel out here.
                Avatar?.Cartwheel();
            }
            else if (!Locked && !slamming && InputHelper.DashPressed && !CanDash && !dashing && Time.time >= nextDash)
            {
                // No dash learned yet: Shift is still a (just-for-fun) cartwheel.
                nextDash = Time.time + dashCooldown;
                Rig?.Cartwheel();
                Avatar?.Cartwheel();
            }
            if (slamming)
            {
                horizontal = Vector3.MoveTowards(horizontal, Vector3.zero, 40f * dt);
                vertical = -slamSpeed;
            }
            else if (dashing)
            {
                horizontal = facingDir * dashSpeed;
                vertical = 0f;
                if (Time.time >= dashEnds) { dashing = false; horizontal = facingDir * moveSpeed; }
            }
            else
            {
                // ---- Run ----
                float accel = Grounded ? groundAcceleration : airAcceleration;
                float speedCap = Time.time < nextAttack - attackCooldown * 0.4f && Grounded ? moveSpeed * 0.35f : moveSpeed;   // Plant your feet to punch.
                horizontal = Vector3.MoveTowards(horizontal, wish * speedCap, accel * dt);
                if (wish.sqrMagnitude > 0.01f) facingDir = Vector3.RotateTowards(facingDir, wish.normalized, turnSpeed * Mathf.Deg2Rad * dt, 1f);

                // ---- Jump ----
                if (bufferTimer > 0f && coyoteTimer > 0f)
                {
                    vertical = Mathf.Sqrt(2f * fallGravity * jumpApex);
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
                vertical -= (vertical < 0f ? fallGravity * fallMultiplier : fallGravity) * dt;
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
                if (slamming) SlamLand();
                if (vertical < 0f) vertical = -3f;   // Keep feet glued to slopes.
                if (!wasGrounded)
                {
                    squash = new Vector2(1.25f, 0.8f);
                    Sfx.Play(SfxType.Land, 0.2f);
                }
            }
            else coyoteTimer -= dt;

            // ---- No J / K / L out here: exploring is jumping, dashing and E ----
            if (!Locked && !stunned)
            {
                if (!Grounded && vertical < -1f) Stomp();
                if (dashing) DashBash();
                AimAtTargets();
            }

            CheckHazards();
            if (transform.position.y < killY) Respawn("You fell! Back to the checkpoint.");
            UpdateVisual();
        }

        // ================= Planet moves (stomp, dash-bash, ki flick) =================

        /// <summary>Landing on a critter bops it (2 damage) and bounces you back up, Mario-style.</summary>
        private void Stomp()
        {
            Vector3 feet = transform.position + Vector3.up * 0.15f;
            int n = Physics.OverlapSphereNonAlloc(feet, 0.55f, hits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].transform.IsChildOf(transform)) continue;
                var critter = hits[i].GetComponentInParent<ExploreCritter>();
                if (critter == null || critter.transform.position.y > transform.position.y - 0.1f) continue;
                critter.Strike(transform.position + Vector3.up, 2);
                vertical = Mathf.Sqrt(2f * fallGravity * jumpApex * 0.75f);   // Bounce off.
                jumpCut = !InputHelper.JumpHeld;                              // Hold Space to bounce higher.
                coyoteTimer = 0f;
                airDashUsed = false;
                squash = new Vector2(1.3f, 0.75f);
                Rig?.Tuck(0.25f);
                Fx3D.Ring(critter.transform.position + Vector3.up * 0.3f, RigKit.RimBright, 1.2f, 0.2f);
                Sfx.Play(SfxType.Land, 0.5f, 1.4f);
                return;
            }
        }

        /// <summary>A flash-step barrels through critters in the way.</summary>
        private void DashBash()
        {
            HitAround(transform.position + Vector3.up * 0.7f + facingDir * 0.4f, 0.9f, 1, false);
        }

        private KiTarget aimed;

        /// <summary>Floating ki targets: face one (in range, nothing else to talk to) and press E to flick a ki shot at it.</summary>
        private void AimAtTargets()
        {
            aimed = null;
            var interactor = GetComponent<PlayerInteractor>();
            if (interactor != null && interactor.Current != null) return;
            Vector3 look = cameraTransform != null ? cameraTransform.forward : facingDir;
            look.y = 0f; look.Normalize();
            float best = 0.55f;
            foreach (KiTarget k in KiTarget.All)
            {
                if (k == null || k.Lit) continue;
                Vector3 to = k.transform.position - transform.position;
                if (to.sqrMagnitude > 16f * 16f) continue;
                Vector3 flat = new Vector3(to.x, 0f, to.z).normalized;
                float dot = Vector3.Dot(flat, look);
                if (dot > best) { best = dot; aimed = k; }
            }
            if (aimed == null) return;
            Hud.SetPrompt("[E] Flick a ki shot at the target");
            if (InputHelper.InteractPressed && Time.time >= nextKi)
            {
                nextKi = Time.time + kiCooldown;
                Vector3 from = transform.position + Vector3.up * 1.0f + facingDir * 0.4f;
                Vector3 to = aimed.transform.position - from;
                facingDir = new Vector3(to.x, 0f, to.z).normalized;
                Rig?.Ki(false);
                Sfx.Play(SfxType.Spit, 0.4f, 1.4f);
                KiBolt3D.Fire(from, to.normalized * kiSpeed * 1.4f, transform);
            }
        }

        // ================= Old attacks (2D-style; not bound to any key on the planets) =================

        private void Punch()
        {
            bool air = !Grounded;
            if (Time.time > comboUntil) comboStep = 0;
            int step = air ? 2 : comboStep;
            comboStep = (comboStep + 1) % 3;
            comboUntil = Time.time + comboWindow;
            bool finisher = step == 2;
            nextAttack = Time.time + (finisher ? attackCooldown * 1.3f : attackCooldown * 0.75f);

            if (Rig != null)
            {
                if (finisher) Rig.Kick();
                else Rig.Punch(step);
            }
            if (finisher && air) { horizontal = facingDir * moveSpeed * 1.4f; vertical = Mathf.Max(vertical, 2f); }   // Flying kick.
            else horizontal += facingDir * (finisher ? 3.5f : 2f);   // Step into it.
            Sfx.Play(SfxType.Swing, 0.3f, finisher ? 0.8f : 1.1f);
            StartCoroutine(Strike(finisher ? attackReach * 1.25f : attackReach, finisher ? attackRadius * 1.2f : attackRadius, finisher ? 2 : 1, 0.12f, finisher));
        }

        private IEnumerator Strike(float reach, float radius, int damage, float seconds, bool big)
        {
            hitThisSwing.Clear();
            yield return new WaitForSeconds(0.05f);   // The fist arrives.
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Vector3 center = transform.position + Vector3.up * 0.9f + facingDir * reach;
                HitAround(center, radius, damage, big);
                yield return null;
            }
        }

        /// <summary>Hits every IHittable around 'center' (once per swing). Returns how many it hit.</summary>
        private int HitAround(Vector3 center, float radius, int damage, bool big)
        {
            int count = 0;
            int n = Physics.OverlapSphereNonAlloc(center, radius, hits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].transform.IsChildOf(transform)) continue;
                var target = hits[i].GetComponentInParent<IHittable>();
                if (target == null || hitThisSwing.Contains(target)) continue;
                hitThisSwing.Add(target);
                if (target is IStrikeable s) s.Strike(transform.position, damage);
                else target.Hit(transform.position);
                count++;
                Vector3 at = hits[i].ClosestPoint(center);
                Fx3D.Burst(at, big ? new Color(2.8f, 2.6f, 2f) : RigKit.RimBright, big ? 0.9f : 0.55f, 0.14f);
                Sfx.Play(SfxType.Hit, 0.4f, big ? 0.8f : 1f);
            }
            return count;
        }

        private void KiBlast()
        {
            nextKi = Time.time + kiCooldown;
            nextAttack = Time.time + 0.18f;
            Rig?.Ki(false);
            Sfx.Play(SfxType.Spit, 0.4f, 1.4f);
            Vector3 aim = facingDir;
            // Aim slightly toward the nearest target in front (auto-aim like a 3D action game).
            Vector3 from = transform.position + Vector3.up * 1.0f + facingDir * 0.6f;
            int n = Physics.OverlapSphereNonAlloc(transform.position + facingDir * 7f, 7f, hits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float best = 0.92f;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].GetComponentInParent<IHittable>() == null || hits[i].transform.IsChildOf(transform)) continue;
                Vector3 to = hits[i].bounds.center - from;
                float dot = Vector3.Dot(to.normalized, facingDir);
                if (dot > best) { best = dot; aim = to.normalized; }
            }
            KiBolt3D.Fire(from, aim * kiSpeed, transform);
        }

        private void Heavy()
        {
            nextHeavy = Time.time + heavyCooldown;
            nextAttack = Time.time + 0.4f;
            if (!Grounded)
            {
                // Ground slam: hang for a beat, then drive straight down.
                StartCoroutine(SlamStart());
                return;
            }
            StartCoroutine(Haymaker());
        }

        private IEnumerator Haymaker()
        {
            Rig?.HeavyCrouch();
            squash = new Vector2(1.15f, 0.85f);
            yield return new WaitForSeconds(0.16f);
            Rig?.HeavyStrike();
            hitThisSwing.Clear();
            Vector3 c = transform.position + Vector3.up * 0.7f;
            HitAround(c + facingDir * 1.0f, heavyRadius * 0.7f, 2, true);
            HitAround(c, heavyRadius, 1, true);
            Fx3D.Ring(transform.position + Vector3.up * 0.1f, RigKit.RimBright, heavyRadius, 0.3f);
            Fx3D.Burst(c + facingDir * 1.1f, new Color(2.8f, 2.6f, 2f), 1.2f, 0.18f);
            Sfx.Play(SfxType.Break, 0.45f, 1.2f);
            CameraKick(0.12f);
        }

        private IEnumerator SlamStart()
        {
            Rig?.Overhead(0.12f);
            float hang = 0.12f;
            for (float t = 0f; t < hang; t += Time.deltaTime) { vertical = 0f; horizontal *= 0.8f; yield return null; }
            slamming = true;
            Rig?.Dive(0.5f);
            Sfx.Play(SfxType.Dash, 0.5f, 0.7f);
        }

        private void SlamLand()
        {
            slamming = false;
            hitThisSwing.Clear();
            HitAround(transform.position + Vector3.up * 0.6f, heavyRadius * 1.15f, 3, true);
            Fx3D.Ring(transform.position + Vector3.up * 0.08f, new Color(2.8f, 2.4f, 1.6f), heavyRadius * 1.3f, 0.35f);
            Fx3D.Ring(transform.position + Vector3.up * 0.1f, RigKit.RimBright, heavyRadius * 0.8f, 0.25f);
            Fx3D.Burst(transform.position + Vector3.up * 0.3f, new Color(2.8f, 2.6f, 2f), 1.6f, 0.2f);
            squash = new Vector2(1.4f, 0.65f);
            Rig?.HeavyStrike();
            Sfx.Play(SfxType.Break, 0.6f, 0.8f);
            CameraKick(0.25f);
        }

        private void CameraKick(float amount)
        {
            var cam = cameraTransform != null ? cameraTransform.GetComponent<OrbitCamera>() : null;
            if (cam != null) cam.SendMessage("Kick", amount, SendMessageOptions.DontRequireReceiver);
        }

        /// <summary>Something hit the hero (a planet critter): knocked back and dazed for a moment.</summary>
        public void Knock(Vector3 from, float force)
        {
            if (respawning || Time.time < stunUntil) return;
            Vector3 away = transform.position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.001f ? away.normalized : -facingDir;
            horizontal = away * force;
            vertical = force * 0.45f;
            dashing = false;
            slamming = false;
            stunUntil = Time.time + 0.35f;
            squash = new Vector2(0.8f, 1.2f);
            Rig?.Stagger();
            Avatar?.Hurt();
            Sfx.Play(SfxType.Hurt, 0.4f);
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
            slamming = false;
            if (message != null && message.Contains("Splash")) Sfx.Play(SfxType.Splash, 0.6f);
            else Sfx.Play(SfxType.Hurt, 0.5f);
            Rig?.Stagger();
            Avatar?.Hurt();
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
            slamming = false;
            facingDir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var cam = cameraTransform != null ? cameraTransform.GetComponent<OrbitCamera>() : null;
            if (cam != null) cam.SnapBehind(yaw);
        }

        /// <summary>Launches the hero upward (a bounce pad / geyser). Keeps sideways speed.</summary>
        public void Launch(float upSpeed, Vector3 push = default)
        {
            vertical = upSpeed;
            jumpCut = true;   // Holding Space doesn't change a launch.
            coyoteTimer = 0f;
            slamming = false;
            airDashUsed = false;
            if (push != default) horizontal = push;
            squash = new Vector2(0.75f, 1.3f);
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
            // The rig animates its own run; the old model bobs.
            float bob = Rig == null && Avatar == null && Grounded && speed > 0.5f && !dashing ? Mathf.Abs(Mathf.Sin(walkCycle)) * 0.08f : 0f;
            visual.localPosition = Vector3.up * bob;

            squash = Vector2.Lerp(squash, Vector2.one, 12f * dt);
            visual.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z * squash.x);
        }
    }

    /// <summary>Something the 3D hero can damage with more than a tap (planet critters): heavier hits do more.</summary>
    public interface IStrikeable
    {
        void Strike(Vector3 from, int damage);
    }
}

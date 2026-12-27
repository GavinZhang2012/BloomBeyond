using System.Collections;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Mobs
{
    /// <summary>
    /// Base class for the small regular enemies in the 2D rooms (Spit-Frog, Moss Slime, later the
    /// Cinder Crab, Ember Imp, Chime Sprite and Mini-Crow). It handles what they all share:
    ///   - simple movement: its own gravity, landing on floors and lily pads, bumping into walls
    ///   - getting hit: white flash (HitFlash component), knockback and a little hop
    ///   - Stun(): dizzy stars, stops thinking (L heavy, Star-Bloom Burst, a reflected shot)
    ///   - dying: shrinks away and switches off
    /// A subclass only writes Think(), called every frame while it's awake, alive and not stunned.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Rigidbody2D))]
    public abstract class Mob : MonoBehaviour, IStunnable
    {
        [Header("Parts")]
        [SerializeField] protected Transform visual;
        [SerializeField] protected Hitbox contactHitbox;
        [SerializeField] protected Collider2D hurtCollider;
        [SerializeField] protected GameObject dizzyStars;

        [Header("Body")]
        [SerializeField] protected float gravity = 30f;
        [SerializeField] protected float knockbackTaken = 0.8f;
        [SerializeField] protected float halfWidth = 0.45f;
        [Tooltip("Only starts acting when the player is this close (so a room doesn't attack all at once).")]
        [SerializeField] protected float wakeRange = 13f;

        /// <summary>While true every mob stands still and can't hurt you (story dialogue in the middle of a fight).</summary>
        public static bool HoldAll { get; set; }

        public Health Health { get; private set; }
        public bool Stunned => Time.time < stunnedUntil;
        public bool Grounded { get; private set; }
        /// <summary>Read by the character rigs (walk cycle, facing).</summary>
        public int Facing => facing;
        public Vector2 Velocity => velocity;

        protected Transform player;
        protected Vector2 velocity;
        protected int facing = -1;
        protected Vector2 squash = Vector2.one;

        private Rigidbody2D rb;
        private float stunnedUntil;
        private float yaw = 240f;
        private Vector3 visualBaseScale = Vector3.one;
        private Vector3 spawnPoint;

        protected virtual void Awake()
        {
            Health = GetComponent<Health>();
            rb = GetComponent<Rigidbody2D>();
            spawnPoint = transform.position;
            rb.bodyType = RigidbodyType2D.Kinematic;   // We move it ourselves.
            if (visual != null) visualBaseScale = visual.localScale;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
        }

        protected virtual void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            if (contactHitbox != null) contactHitbox.Activate();
        }

        protected virtual void Update()
        {
            UpdateVisual();
            if (Health.IsDead) return;

            bool stunned = Stunned;
            if (dizzyStars != null && dizzyStars.activeSelf != stunned) dizzyStars.SetActive(stunned);
            bool touchHurts = !stunned && !HoldAll && ContactHurts;
            if (contactHitbox != null && contactHitbox.Active != touchHurts)
            {
                if (touchHurts) contactHitbox.Activate();
                else contactHitbox.Deactivate();
            }
            if (stunned || HoldAll || player == null) return;
            if (Mathf.Abs(player.position.x - transform.position.x) > wakeRange) return;
            Think();
        }

        /// <summary>False while touching it shouldn't hurt (a cutscene froze it, it's running away).</summary>
        protected virtual bool ContactHurts => true;

        /// <summary>The mob's brain, called every frame while it's active.</summary>
        protected abstract void Think();

        // ---------------- Movement ----------------

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 pos = rb.position;
            velocity.y = Mathf.Max(velocity.y - gravity * dt, -20f);
            if (HoldAll) velocity.x = 0f;
            Vector2 next = pos + velocity * dt;

            // Walls: stop (and let the subclass turn around).
            if (Mathf.Abs(velocity.x) > 0.01f)
            {
                float dir = Mathf.Sign(velocity.x);
                RaycastHit2D wall = Physics2D.Raycast(pos + Vector2.up * 0.5f, Vector2.right * dir, halfWidth + Mathf.Abs(velocity.x * dt), Layers.SolidMask);
                if (wall.collider != null)
                {
                    next.x = pos.x;
                    velocity.x = 0f;
                    OnHitWall();
                }
            }

            // Floors and lily pads: land when falling onto them.
            Grounded = false;
            if (velocity.y <= 0f)
            {
                float fall = -velocity.y * dt;
                RaycastHit2D floor = Physics2D.Raycast(pos + Vector2.up * 0.1f, Vector2.down, 0.15f + fall, Layers.WalkableMask);
                if (floor.collider != null && floor.point.y <= pos.y + 0.05f)
                {
                    if (velocity.y < -4f) squash = new Vector2(1.25f, 0.8f);
                    next.y = floor.point.y;
                    velocity.y = 0f;
                    Grounded = true;
                    velocity.x = HoldAll ? 0f : Mathf.MoveTowards(velocity.x, DesiredGroundSpeed(), 40f * dt);   // Friction toward what it wants.
                }
            }
            rb.MovePosition(next);
        }

        /// <summary>The horizontal speed the mob wants while standing on the ground.</summary>
        protected virtual float DesiredGroundSpeed() => 0f;

        protected virtual void OnHitWall() { }

        protected void Jump(float vx, float vy)
        {
            velocity = new Vector2(vx, vy);
            squash = new Vector2(0.8f, 1.2f);
        }

        protected void FacePlayer()
        {
            if (player != null) facing = player.position.x >= transform.position.x ? 1 : -1;
        }

        protected float DistanceToPlayer => player != null ? Vector2.Distance(player.position, transform.position) : 999f;

        /// <summary>Back where it was built, full health, switched off (a retry).</summary>
        public virtual void ResetMob()
        {
            StopAllCoroutines();
            transform.position = spawnPoint;
            rb.position = spawnPoint;
            velocity = Vector2.zero;
            stunnedUntil = 0f;
            Health.ResetHealth();
            if (visual != null) visual.localScale = visualBaseScale;
            if (hurtCollider != null) hurtCollider.enabled = true;
            gameObject.SetActive(false);
        }

        // ---------------- Getting hit ----------------

        public void Stun(float seconds)
        {
            if (Health.IsDead) return;
            stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);
            OnStunned();
        }

        protected virtual void OnStunned() { }

        // ---------------- Poise (champions can't be juggled forever) ----------------

        /// <summary>
        /// Hits in a row (within PoiseWindow) that it takes before it shrugs them off: 0 = never (ordinary foes).
        /// Gauntlet champions get some, so mashing J can't keep them knocked about and dodging: at that many hits they
        /// brace (no knockback for a moment) and strike straight back (subclasses read Countering).
        /// </summary>
        public int Poise { get; set; }
        /// <summary>Braced after a poise break: knockback doesn't move it, and it attacks at once.</summary>
        public bool Countering => Time.time < counterUntil;
        public const float PoiseWindow = 2.5f, CounterTime = 1.4f;
        private float counterUntil, poiseWindowStart = -10f;
        private int poiseHits;

        /// <summary>Counts a hit toward the poise break; true while braced (the hit doesn't knock it back).</summary>
        private bool PoiseHit()
        {
            if (Poise <= 0 || Health.IsDead) return false;
            if (Countering) return true;
            if (Time.time - poiseWindowStart > PoiseWindow) { poiseWindowStart = Time.time; poiseHits = 0; }
            if (++poiseHits < Poise) return false;
            poiseHits = 0;
            counterUntil = Time.time + CounterTime;
            Sfx.Play(SfxType.Clank, 0.55f, 0.8f);   // A "you've had your turn" clang.
            OnCounter();
            return true;
        }

        /// <summary>A poise break just happened (a subclass can flash its tell or shout).</summary>
        protected virtual void OnCounter() { }

        private void OnDamaged(DamageInfo info)
        {
            Sfx.Play(SfxType.Hit, 0.35f);
            if (PoiseHit())
            {
                squash = new Vector2(1.08f, 0.94f);   // Braced: a flinch, but no knockback or hop.
                if (info.Reflected) Stun(2f);
                return;
            }
            float push = info.Knockback * knockbackTaken;
            velocity = new Vector2(info.Direction.x * push, Grounded || velocity.y < 3f ? 4f : velocity.y);
            squash = new Vector2(1.25f, 0.8f);
            if (info.Reflected) Stun(2f);   // Its own shot came back at it: dizzy!
        }

        private void OnDied()
        {
            StopAllCoroutines();
            if (contactHitbox != null) contactHitbox.Deactivate();
            if (hurtCollider != null) hurtCollider.enabled = false;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Sfx.Play(SfxType.Break, 0.45f);
            if (VanishOnDeath) StartCoroutine(Vanish());
        }

        /// <summary>False for things that come back (the training dummy).</summary>
        protected virtual bool VanishOnDeath => true;

        private IEnumerator Vanish()
        {
            yield return new WaitForSeconds(0.15f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                if (visual != null) visual.localScale = visualBaseScale * (1f - t / 0.35f);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        // ---------------- Looks ----------------

        private void UpdateVisual()
        {
            if (visual == null || Health.IsDead) return;
            float dt = Time.deltaTime;
            yaw = Mathf.MoveTowards(yaw, facing > 0 ? 120f : 240f, 900f * dt);   // Models face +Z: turn to the side, a bit toward the camera.
            visual.localRotation = Quaternion.Euler(0f, yaw, 0f);
            squash = Vector2.Lerp(squash, Vector2.one, 10f * dt);
            Vector2 extra = ExtraSquash();
            visual.localScale = new Vector3(visualBaseScale.x * squash.x * extra.x, visualBaseScale.y * squash.y * extra.y, visualBaseScale.z * squash.x * extra.x);
        }

        /// <summary>Extra stretch a subclass wants this frame (e.g. swelling before a spit).</summary>
        protected virtual Vector2 ExtraSquash() => Vector2.one;
    }
}

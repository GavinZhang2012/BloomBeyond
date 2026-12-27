using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Mobs
{
    /// <summary>
    /// A PERSON who fights you with a weapon: bandit thugs, crow cadets, hollow knights.
    ///   walk up -> raise the weapon (it glows: the warning) -> lunge and SLASH -> lower the guard for a moment (hit them!)
    /// Options:
    ///   shield:   holds a shield up while walking, so J and K clank off. The shield drops while they swing and
    ///             recover, and an L (Vanish Strike) smashes it for good.
    ///   dodger:   hops back out of the way after taking a couple of hits.
    ///   comboHits: slashes this many times in a row (a captain swings twice).
    /// </summary>
    public class Duelist : Mob
    {
        private enum State { Walk, Windup, Slash, Recover, Hop, Frozen }

        [Header("Duelist")]
        [SerializeField] private float walkSpeed = 2.6f;
        [SerializeField] private float attackRange = 2.2f;
        [SerializeField] private float windupTime = 0.5f;
        [SerializeField] private float slashTime = 0.22f;
        [SerializeField] private float lungeSpeed = 7f;
        [SerializeField] private float recoverTime = 0.8f;
        [SerializeField] private int comboHits = 1;
        [SerializeField] private bool shield;
        [Tooltip("With a shield: full plate armor. J and K clank off it ALL the time (even mid-swing) until an L breaks it.")]
        [SerializeField] private bool heavyArmor;
        [SerializeField] private bool dodger;
        [Tooltip("The weapon's hitbox (switched on only during a slash).")]
        [SerializeField] private Hitbox weaponHitbox;
        [Tooltip("Glows while winding up.")]
        [SerializeField] private Transform tell;
        [Tooltip("The arm/weapon that swings.")]
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private GameObject shieldVisual;
        [SerializeField] private Hurtbox hurtbox;

        public bool ShieldUp => shield && !shieldBroken && (state == State.Walk || state == State.Hop);
        public bool ShieldBroken => shieldBroken;
        /// <summary>Walk / Windup / Slash / Recover / Hop / Frozen (read by the character rig).</summary>
        public string StateName => state.ToString();
        [Tooltip("Swap the placeholder person for the code-built character rig (FolkRig).")]
        [SerializeField] private bool characterRig = true;

        private State state = State.Walk;
        private float stateUntil, nextAttack;
        private int swingsLeft, hitsTaken;
        private float lastHitAt, nextDodge;
        private bool shieldBroken;

        /// <summary>A dodger can't hop away again this soon (so mashing J can't keep it hopping instead of fighting).</summary>
        private const float DodgeCooldown = 3f;

        protected override void Awake()
        {
            base.Awake();
            if (hurtbox == null) hurtbox = GetComponent<Hurtbox>();
            if (hurtbox != null && shield)
            {
                hurtbox.BreakableByHeavy = true;
                hurtbox.ArmorBroken += () =>
                {
                    shieldBroken = true;
                    if (shieldVisual != null) shieldVisual.SetActive(false);
                    Stun(1.2f);
                };
            }
            Health.Damaged += _ =>
            {
                hitsTaken = Time.time - lastHitAt < 1.5f ? hitsTaken + 1 : 1;
                lastHitAt = Time.time;
            };
            if (characterRig) Rigs.FolkAuto.ForDuelist(this, visual, tell, shieldVisual);
        }

        private void OnEnable()
        {
            state = State.Walk;
            nextAttack = Time.time + 0.6f + Random.value * 0.6f;
            SetTell(0f);
            if (weaponHitbox != null) weaponHitbox.Deactivate();
        }

        protected override void Update()
        {
            base.Update();
            if (hurtbox != null && shield && !shieldBroken) hurtbox.Armored = heavyArmor || ShieldUp;
            // Weapon swing animation.
            if (weaponPivot != null)
            {
                float angle = state == State.Windup ? -70f : state == State.Slash ? 80f : state == State.Recover ? 50f : 0f;
                weaponPivot.localRotation = Quaternion.Slerp(weaponPivot.localRotation, Quaternion.Euler(angle, 0f, 0f), 18f * Time.deltaTime);
            }
        }

        protected override void Think()
        {
            float dx = player.position.x - transform.position.x;
            switch (state)
            {
                case State.Walk:
                    FacePlayer();
                    // Braced after a poise break: swing straight back (a quick wind-up), no dodging.
                    if (Countering && Grounded && Mathf.Abs(dx) <= attackRange + 1f)
                    {
                        swingsLeft = Mathf.Max(1, comboHits);
                        Enter(State.Windup, windupTime * 0.55f);
                        break;
                    }
                    if (dodger && hitsTaken >= 2 && Grounded && Time.time >= nextDodge)
                    {
                        hitsTaken = 0;
                        nextDodge = Time.time + DodgeCooldown;
                        Jump(-facing * 6f, 8f);
                        Enter(State.Hop, 0.5f);
                        break;
                    }
                    if (Grounded && Time.time >= nextAttack && Mathf.Abs(dx) <= attackRange && Mathf.Abs(player.position.y - transform.position.y) < 2.5f)
                    {
                        swingsLeft = Mathf.Max(1, comboHits);
                        Enter(State.Windup, windupTime);
                    }
                    break;
                case State.Windup:
                    FacePlayer();
                    SetTell(1f - (stateUntil - Time.time) / Mathf.Max(0.01f, windupTime));
                    if (Time.time >= stateUntil) StartSlash();
                    break;
                case State.Slash:
                    if (Time.time >= stateUntil)
                    {
                        if (weaponHitbox != null) weaponHitbox.Deactivate();
                        swingsLeft--;
                        if (swingsLeft > 0) { FacePlayer(); Enter(State.Windup, windupTime * 0.45f); }
                        else Enter(State.Recover, recoverTime);
                    }
                    break;
                case State.Recover:
                    if (Time.time >= stateUntil)
                    {
                        nextAttack = Time.time + 0.5f + Random.value * 0.5f;
                        Enter(State.Walk, 0f);
                    }
                    break;
                case State.Hop:
                    if (Time.time >= stateUntil && Grounded) { nextAttack = Time.time; Enter(State.Walk, 0f); }   // Lands ready to strike back.
                    break;
            }
        }

        private void StartSlash()
        {
            SetTell(0f);
            Sfx.Play(SfxType.Swing, 0.45f, 0.8f);
            velocity.x = facing * lungeSpeed;
            if (weaponHitbox != null)
            {
                weaponHitbox.transform.localPosition = new Vector3(facing * 0.9f, weaponHitbox.transform.localPosition.y, 0f);
                weaponHitbox.ResetHits();
                weaponHitbox.Activate();
            }
            Enter(State.Slash, slashTime);
        }

        private void Enter(State s, float seconds)
        {
            if (s == State.Windup && state != State.Windup && state != State.Slash) Sfx.Play(SfxType.Tell, 0.4f);   // The audio tell: an attack is coming.
            state = s;
            stateUntil = Time.time + seconds;
        }

        protected override float DesiredGroundSpeed()
        {
            if (Health.IsDead || Stunned) return 0f;
            switch (state)
            {
                case State.Walk:
                    if (player == null) return 0f;
                    float d = Mathf.Abs(player.position.x - transform.position.x);
                    return d < attackRange * 0.7f ? 0f : facing * walkSpeed;
                case State.Slash: return facing * lungeSpeed;
                default: return 0f;
            }
        }

        protected override void OnStunned()
        {
            if (state == State.Frozen) return;
            SetTell(0f);
            if (weaponHitbox != null) weaponHitbox.Deactivate();
            Enter(State.Walk, 0f);
            nextAttack = Time.time + 0.9f;
        }

        /// <summary>Stops dead (a cutscene takes over).</summary>
        public void Freeze()
        {
            SetTell(0f);
            velocity.x = 0f;
            if (weaponHitbox != null) weaponHitbox.Deactivate();
            state = State.Frozen;
        }

        public void Resume()
        {
            state = State.Walk;
            nextAttack = Time.time + 0.5f;
        }

        protected override bool ContactHurts => false;   // People hurt you with their weapons, not by bumping.

        private void SetTell(float k)
        {
            if (tell == null) return;
            tell.gameObject.SetActive(k > 0.01f);
            tell.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.8f, Mathf.Clamp01(k));
        }

        protected override Vector2 ExtraSquash()
        {
            switch (state)
            {
                case State.Windup: return new Vector2(0.92f, 1.08f);
                case State.Slash: return new Vector2(1.12f, 0.92f);
                case State.Recover:
                    float k = Mathf.Sin(Time.time * 8f) * 0.04f;
                    return new Vector2(1f + k, 1f - k);
                default: return Vector2.one;
            }
        }
    }
}

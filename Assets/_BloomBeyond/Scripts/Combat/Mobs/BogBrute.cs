using System.Collections;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Mobs
{
    /// <summary>
    /// MUDJAW, the Marsh-Toad Bandit's enforcer (Glimmermarsh cold open). A hulking mud brute:
    ///   walk toward the player -> crouch with a RED glow (the warning) -> charge straight ahead ->
    ///   stop and pant for a moment (the opening to hit him). Crashing into a wall makes him pant longer.
    ///
    /// The cold open uses an UNBEATABLE copy (the player has no attacks yet anyway): it gets Enraged
    /// (faster) after a few seconds and finally Pounce()s, a homing belly-flop that ends the fight.
    /// The rematch after Corvus's training is a normal, beatable copy.
    /// </summary>
    public class BogBrute : Mob
    {
        private enum State { Walk, Windup, Charge, Recover, Pounce, Flee, Frozen }

        [Header("Bog Brute")]
        [SerializeField] private bool unbeatable;
        [SerializeField] private float walkSpeed = 2.2f;
        [SerializeField] private float chargeRange = 7f;
        [SerializeField] private float chargeSpeed = 11f;
        [SerializeField] private float windupTime = 0.6f;
        [SerializeField] private float chargeTime = 0.6f;
        [SerializeField] private float recoverTime = 1.1f;
        [Tooltip("Red glow that swells while he winds up a charge.")]
        [SerializeField] private Transform tell;

        /// <summary>Faster wind-ups, faster charges, shorter rests.</summary>
        public bool Enraged { get; set; }
        public bool Unbeatable => unbeatable;
        public bool Charging => state == State.Charge;
        public bool Pouncing => state == State.Pounce;

        private State state = State.Walk;
        private float stateUntil, nextCharge;
        private Vector3 home;

        /// <summary>Walk / Windup / Charge / Recover / Pounce / Flee / Frozen (read by the character rig).</summary>
        public string StateName => state.ToString();
        [Tooltip("Swap the placeholder body for the code-built character rig (FolkRig).")]
        [SerializeField] private bool characterRig = true;

        protected override void Awake()
        {
            base.Awake();
            home = transform.position;
            if (characterRig) Rigs.FolkAuto.ForBrute(this, visual, tell);
        }

        protected override void Start()
        {
            base.Start();
            if (unbeatable) Health.Invincible = true;
            SetTell(0f);
        }

        private void OnEnable()
        {
            state = State.Walk;
            nextCharge = Time.time + 0.8f;
            SetTell(0f);
        }

        /// <summary>Back to where he was built, full health, switched off (a retry).</summary>
        public void ResetBrute()
        {
            StopAllCoroutines();
            Enraged = false;
            transform.position = home;
            var rb = GetComponent<Rigidbody2D>();
            rb.position = home;
            velocity = Vector2.zero;
            Health.ResetHealth();
            gameObject.SetActive(false);
        }

        protected override void Think()
        {
            float dx = player.position.x - transform.position.x;
            switch (state)
            {
                case State.Walk:
                    FacePlayer();
                    if (Countering && Grounded && Mathf.Abs(player.position.y - transform.position.y) < 3f)
                        Enter(State.Windup, windupTime * 0.5f);   // Braced after a poise break: charge straight back.
                    else if (Grounded && Time.time >= nextCharge && Mathf.Abs(dx) <= chargeRange && Mathf.Abs(player.position.y - transform.position.y) < 3f)
                        Enter(State.Windup, Enraged ? windupTime * 0.6f : windupTime);
                    break;
                case State.Windup:
                    FacePlayer();
                    SetTell(1f - (stateUntil - Time.time) / windupTime);
                    if (Time.time >= stateUntil)
                    {
                        SetTell(0f);
                        Sfx.Play(SfxType.Dash, 0.5f, 0.7f);
                        Enter(State.Charge, chargeTime);
                    }
                    break;
                case State.Charge:
                    if (Time.time >= stateUntil) Enter(State.Recover, Enraged ? recoverTime * 0.5f : recoverTime);
                    break;
                case State.Recover:
                    if (Time.time >= stateUntil)
                    {
                        nextCharge = Time.time + (Enraged ? 0.2f : 0.6f);
                        Enter(State.Walk, 0f);
                    }
                    break;
            }
        }

        private void Enter(State s, float seconds)
        {
            if (s == State.Windup && state != State.Windup) Sfx.Play(SfxType.Tell, 0.45f, 0.8f);   // The audio tell (lower: a big brute).
            state = s;
            stateUntil = Time.time + seconds;
        }

        protected override float DesiredGroundSpeed()
        {
            if (Health.IsDead || Stunned) return 0f;
            switch (state)
            {
                case State.Walk:
                    if (player == null || Mathf.Abs(player.position.x - transform.position.x) < 1.3f) return 0f;
                    return facing * walkSpeed * (Enraged ? 1.5f : 1f);
                case State.Charge: return facing * chargeSpeed * (Enraged ? 1.25f : 1f);
                case State.Flee: return facing * 8f;
                default: return 0f;
            }
        }

        protected override void OnHitWall()
        {
            if (state != State.Charge) return;
            ArenaCamera.Shake(0.25f, 0.2f);
            Sfx.Play(SfxType.Break, 0.4f, 0.6f);
            Enter(State.Recover, recoverTime * 1.6f);   // Bonked his head: a longer opening.
        }

        protected override void OnStunned()
        {
            if (state == State.Pounce || state == State.Flee || state == State.Frozen) return;
            SetTell(0f);
            Enter(State.Walk, 0f);
            nextCharge = Time.time + 1f;
        }

        // ---------------- Scripted moves (the cold open) ----------------

        /// <summary>A big homing belly-flop onto the player. Lands for all their remaining hearts.</summary>
        public void Pounce()
        {
            if (state == State.Pounce || Health.IsDead) return;
            StopAllCoroutines();
            StartCoroutine(PounceRoutine());
        }

        private IEnumerator PounceRoutine()
        {
            state = State.Pounce;
            SetTell(0f);
            FacePlayer();
            squash = new Vector2(1.3f, 0.7f);
            yield return new WaitForSeconds(0.35f);
            Jump(0f, 15f);
            Sfx.Play(SfxType.Roar, 0.6f, 0.8f);
            yield return new WaitForFixedUpdate();   // Let the physics step see him leave the ground.
            yield return new WaitForFixedUpdate();
            for (float t = 0f; !Grounded && t < 3f; t += Time.fixedDeltaTime)
            {
                if (player != null)   // Steer toward the player while in the air.
                {
                    FacePlayer();
                    velocity.x = Mathf.Clamp((player.position.x - transform.position.x) * 4f, -14f, 14f);
                }
                yield return new WaitForFixedUpdate();
            }
            ArenaCamera.Shake(0.5f, 0.35f);
            Sfx.Play(SfxType.Break, 0.7f, 0.5f);
            squash = new Vector2(1.5f, 0.6f);
            if (player != null && Mathf.Abs(player.position.x - transform.position.x) < 2.6f)
            {
                var h = player.GetComponent<Health>();
                if (h != null && !h.IsDead) h.ForceDamage(h.Current, Team.Enemy);
            }
            yield return new WaitForSeconds(0.6f);
            Enter(State.Walk, 0f);
            nextCharge = Time.time + 0.3f;
        }

        /// <summary>Stops dead (a cutscene takes over).</summary>
        public void Freeze()
        {
            StopAllCoroutines();
            SetTell(0f);
            velocity.x = 0f;
            state = State.Frozen;
        }

        /// <summary>Moves him instantly (cutscene staging), facing the given way.</summary>
        public void Warp(Vector3 position, int face)
        {
            var rb = GetComponent<Rigidbody2D>();
            rb.position = position;
            transform.position = position;
            velocity = Vector2.zero;
            facing = face;
        }

        /// <summary>Back to fighting after Freeze().</summary>
        public void Resume()
        {
            state = State.Walk;
            nextCharge = Time.time + 0.5f;
        }

        /// <summary>Turns tail and runs off in direction dir (Corvus scared him).</summary>
        public void RunAway(int dir)
        {
            StopAllCoroutines();
            SetTell(0f);
            facing = dir;
            state = State.Flee;
            Jump(dir * 6f, 7f);
        }

        /// <summary>Shows the red charge warning by hand (0 = off, 1 = about to charge), for cutscenes.</summary>
        public void Tell(float k) => SetTell(k);

        protected override bool ContactHurts => state != State.Frozen && state != State.Flee;

        // ---------------- Looks ----------------

        private void SetTell(float k)
        {
            if (tell == null) return;
            tell.gameObject.SetActive(k > 0.01f);
            tell.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.3f, Mathf.Clamp01(k));
        }

        protected override Vector2 ExtraSquash()
        {
            switch (state)
            {
                case State.Windup: return new Vector2(1.15f, 0.82f);   // Crouch before the charge.
                case State.Recover:
                    float k = Mathf.Sin(Time.time * 9f) * 0.06f;      // Panting.
                    return new Vector2(1f + k, 1f - k);
                case State.Charge: return new Vector2(1.1f, 0.92f);
                default: return Vector2.one;
            }
        }
    }
}

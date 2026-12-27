using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Mobs
{
    /// <summary>
    /// A HEALER (chapter 2): hangs back from you, and every few seconds raises its staff (a green glow, the warning)
    /// and pulses: every other living foe nearby gets health back. It never attacks.
    ///   - Hit it while it's channeling and the heal fizzles (and it's dizzy for a moment).
    ///   - Beat it first, or the fight drags on forever.
    /// </summary>
    public class Mender : Mob
    {
        private enum State { Keep, Channel, Rest }

        [Header("Mender")]
        [SerializeField] private float walkSpeed = 2.4f;
        [SerializeField] private float keepDistance = 7f;
        [SerializeField] private float healEvery = 4.5f;
        [SerializeField] private float channelTime = 1.1f;
        [SerializeField] private int healAmount = 3;
        [SerializeField] private float healRadius = 10f;
        [Tooltip("Glows and grows while channeling.")]
        [SerializeField] private Transform tell;
        [Tooltip("The green ring that flashes out when the heal lands.")]
        [SerializeField] private Transform pulse;

        private State state = State.Keep;
        private float stateUntil, nextHeal, pulseT = 1f;
        private bool interrupted;

        public bool Channeling => state == State.Channel;

        protected override void Awake()
        {
            base.Awake();
            Health.Damaged += _ => { if (state == State.Channel) interrupted = true; };
            SetTell(0f);
            if (pulse != null) pulse.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            state = State.Keep;
            nextHeal = Time.time + 2f + Random.value;
            interrupted = false;
            SetTell(0f);
        }

        protected override void Update()
        {
            base.Update();
            if (pulse != null && pulseT < 1f)
            {
                pulseT += Time.deltaTime / 0.45f;
                pulse.localScale = Vector3.one * Mathf.Lerp(0.5f, healRadius * 2f, pulseT);
                if (pulseT >= 1f) pulse.gameObject.SetActive(false);
            }
        }

        protected override void Think()
        {
            switch (state)
            {
                case State.Keep:
                    FacePlayer();
                    if (Time.time >= nextHeal && Grounded && AnyoneHurt())
                    {
                        interrupted = false;
                        state = State.Channel;
                        stateUntil = Time.time + channelTime;
                        Sfx.Play(SfxType.Chime, 0.4f, 0.8f);
                    }
                    break;
                case State.Channel:
                    FacePlayer();
                    SetTell(1f - (stateUntil - Time.time) / channelTime);
                    if (interrupted)
                    {
                        SetTell(0f);
                        Stun(1.2f);
                        Sfx.Play(SfxType.Error, 0.35f, 1.2f);
                        state = State.Rest;
                        stateUntil = Time.time + 0.8f;
                        nextHeal = Time.time + healEvery;
                    }
                    else if (Time.time >= stateUntil)
                    {
                        SetTell(0f);
                        HealAll();
                        state = State.Rest;
                        stateUntil = Time.time + 0.6f;
                        nextHeal = Time.time + healEvery;
                    }
                    break;
                case State.Rest:
                    if (Time.time >= stateUntil) state = State.Keep;
                    break;
            }
        }

        private bool AnyoneHurt()
        {
            foreach (Mob m in FindObjectsByType<Mob>(FindObjectsSortMode.None))
                if (m != this && m.isActiveAndEnabled && !m.Health.IsDead && m.Health.Current < m.Health.Max &&
                    Vector2.Distance(m.transform.position, transform.position) <= healRadius) return true;
            return false;
        }

        private void HealAll()
        {
            int healed = 0;
            foreach (Mob m in FindObjectsByType<Mob>(FindObjectsSortMode.None))
            {
                if (m == this || !m.isActiveAndEnabled || m.Health.IsDead) continue;
                if (Vector2.Distance(m.transform.position, transform.position) > healRadius) continue;
                if (m.Health.Current >= m.Health.Max) continue;
                m.Health.Heal(healAmount);
                healed++;
            }
            Sfx.Play(SfxType.Pickup, 0.45f, 0.7f);
            if (pulse != null) { pulse.gameObject.SetActive(true); pulseT = 0f; }
            if (healed > 0) UI.Hud.Toast("The healer mended its friends! Stop it mid-spell!", UI.Hud.Mint);
        }

        protected override float DesiredGroundSpeed()
        {
            if (Health.IsDead || Stunned || state != State.Keep || player == null) return 0f;
            float dx = transform.position.x - player.position.x;
            float d = Mathf.Abs(dx);
            if (d < keepDistance - 0.5f) return Mathf.Sign(dx == 0f ? 1f : dx) * walkSpeed;    // Back off.
            if (d > keepDistance + 2.5f) return -Mathf.Sign(dx) * walkSpeed * 0.7f;            // Creep closer.
            return 0f;
        }

        protected override void OnHitWall() { }

        protected override void OnStunned() { SetTell(0f); if (state == State.Channel) { state = State.Rest; stateUntil = Time.time + 0.5f; } }

        protected override bool ContactHurts => false;

        private void SetTell(float k)
        {
            if (tell == null) return;
            tell.gameObject.SetActive(k > 0.01f);
            tell.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.9f, Mathf.Clamp01(k));
        }

        protected override Vector2 ExtraSquash() =>
            state == State.Channel ? new Vector2(0.9f, 1.12f + Mathf.Sin(Time.time * 20f) * 0.03f) : Vector2.one;
    }
}

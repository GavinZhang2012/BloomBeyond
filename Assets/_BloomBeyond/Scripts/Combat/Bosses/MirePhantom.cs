using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// SIDE-QUEST MINI-BOSS: the Mire Phantom (The Sunken Dojo, Glimmermarsh). Hard but readable.
    ///
    /// Phase 1 (100% -> 50%), a loop:
    ///   - teleports to another lily-pad spot (cyan glow first)
    ///   - spits a SLOW bubble, then a FAST one (cyan glow + swell first). Hit them back with J!
    ///   - every other cycle: a lunge across the arena along the floor (RED glow + crouch first).
    ///     Jump over it, or pogo off it with Down + J.
    /// Phase 2 (under 50%): splits into itself + 2 shadow clones on the three spots.
    ///   - the REAL one is brighter, pulses, and has a dark shadow on the ground; clones are see-through
    ///   - all three spit in turn (slow, fast, slow...), then one of them lunges
    ///   - any hit pops a clone; hits on the real one do the damage
    ///   - after the cycle (or when the real one is staggered) the clones fade and it starts over
    /// A reflected bubble that hits the REAL phantom staggers it: dizzy, and it takes 1.5x damage for a bit.
    /// </summary>
    public class MirePhantom : Boss, IStunnable
    {
        [SerializeField] private PhantomBody body;
        [Tooltip("Left, center and right lily-pad spots.")]
        [SerializeField] private Transform[] spots;
        [SerializeField] private PhantomClone[] clones;
        [SerializeField] private GameObject dizzyStars;
        [Tooltip("The real one's tell in phase 2: a bright pulsing core.")]
        [SerializeField] private Transform realCore;
        [SerializeField] private GameObject popEffect;

        [Header("Tuning")]
        [SerializeField] private float tellTime = 0.55f;
        [SerializeField] private float tellTimeAngry = 0.42f;
        [SerializeField] private float lungeTell = 0.7f;
        [SerializeField] private float restTime = 0.7f;
        [SerializeField] private float staggerTime = 2.2f;
        [SerializeField] private float staggerDamageMultiplier = 1.5f;

        /// <summary>Fired when the fight resets after the player lost.</summary>
        public event Action FightReset;
        public bool Staggered { get; private set; }

        private int spot = 1;
        private Vector3 coreBase = Vector3.one;
        private bool fighting;

        protected override void Awake()
        {
            base.Awake();
            if (realCore != null) coreBase = realCore.localScale;
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            foreach (PhantomClone c in clones) if (c != null) c.gameObject.SetActive(false);
            if (dizzyStars != null) dizzyStars.SetActive(false);
            if (spots.Length > 0) transform.position = spots[Mathf.Min(spot, spots.Length - 1)].position;
        }

        private void Start() => body.SetHurtable(false);   // Can't be hurt (or cheesed) before the fight starts.

        public override void BeginFight()
        {
            fighting = true;
            body.SetHurtable(true);
            body.SetContact(true);
            StartCoroutine(Brain());
        }

        // ================= The fight loop =================

        private IEnumerator Brain()
        {
            yield return new WaitForSeconds(0.5f);
            int cycle = 0;
            while (!Health.IsDead)
            {
                if (!Phase2) yield return PhaseOneCycle(cycle);
                else yield return PhaseTwoCycle(cycle);
                cycle++;
                yield return new WaitForSeconds(Phase2 ? restTime * 0.7f : restTime);
            }
        }

        private IEnumerator PhaseOneCycle(int cycle)
        {
            yield return body.TeleportTo(SpotPos(PickSpot()), tellTime);
            yield return body.Spit(false, tellTime);
            yield return new WaitForSeconds(0.35f);
            yield return body.Spit(true, tellTime * 0.8f);
            if (cycle % 2 == 1)
            {
                yield return new WaitForSeconds(0.4f);
                yield return Lunge(body);
            }
        }

        private IEnumerator PhaseTwoCycle(int cycle)
        {
            // Split: the real one goes to a random spot, the clones take the other two.
            int real = PickSpot();
            yield return body.TeleportTo(SpotPos(real), tellTimeAngry);
            int k = 0;
            for (int i = 0; i < spots.Length && k < clones.Length; i++)
            {
                if (i == real || clones[k] == null) continue;
                clones[k++].Appear(SpotPos(i));
            }
            Sfx.Play(SfxType.Roar, 0.4f, 1.4f);
            yield return new WaitForSeconds(0.45f);

            // Everyone spits in turn, alternating slow and fast.
            var members = new List<PhantomBody> { body };
            foreach (PhantomClone c in clones) if (c != null && c.Alive) members.Add(c.Body);
            Shuffle(members);
            bool fast = false;
            foreach (PhantomBody m in members)
            {
                if (m != body && m.Dead) continue;
                yield return m.Spit(fast, tellTimeAngry);
                fast = !fast;
                yield return new WaitForSeconds(0.3f);
            }

            // Then one of them lunges.
            var lungers = new List<PhantomBody> { body };
            foreach (PhantomClone c in clones) if (c != null && c.Alive) lungers.Add(c.Body);
            yield return Lunge(lungers[UnityEngine.Random.Range(0, lungers.Count)]);

            yield return new WaitForSeconds(0.3f);
            FadeClones();
        }

        private IEnumerator Lunge(PhantomBody who)
        {
            float left = spots[0].position.x, right = spots[spots.Length - 1].position.x;
            float to = who.transform.position.x < (left + right) / 2f ? right : left;
            yield return who.Lunge(to, lungeTell);
            if (who == body) spot = to == left ? 0 : spots.Length - 1;
        }

        // ================= Getting hit =================

        private void OnDamaged(DamageInfo info)
        {
            Sfx.Play(SfxType.BossHit, 0.6f);
            ArenaCamera.Shake(0.18f, 0.12f);
            if (!Phase2 && !Health.IsDead && Health.Fraction <= 0.5f)
            {
                Phase2 = true;
                Hud.Toast("The Phantom splits into shadows! Find the real one!", Hud.Coral);
                Hud.Pip("The real one glows brighter and casts a shadow!", 4f);
            }
            if (info.Reflected && !Staggered && !Health.IsDead)
            {
                StopAllCoroutines();
                body.Interrupt();
                StartCoroutine(Stagger());
            }
        }

        /// <summary>L / Star-Bloom Burst: a short flinch only (a stagger needs a reflected bubble).</summary>
        public void Stun(float seconds)
        {
            if (Health.IsDead || Staggered || body.Lunging) return;
            StopAllCoroutines();
            body.Interrupt();
            StartCoroutine(Flinch(Mathf.Min(seconds, 0.5f)));
        }

        private IEnumerator Flinch(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            body.SetContact(true);
            if (!Health.IsDead) StartCoroutine(Brain());
        }

        private IEnumerator Stagger()
        {
            Staggered = true;
            FadeClones();
            body.SetContact(false);
            Health.DamageMultiplier = staggerDamageMultiplier;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            TimeControl.HitStop(TimeControl.StopHeavy);
            Sfx.Play(SfxType.Stun, 0.6f);
            Hud.Toast("Staggered! Hit it!", Hud.Gold);

            // Drops to the floor if it was mid-air.
            Vector3 from = transform.position, to = new Vector3(from.x, SpotPos(spot).y, 0f);
            for (float t = 0f; t < 0.2f; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, to, t / 0.2f); yield return null; }

            yield return new WaitForSeconds(Phase2 ? staggerTime * 0.8f : staggerTime);
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Health.DamageMultiplier = 1f;
            Staggered = false;
            body.SetContact(true);
            StartCoroutine(Brain());
        }

        private void OnDied()
        {
            StopAllCoroutines();
            fighting = false;
            body.Interrupt();
            FadeClones();
            body.SetContact(false);
            body.SetHurtable(false);
            Health.DamageMultiplier = 1f;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            TimeControl.HitStop(0.15f);   // A longer freeze for the finishing blow.
            ArenaCamera.Shake(0.45f, 0.4f);
            Sfx.Play(SfxType.Roar, 0.6f, 0.7f);
            StartCoroutine(Dissolve());
        }

        private IEnumerator Dissolve()
        {
            yield return new WaitForSeconds(0.4f);
            if (popEffect != null)
            {
                var fx = Instantiate(popEffect, transform.position + Vector3.up, Quaternion.identity);
                fx.SetActive(true);
                Destroy(fx, 2f);
            }
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                body.SetShown(Mathf.Repeat(t * 12f, 1f) > 0.5f);   // Flickers out.
                yield return null;
            }
            body.SetShown(false);
        }

        /// <summary>The player lost: everything back to the start, ready for a retry.</summary>
        public override void ResetFight()
        {
            StopAllCoroutines();
            fighting = false;
            Staggered = false;
            Phase2 = false;
            body.Interrupt();
            foreach (PhantomClone c in clones) if (c != null) { c.Body.Dead = true; c.gameObject.SetActive(false); }
            Health.DamageMultiplier = 1f;
            Health.ResetHealth();
            if (dizzyStars != null) dizzyStars.SetActive(false);
            spot = 1;
            transform.position = SpotPos(spot);
            body.SetContact(false);
            body.SetHurtable(false);
            body.SetShown(true);
            FightReset?.Invoke();
        }

        private void FadeClones()
        {
            foreach (PhantomClone c in clones) if (c != null) c.Fade();
        }

        // ================= Helpers / looks =================

        private int PickSpot()
        {
            int s;
            do s = UnityEngine.Random.Range(0, spots.Length); while (s == spot && spots.Length > 1);
            spot = s;
            return s;
        }

        private Vector3 SpotPos(int i)
        {
            Vector3 p = spots[i].position;
            p.z = 0f;
            return p;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void Update()
        {
            if (realCore == null) return;
            // The real one's tell: a bright core that pulses harder in phase 2.
            float pulse = Phase2 && fighting ? 1f + Mathf.Sin(Time.time * 9f) * 0.25f : 1f + Mathf.Sin(Time.time * 3f) * 0.06f;
            realCore.localScale = coreBase * pulse;
        }
    }
}

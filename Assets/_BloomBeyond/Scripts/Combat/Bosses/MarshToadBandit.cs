using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// LEVEL 1 BOSS: the Marsh-Toad Bandit (he stole the frogs' lanterns!).
    ///
    /// Pattern (a loop, written as a coroutine so it reads top to bottom like a script):
    ///   1. Sometimes HOP to another lily pad: crouches first (the "telegraph"), then a big arc.
    ///   2. SPIT a glowing bubble that floats toward you: his throat swells first.
    ///   3. Short pause, repeat.
    /// Hit a bubble with your J rush and it flies back at him: he gets STUNNED (flips onto his back,
    /// dizzy stars) and takes DOUBLE damage for a few seconds.
    /// Below half health he gets angry: shorter pauses, faster hops, two bubbles at a time.
    /// New moves: TONGUE LASH (a red line shows the reach: jump it), LANTERN BOMBS (phase 2: glowing spots
    /// show where his stolen lanterns crash) and the BELLY FLOP (phase 3: a huge leap, then shockwaves both ways).
    /// Touching him hurts.
    ///
    /// Godot equivalent of the coroutines: functions using "await get_tree().create_timer(t).timeout".
    /// </summary>
    public class MarshToadBandit : Boss
    {
        [Header("Arena")]
        [SerializeField] private Transform[] lilyPads;
        [SerializeField] private int startPad = 1;
        [SerializeField] private Transform player;

        [Header("Parts")]
        [SerializeField] private Transform visual;
        [SerializeField] private Transform mouth;
        [SerializeField] private Transform throatSac;
        [SerializeField] private GameObject dizzyStars;
        [SerializeField] private Hitbox contactHitbox;
        [SerializeField] private Collider2D hurtCollider;
        [SerializeField] private Projectile bubblePrefab;

        [Header("Tuning")]
        [SerializeField] private float hopHeight = 4f;
        [SerializeField] private float hopTime = 0.8f;
        [SerializeField] private float hopTimeAngry = 0.6f;
        [SerializeField] private float crouchTime = 0.45f;
        [SerializeField] private float spitWarnTime = 0.65f;
        [SerializeField] private float spitWarnTimeAngry = 0.45f;
        [SerializeField] private float bubbleFlightTime = 1.5f;
        [SerializeField] private float restTime = 0.9f;
        [SerializeField] private float restTimeAngry = 0.5f;
        [SerializeField] private float stunTime = 3f;
        [SerializeField] private float stunTimeAngry = 2.4f;
        [SerializeField] private float padStandHeight = 0.12f;
        [SerializeField] private float bodyHeight = 1.4f;

        /// <summary>What he is doing (read by the rig): Idle, Crouch, Hop, Spit, TongueWind, Tongue, Throw, Flop.</summary>
        public string Move { get; private set; } = "Idle";
        [Tooltip("Swap the placeholder for the code-built Toad King rig.")]
        [SerializeField] private bool bossRig = true;

        private int currentPad;
        private bool stunned;
        private int facing = -1;
        private float yaw = 240f, roll, rollTarget;
        private Vector2 squash = Vector2.one;
        private Vector3 visualBaseScale = Vector3.one, sacBaseScale = Vector3.one;

        /// <summary>2.5x the old 12: a real first boss fight (the later bosses have 36-48).</summary>
        protected override int DefaultFightHealth => 28;

        protected override void Awake()
        {
            base.Awake();
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            if (visual != null) visualBaseScale = visual.localScale;
            if (throatSac != null) sacBaseScale = throatSac.localScale;
            if (dizzyStars != null) dizzyStars.SetActive(false);

            currentPad = Mathf.Clamp(startPad, 0, lilyPads.Length - 1);
            if (lilyPads.Length > 0) transform.position = PadPoint(currentPad);

            if (bossRig)
            {
                var rig = Rigs.ToadBossRig.Build(visual);
                if (rig != null)
                {
                    rig.Move = () => Move;
                    rig.Stunned = () => stunned || Health.IsDead;
                    rig.Sac = () => throatSac != null && sacBaseScale.x > 0f ? throatSac.localScale.x / sacBaseScale.x : 1f;
                    GetComponent<HitFlash>()?.Refresh();
                }
            }
        }

        public override void BeginFight()
        {
            if (contactHitbox != null) contactHitbox.Activate();
            StartCoroutine(Brain());
        }

        // ================= The fight loop =================

        private IEnumerator Brain()
        {
            yield return new WaitForSeconds(0.4f);
            int spitsSinceHop = 0;
            while (!Health.IsDead)
            {
                bool hop = spitsSinceHop >= 2 || (spitsSinceHop > 0 && Random.value < 0.5f);
                if (hop && lilyPads.Length > 1)
                {
                    yield return Hop(PickPad());
                    spitsSinceHop = 0;
                }
                yield return Spit();
                spitsSinceHop++;
                yield return new WaitForSeconds(Phase2 ? restTimeAngry : restTime);

                // His other moves: the longer the fight, the more he throws at you.
                float r = Random.value;
                if (Phase3 && r < 0.45f) yield return BellyFlop();
                else if (Phase2 && r < 0.75f) yield return LanternBombs(Phase3 ? 5 : 3);
                else if (r < 0.55f) yield return TongueLash();
                else continue;
                yield return new WaitForSeconds(Phase2 ? restTimeAngry : restTime);
            }
        }

        private int PickPad()
        {
            int pad;
            do pad = Random.Range(0, lilyPads.Length); while (pad == currentPad);
            return pad;
        }

        private IEnumerator Hop(int target)
        {
            FacePoint(lilyPads[target].position);

            // Telegraph: crouch down so the player sees it coming.
            Move = "Crouch";
            for (float t = 0f; t < crouchTime; t += Time.deltaTime)
            {
                squash = new Vector2(1.2f, 0.72f);
                yield return null;
            }

            Vector3 from = transform.position;
            Vector3 to = PadPoint(target);
            currentPad = target;
            float duration = Phase2 ? hopTimeAngry : hopTime;
            Move = "Hop";
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                // Lerp sideways + a parabola upward (4 * h * k * (1 - k) peaks at h when k = 0.5).
                transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (4f * hopHeight * k * (1f - k));
                squash = new Vector2(0.85f, 1.2f);
                yield return null;
            }
            transform.position = to;
            Move = "Idle";
            squash = new Vector2(1.35f, 0.7f);
            ArenaCamera.Shake(0.25f, 0.2f);
            Sfx.Play(SfxType.Land, 0.6f);
            yield return new WaitForSeconds(0.2f);
        }

        // ================= New moves =================

        /// <summary>TONGUE LASH: his jaw drops and a red line shows the reach, then the tongue whips out. Jump or dash over it.</summary>
        private IEnumerator TongueLash()
        {
            if (player != null) FacePoint(player.position);
            Move = "TongueWind";
            Vector3 m = mouth != null ? mouth.position : transform.position + Vector3.up;
            float reach = 4.4f;
            Vector2 center = new Vector2(m.x + facing * (reach * 0.5f + 0.3f), m.y - 0.35f);
            float warn = Phase2 ? 0.42f : 0.6f;
            BossKit.Zone(center, new Vector2(reach, 0.7f), warn, 0.32f, new Color(3f, 0.7f, 1.2f), 1, 10f, null, ZoneLook.Beam);
            Sfx.Play(SfxType.Roar, 0.35f, 1.5f);
            yield return new WaitForSeconds(warn);
            Move = "Tongue";
            squash = new Vector2(0.85f, 1.1f);
            ArenaCamera.Shake(0.2f, 0.15f);
            yield return new WaitForSeconds(0.35f);
            Move = "Idle";
        }

        /// <summary>LANTERN BOMBS: he hurls the lanterns he stole. Glowing circles show where each one crashes and bursts into flame.</summary>
        private IEnumerator LanternBombs(int count)
        {
            if (player != null) FacePoint(player.position);
            Move = "Throw";
            Hud.Toast("Stolen lanterns incoming! Watch the glowing spots.", Hud.Gold);
            float px = player != null ? player.position.x : 0f;
            float floorY = player != null ? player.position.y : 0f;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Clamp(px + (i - (count - 1) * 0.5f) * 2.6f + Random.Range(-0.4f, 0.4f), -11f, 11f);
                if (i == 0) x = px;   // The first one always aims at you.
                BossKit.Zone(new Vector2(x, floorY + 1.4f), new Vector2(1.5f, 2.8f), 0.95f + i * 0.18f, 0.4f, new Color(3f, 1.6f, 0.4f), 1, 8f);
                squash = new Vector2(0.9f, 1.12f);
                Sfx.Play(SfxType.Spit, 0.35f, 0.7f);
                yield return new WaitForSeconds(0.18f);
            }
            yield return new WaitForSeconds(0.8f);
            Move = "Idle";
        }

        /// <summary>BELLY FLOP (phase 3): a huge leap onto the pad nearest you, then shockwaves roll out both ways. Jump them!</summary>
        private IEnumerator BellyFlop()
        {
            int target = currentPad;
            if (player != null && lilyPads.Length > 0)
            {
                float best = float.MaxValue;
                for (int i = 0; i < lilyPads.Length; i++)
                {
                    float d = Mathf.Abs(lilyPads[i].position.x - player.position.x);
                    if (d < best) { best = d; target = i; }
                }
            }
            FacePoint(lilyPads[target].position);
            Move = "Crouch";
            for (float t = 0f; t < 0.55f; t += Time.deltaTime) { squash = new Vector2(1.3f, 0.65f); yield return null; }
            Vector3 from = transform.position, to = PadPoint(target);
            BossKit.Zone(new Vector2(to.x, to.y + 1f), new Vector2(3f, 2f), 0.85f, 0.2f, new Color(0.6f, 2.6f, 1.2f), 1, 12f, null, ZoneLook.Burst);
            currentPad = target;
            Move = "Flop";
            for (float t = 0f; t < 0.85f; t += Time.deltaTime)
            {
                float k = t / 0.85f;
                transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (4f * 7f * k * (1f - k));
                squash = new Vector2(0.8f, 1.25f);
                yield return null;
            }
            transform.position = to;
            squash = new Vector2(1.6f, 0.55f);
            ArenaCamera.Shake(0.55f, 0.35f);
            Sfx.Play(SfxType.Break, 0.7f, 0.6f);
            for (int s = -1; s <= 1; s += 2) BossKit.Wave(to.x + s * 1.2f, to.y - padStandHeight, s, 9f, 12.5f, 0.8f, new Color(0.6f, 2.6f, 1.4f));
            yield return new WaitForSeconds(0.6f);
            Move = "Idle";
        }

        private IEnumerator Spit()
        {
            if (player != null) FacePoint(player.position);

            // Telegraph: the glowing throat sac swells.
            Move = "Spit";
            float warn = Phase2 ? spitWarnTimeAngry : spitWarnTime;
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                if (throatSac != null) throatSac.localScale = sacBaseScale * Mathf.Lerp(1f, 1.9f, t / warn);
                yield return null;
            }

            int count = Phase2 ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                FireBubble(bubbleFlightTime * (i == 0 ? 1f : 0.7f));
                squash = new Vector2(0.9f, 1.15f);
                if (throatSac != null) throatSac.localScale = sacBaseScale;
                if (i < count - 1)
                {
                    yield return new WaitForSeconds(0.3f);
                    if (throatSac != null) throatSac.localScale = sacBaseScale * 1.6f;
                }
            }
            if (throatSac != null) throatSac.localScale = sacBaseScale;
            Move = "Idle";
        }

        private void FireBubble(float flightTime)
        {
            if (bubblePrefab == null || player == null || mouth == null) return;
            Vector2 from = mouth.position;
            Vector2 to = (Vector2)player.position + Vector2.up * 0.8f;
            float g = bubblePrefab.Gravity;

            // Solve the arc so the bubble arrives at the player's position after 'flightTime' seconds.
            float vx = (to.x - from.x) / flightTime;
            float vy = (to.y - from.y + 0.5f * g * flightTime * flightTime) / flightTime;

            Projectile bubble = Instantiate(bubblePrefab, from, Quaternion.identity);
            bubble.gameObject.SetActive(true);
            bubble.Launch(new Vector2(vx, vy), Team.Enemy, transform);
            Sfx.Play(SfxType.Spit, 0.5f);
        }

        // ================= Getting hit =================

        private void OnDamaged(DamageInfo info)
        {
            Sfx.Play(SfxType.BossHit, 0.6f);
            ArenaCamera.Shake(0.2f, 0.15f);

            CheckPhases("THE BANDIT IS FURIOUS!", "Faster hops, double bubbles and STOLEN LANTERN BOMBS", "KING GROGG GOES ALL IN!", "Belly flops! JUMP the shockwaves");
            if (info.Reflected && !stunned && !Health.IsDead)
            {
                StopAllCoroutines();   // Interrupts hop / spit / rest instantly.
                StartCoroutine(Stunned());
            }
        }

        private IEnumerator Stunned()
        {
            stunned = true;
            Move = "Idle";
            if (contactHitbox != null) contactHitbox.Deactivate();
            if (throatSac != null) throatSac.localScale = sacBaseScale;
            Health.DamageMultiplier = 2f;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            rollTarget = 180f;   // Flops onto his back.
            Sfx.Play(SfxType.Stun, 0.6f);
            Hud.Toast("Stunned! Hit him!", Hud.Gold);

            // If he was mid-hop, drop onto the pad he was heading for.
            Vector3 from = transform.position, to = PadPoint(currentPad);
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(from, to, t / 0.25f);
                yield return null;
            }
            transform.position = to;

            yield return new WaitForSeconds(Phase2 ? stunTimeAngry : stunTime);

            rollTarget = 0f;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Health.DamageMultiplier = 1f;
            squash = new Vector2(0.8f, 1.25f);
            yield return new WaitForSeconds(0.35f);
            stunned = false;
            if (contactHitbox != null) contactHitbox.Activate();
            StartCoroutine(Brain());
        }

        private void OnDied()
        {
            StopAllCoroutines();
            if (contactHitbox != null) contactHitbox.Deactivate();
            if (hurtCollider != null) hurtCollider.enabled = false;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            Health.DamageMultiplier = 1f;
            rollTarget = 180f;
            StartCoroutine(Sink());
        }

        private IEnumerator Sink()
        {
            yield return new WaitForSeconds(1.2f);
            Vector3 start = transform.position;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float k = t / 1.2f;
                transform.position = start + Vector3.down * (k * 1.2f);
                if (visual != null) visual.localScale = visualBaseScale * (1f - k);
                yield return null;
            }
            if (visual != null) visual.gameObject.SetActive(false);
            if (dizzyStars != null) dizzyStars.SetActive(false);
        }

        // ================= Visuals =================

        private void Update()
        {
            if (visual == null || !visual.gameObject.activeSelf) return;
            float dt = Time.deltaTime;

            float targetYaw = facing > 0 ? 120f : 240f;   // Models face +Z; this turns him sideways and a bit toward the camera.
            yaw = Mathf.MoveTowards(yaw, targetYaw, 600f * dt);
            roll = Mathf.MoveTowards(roll, rollTarget, 720f * dt);
            visual.localRotation = Quaternion.Euler(0f, 0f, roll) * Quaternion.Euler(0f, yaw, 0f);
            // The model's pivot is at its feet: lift it while flipped so he lies ON the pad, not under it.
            visual.localPosition = Vector3.up * (bodyHeight * roll / 180f);

            if (!Health.IsDead)
            {
                squash = Vector2.Lerp(squash, Vector2.one, 10f * dt);
                visual.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z * squash.x);
            }
        }

        private void FacePoint(Vector3 point) => facing = point.x >= transform.position.x ? 1 : -1;

        private Vector3 PadPoint(int index)
        {
            Vector3 p = lilyPads[index].position + Vector3.up * padStandHeight;
            p.z = 0f;
            return p;
        }
    }
}

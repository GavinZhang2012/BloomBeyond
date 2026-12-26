using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// LEVEL 1-3 BOSS: the Storm-Crow Rival, a jealous musician who wants Whisper-Ring's
    /// Power Core to make the loudest song in the sky.
    ///
    /// Pattern (picked in a shuffled order so it doesn't get predictable):
    ///   NOTE VOLLEY: hovers high and drops dark notes at you. The LAST note of every volley is GOLD:
    ///                hit it back and he tumbles out of the sky, STUNNED (double damage).
    ///   SWOOP:       screeches at the edge of the arena, then dives across it at your height.
    ///                Jump over him or dash through. You can hit him while he's low.
    ///   SHOCKWAVE:   lands on a rock at the side and sings: tall musical waves roll along the floor.
    ///                They're too tall to jump: DASH through them (Shift). Then go hit him!
    ///   FEATHER STORM: hovers in the middle and sprays fans of dark notes. Find the gaps, or dash through.
    /// Below half health he gets FURIOUS: faster, more notes, waves in pairs.
    /// Below a third: THE FINAL VERSE: swoops come back the other way at once, his waves roll out from
    /// BOTH sides, and the feather storm gets an extra burst.
    /// 36 health (it used to be 14).
    /// </summary>
    public class StormCrow : Boss
    {
        [Header("Arena")]
        [SerializeField] private Transform player;
        [SerializeField] private Transform perchLeft;
        [SerializeField] private Transform perchRight;
        [SerializeField] private float skyY = 7.5f;
        [SerializeField] private float swoopY = 1.1f;
        [SerializeField] private float sideX = 9.5f;
        [SerializeField] private float waveLimit = 12.5f;

        [Header("Parts")]
        [SerializeField] private Transform visual;
        [SerializeField] private Transform wingLeft;
        [SerializeField] private Transform wingRight;
        [SerializeField] private Transform beak;
        [SerializeField] private GameObject dizzyStars;
        [SerializeField] private Hitbox contactHitbox;
        [SerializeField] private Collider2D hurtCollider;
        [SerializeField] private Projectile darkNotePrefab;
        [SerializeField] private Projectile goldNotePrefab;
        [SerializeField] private Shockwave wavePrefab;

        [Header("Tuning")]
        [SerializeField] private float flySpeed = 9f;
        [SerializeField] private float noteFlightTime = 1.15f;
        [SerializeField] private float swoopTime = 1.5f;
        [SerializeField] private float swoopTimeAngry = 1.15f;
        [SerializeField] private float waveSpeed = 8f;
        [SerializeField] private float waveSpeedAngry = 9.5f;
        [SerializeField] private float stunTime = 3f;
        [SerializeField] private float stunTimeAngry = 2.4f;

        private int facing = -1;
        private float yaw = 240f, roll, rollTarget, flap, flapSpeed = 10f;
        private bool stunned, grounded;
        private Vector2 squash = Vector2.one;
        private Vector3 visualBaseScale = Vector3.one;
        private bool toldWave, toldGold;
        private int lastAttack = -1;
        private string move = "Idle";
        private bool toldThunder;
        /// <summary>Read by the rig: Idle, Sing, Thunder, Dive.</summary>
        public string Move => move;
        [Tooltip("Swap the placeholder for the code-built rock-star crow rig.")]
        [SerializeField] private bool bossRig = true;

        protected override int DefaultFightHealth => 40;

        protected override void Awake()
        {
            base.Awake();
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            if (visual != null) visualBaseScale = visual.localScale;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            if (bossRig)
            {
                var rig = Rigs.CrowBossRig.Build(visual, wingLeft, wingRight, beak);
                if (rig != null)
                {
                    rig.Move = () => move;
                    rig.Stunned = () => stunned || Health.IsDead;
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
            grounded = false;
            yield return FlyTo(new Vector3(Random.Range(-4f, 4f), skyY, 0f));
            while (!Health.IsDead)
            {
                // Shuffle: never the same attack twice in a row.
                int attack;
                // Phase 1 knows four songs; from phase 2 on he adds Thunder Strike and the Tornado Dive.
                do attack = Random.Range(0, Phase2 ? 6 : 5); while (attack == lastAttack);
                lastAttack = attack;

                if (attack == 0) yield return NoteVolley();
                else if (attack == 1)
                {
                    yield return Swoop();
                    if (Phase3) yield return Swoop();   // The final verse: straight back across.
                }
                else if (attack == 2) yield return PerchAndSing();
                else if (attack == 3) yield return FeatherStorm();
                else if (attack == 4) yield return ThunderStrike();
                else yield return TornadoDive();
                move = "Idle";
                yield return new WaitForSeconds(Phase2 ? 0.35f : 0.6f);
            }
        }

        private IEnumerator FlyTo(Vector3 target, float speedScale = 1f)
        {
            grounded = false;
            flapSpeed = 14f;
            while ((transform.position - target).sqrMagnitude > 0.01f)
            {
                FacePoint(target);
                transform.position = Vector3.MoveTowards(transform.position, target, flySpeed * speedScale * (Phase2 ? 1.25f : 1f) * Time.deltaTime);
                yield return null;
            }
            transform.position = target;
            flapSpeed = 10f;
        }

        private IEnumerator NoteVolley()
        {
            float x = player != null ? Mathf.Clamp(player.position.x + Random.Range(-3f, 3f), -8f, 8f) : 0f;
            yield return FlyTo(new Vector3(x, skyY, 0f));

            int count = Phase2 ? 5 : 3;
            for (int i = 0; i < count; i++)
            {
                if (player != null) FacePoint(player.position);
                // Telegraph: rears back and flaps hard.
                squash = new Vector2(0.85f, 1.2f);
                flapSpeed = 22f;
                yield return new WaitForSeconds(Phase2 ? 0.3f : 0.42f);
                bool gold = i == count - 1;
                FireNote(gold ? goldNotePrefab : darkNotePrefab, noteFlightTime * (gold ? 1.25f : 1f));
                if (gold && !toldGold) { toldGold = true; Hud.Toast("A golden note! Hit it back at him!", Hud.Gold); }
                flapSpeed = 10f;
                yield return new WaitForSeconds(Phase2 ? 0.25f : 0.4f);
            }
            yield return new WaitForSeconds(1.2f);   // Time for a reflected note to fly home.
        }

        private void FireNote(Projectile prefab, float flightTime)
        {
            if (prefab == null || player == null) return;
            Vector2 from = beak != null ? (Vector2)beak.position : (Vector2)transform.position;
            Vector2 to = (Vector2)player.position + Vector2.up * 0.8f + Vector2.right * Random.Range(-0.6f, 0.6f);
            float g = prefab.Gravity;
            float vx = (to.x - from.x) / flightTime;
            float vy = (to.y - from.y + 0.5f * g * flightTime * flightTime) / flightTime;
            Projectile note = Instantiate(prefab, from, Quaternion.identity);
            note.gameObject.SetActive(true);
            note.Launch(new Vector2(vx, vy), Team.Enemy, transform);
            Sfx.Play(SfxType.Chime, 0.35f, prefab == goldNotePrefab ? 1.5f : 0.75f);
        }

        private IEnumerator Swoop()
        {
            // Pick the side away from the player, so he dives across them.
            float side = player != null && player.position.x > 0f ? -1f : 1f;
            Vector3 start = new Vector3(side * sideX, skyY - 1f, 0f);
            yield return FlyTo(start, 1.3f);
            FacePoint(Vector3.zero);

            // Telegraph: a screech and a shudder.
            Sfx.Play(SfxType.Roar, 0.5f, 1.6f);
            for (float t = 0f; t < (Phase2 ? 0.45f : 0.65f); t += Time.deltaTime)
            {
                squash = new Vector2(1.2f, 0.8f);
                flapSpeed = 28f;
                visual.localPosition = new Vector3(Mathf.Sin(t * 60f) * 0.08f, 0f, 0f);
                yield return null;
            }
            visual.localPosition = Vector3.zero;

            // The dive: a U-shaped path that bottoms out at the player's height.
            Vector3 end = new Vector3(-side * sideX, skyY - 1f, 0f);
            float duration = Phase2 ? swoopTimeAngry : swoopTime;
            flapSpeed = 4f;
            Sfx.Play(SfxType.Dash, 0.5f, 0.7f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float x = Mathf.Lerp(start.x, end.x, k);
                float dip = Mathf.Sin(k * Mathf.PI);   // 0 -> 1 -> 0
                float y = Mathf.Lerp(start.y, swoopY, Mathf.Pow(dip, 0.6f));
                transform.position = new Vector3(x, y, 0f);
                yield return null;
            }
            transform.position = end;
            flapSpeed = 10f;
            yield return FlyTo(new Vector3(end.x * 0.6f, skyY, 0f));
        }

        private IEnumerator PerchAndSing()
        {
            float side = player != null && player.position.x > 0f ? -1f : 1f;
            Transform perch = side < 0f ? perchLeft : perchRight;
            Vector3 spot = perch != null ? perch.position : new Vector3(side * sideX, 0f, 0f);
            spot.z = 0f;
            yield return FlyTo(spot + Vector3.up * 3f, 1.3f);
            yield return FlyTo(spot, 0.8f);
            grounded = true;
            squash = new Vector2(1.3f, 0.75f);
            Sfx.Play(SfxType.Land, 0.5f);
            FacePoint(Vector3.zero);
            if (!toldWave) { toldWave = true; Hud.Toast("Too tall to jump! FLASH-STEP (Shift) through!", Hud.Gold); }

            int waves = Phase2 ? 4 : 3;
            move = "Sing";
            for (int i = 0; i < waves; i++)
            {
                // Telegraph: puffs up and opens the beak.
                for (float t = 0f; t < (Phase2 ? 0.45f : 0.6f); t += Time.deltaTime)
                {
                    squash = Vector2.Lerp(Vector2.one, new Vector2(1.25f, 1.2f), t / 0.6f);
                    yield return null;
                }
                squash = new Vector2(0.85f, 1.15f);
                SendWave(-side);
                if (Phase3 && i % 2 == 1) SendWaveFrom(-side * waveLimit * 0.9f, side);   // ...and one from the far wall.
                ArenaCamera.Shake(0.15f, 0.2f);
                yield return new WaitForSeconds(Phase2 ? 0.55f : 0.9f);
            }
            move = "Idle";
            yield return new WaitForSeconds(0.8f);   // A chance to hit him before he takes off.
            yield return FlyTo(new Vector3(spot.x * 0.5f, skyY, 0f));
        }

        private void SendWave(float dir)
        {
            if (wavePrefab == null) return;
            Shockwave wave = Instantiate(wavePrefab, new Vector3(transform.position.x + dir * 1.2f, 0f, 0f), Quaternion.identity);
            wave.gameObject.SetActive(true);
            wave.Launch(dir, Phase2 ? waveSpeedAngry : waveSpeed, waveLimit);
            Sfx.Play(SfxType.Wave, 0.6f);
        }

        private void SendWaveFrom(float x, float dir)
        {
            if (wavePrefab == null) return;
            Shockwave wave = Instantiate(wavePrefab, new Vector3(x, 0f, 0f), Quaternion.identity);
            wave.gameObject.SetActive(true);
            wave.Launch(dir, Phase2 ? waveSpeedAngry : waveSpeed, waveLimit);
        }

        /// <summary>Hovers over the middle and fires fans of dark notes downward, burst after burst.</summary>
        private IEnumerator FeatherStorm()
        {
            yield return FlyTo(new Vector3(Random.Range(-2f, 2f), skyY + 0.5f, 0f));
            Hud.Toast("Feather storm! Find a gap, or flash-step through!", Hud.Gold);
            int bursts = Phase3 ? 4 : Phase2 ? 3 : 2;
            for (int b = 0; b < bursts; b++)
            {
                // Telegraph: wings spread wide, a shudder.
                for (float t = 0f; t < (Phase2 ? 0.4f : 0.55f); t += Time.deltaTime)
                {
                    squash = new Vector2(1.25f, 0.85f);
                    flapSpeed = 30f;
                    yield return null;
                }
                int notes = Phase2 ? 7 : 5;
                float offset = b % 2 == 0 ? 0f : 0.5f;   // Every other burst is shifted, so the gaps move.
                for (int i = 0; i < notes; i++)
                {
                    if (darkNotePrefab == null) break;
                    float a = Mathf.Lerp(-65f, 65f, (i + offset) / (notes - 1 + offset)) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                    Projectile note = Instantiate(darkNotePrefab, transform.position + Vector3.down * 0.5f, Quaternion.identity);
                    note.gameObject.SetActive(true);
                    note.Launch(dir * 8.5f, Team.Enemy, transform);
                }
                Sfx.Play(SfxType.Chime, 0.45f, 0.6f);
                squash = new Vector2(0.85f, 1.2f);
                flapSpeed = 10f;
                yield return new WaitForSeconds(Phase2 ? 0.55f : 0.8f);
            }
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>
        /// THUNDER STRIKE: he hovers high and sings a storm. Lightning columns crash down in a pattern:
        /// first right on you, then in rows with gaps between them. Each column flashes on the floor first.
        /// </summary>
        private IEnumerator ThunderStrike()
        {
            yield return FlyTo(new Vector3(Random.Range(-3f, 3f), skyY + 0.8f, 0f));
            move = "Thunder";
            if (!toldThunder) { toldThunder = true; Hud.Toast("Thunder Strike! Stand in the gaps between the lightning marks!", Hud.Gold); }
            Sfx.Play(SfxType.Roar, 0.5f, 1.4f);
            int volleys = Phase3 ? 3 : 2;
            for (int v = 0; v < volleys; v++)
            {
                float px = player != null ? player.position.x : 0f;
                BossKit.Zone(new Vector2(px, 4.5f), new Vector2(1.2f, 9f), 0.65f, 0.3f, new Color(1.2f, 2.2f, 3.2f), 1, 9f);
                // A row with one-wide gaps, shifted each volley.
                float start = -11f + (v % 2) * 2.1f;
                for (float x = start; x <= 11f; x += 4.2f)
                    if (Mathf.Abs(x - px) > 1.6f)
                        BossKit.Zone(new Vector2(x, 4.5f), new Vector2(1.2f, 9f), 1.0f, 0.3f, new Color(1.2f, 2.2f, 3.2f), 1, 9f);
                squash = new Vector2(0.85f, 1.2f);
                yield return new WaitForSeconds(Phase2 ? 1.05f : 1.3f);
                ArenaCamera.Shake(0.3f, 0.25f);
            }
            move = "Idle";
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>
        /// TORNADO DIVE: he spins into a drill over your head (a column lights up under him), drops like a
        /// meteor and blasts low wind waves out both sides. Move out of the column, then jump the waves.
        /// After landing he is open for a moment.
        /// </summary>
        private IEnumerator TornadoDive()
        {
            float x = player != null ? Mathf.Clamp(player.position.x, -10f, 10f) : 0f;
            yield return FlyTo(new Vector3(x, skyY + 1f, 0f), 1.4f);
            move = "Dive";
            flapSpeed = 40f;
            float warn = Phase2 ? 0.55f : 0.75f;
            BossKit.Zone(new Vector2(x, 4.5f), new Vector2(2.2f, 9f), warn, 0.25f, new Color(0.9f, 1.8f, 3f), 1, 11f);
            for (float t = 0f; t < warn; t += Time.deltaTime) { squash = new Vector2(0.8f, 1.25f); yield return null; }
            Vector3 from = transform.position, to = new Vector3(x, 0f, 0f);
            for (float t = 0f; t < 0.22f; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(from, to, (t / 0.22f) * (t / 0.22f));
                yield return null;
            }
            transform.position = to;
            grounded = true;
            squash = new Vector2(1.5f, 0.6f);
            ArenaCamera.Shake(0.5f, 0.35f);
            Sfx.Play(SfxType.Break, 0.7f, 1.2f);
            for (int s = -1; s <= 1; s += 2) BossKit.Wave(x + s * 1.1f, 0f, s, 10f, waveLimit, 0.85f, new Color(0.8f, 1.8f, 3f));
            move = "Idle";
            flapSpeed = 10f;
            yield return new WaitForSeconds(Phase3 ? 0.7f : 1.1f);   // Open: hit him!
            yield return FlyTo(new Vector3(x * 0.5f, skyY, 0f));
        }

        // ================= Getting hit =================

        private void OnDamaged(DamageInfo info)
        {
            Sfx.Play(SfxType.BossHit, 0.6f);
            ArenaCamera.Shake(0.2f, 0.15f);
            squash = new Vector2(1.15f, 0.88f);

            CheckPhases("FURIOUS!", "The Storm-Crow sings faster and louder", "THE FINAL VERSE!", "Waves from both sides. Swoops that come back. Stay sharp!");
            if (info.Reflected && !stunned && !Health.IsDead)
            {
                StopAllCoroutines();
                StartCoroutine(Stunned());
            }
        }

        private IEnumerator Stunned()
        {
            stunned = true;
            move = "Idle";
            if (contactHitbox != null) contactHitbox.Deactivate();
            Health.DamageMultiplier = 2f;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            rollTarget = 160f;
            visual.localPosition = Vector3.zero;
            Sfx.Play(SfxType.Stun, 0.6f);
            Hud.Toast("He's down! Hit him!", Hud.Gold);

            // Tumble out of the sky onto the floor.
            Vector3 from = transform.position;
            Vector3 to = new Vector3(Mathf.Clamp(from.x, -10f, 10f), 0f, 0f);
            float fall = Mathf.Max(0.3f, (from.y - to.y) / 12f);
            for (float t = 0f; t < fall; t += Time.deltaTime)
            {
                float k = t / fall;
                transform.position = Vector3.Lerp(from, to, k * k);
                yield return null;
            }
            transform.position = to;
            grounded = true;
            ArenaCamera.Shake(0.3f, 0.25f);
            Sfx.Play(SfxType.Land, 0.7f);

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
            rollTarget = 160f;
            StartCoroutine(FallAndFade());
        }

        private IEnumerator FallAndFade()
        {
            Vector3 from = transform.position, to = new Vector3(Mathf.Clamp(from.x, -10f, 10f), 0f, 0f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(from, to, (t / 0.6f) * (t / 0.6f));
                yield return null;
            }
            transform.position = to;
            grounded = true;
            yield return new WaitForSeconds(1.2f);
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                if (visual != null) visual.localScale = visualBaseScale * (1f - t);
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

            float targetYaw = facing > 0 ? 120f : 240f;
            yaw = Mathf.MoveTowards(yaw, targetYaw, 600f * dt);
            roll = Mathf.MoveTowards(roll, rollTarget, 600f * dt);
            visual.localRotation = Quaternion.Euler(0f, 0f, roll * -facing) * Quaternion.Euler(0f, yaw, 0f);

            // Flapping wings (folded while standing).
            flap += dt * (grounded && !stunned ? 3f : flapSpeed);
            float angle = grounded ? 10f + Mathf.Sin(flap) * 4f : Mathf.Sin(flap) * 45f;
            if (wingLeft != null) wingLeft.localRotation = Quaternion.Euler(0f, 0f, 20f + angle);
            if (wingRight != null) wingRight.localRotation = Quaternion.Euler(0f, 0f, -20f - angle);

            if (!Health.IsDead)
            {
                squash = Vector2.Lerp(squash, Vector2.one, 10f * dt);
                visual.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z * squash.x);
            }
        }

        private void FacePoint(Vector3 point)
        {
            if (Mathf.Abs(point.x - transform.position.x) > 0.05f) facing = point.x >= transform.position.x ? 1 : -1;
        }
    }
}

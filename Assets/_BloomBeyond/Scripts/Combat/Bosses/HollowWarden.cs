using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// FINALE BOSS: the Hollow Warden, the crystal guardian that has been drinking the Hollow Core's
    /// light. It tests everything you learned on the three planets:
    ///
    ///   ORBS (Glimmermarsh): floats high and lobs glowing orbs. Hit one back: it crashes to the
    ///                        floor STUNNED (double damage).
    ///   SLIDE (Cinder-4):    drops to the floor, glows red and slides across the arena, armored.
    ///                        Jump over it! It cracks against the wall and is DAZED for a moment.
    ///   SLAM (Whisper-Ring): rises up and slams the middle of the arena: shockwaves roll out both
    ///                        ways. DASH through them.
    /// Below half health its shell cracks open: faster, more orbs, and every slide ends in a slam.
    /// </summary>
    public class HollowWarden : Boss
    {
        [Header("Arena")]
        [SerializeField] private Transform player;
        [SerializeField] private float hoverY = 5.8f;
        [SerializeField] private float wallLimit = 10.6f;
        [SerializeField] private float waveLimit = 12.5f;
        [SerializeField] private float bodyHeight = 1.3f;

        [Header("Parts")]
        [SerializeField] private Transform visual;
        [SerializeField] private Transform orbitRing;
        [SerializeField] private Renderer coreRenderer;
        [SerializeField] private Material coreCalm;
        [SerializeField] private Material coreAngry;
        [SerializeField] private GameObject dizzyStars;
        [SerializeField] private Hitbox contactHitbox;
        [SerializeField] private Hurtbox bodyHurtbox;
        [SerializeField] private Collider2D hurtCollider;
        [SerializeField] private Projectile orbPrefab;
        [SerializeField] private Shockwave wavePrefab;

        [Header("Tuning")]
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float slideSpeed = 13f;
        [SerializeField] private float slideSpeedAngry = 15.5f;
        [SerializeField] private float stunTime = 3f;
        [SerializeField] private float stunTimeAngry = 2.4f;
        [SerializeField] private float dazeTime = 1.8f;

        private int facing = -1;
        private float yaw = 180f, ringSpin, tilt, tiltTarget;
        private bool stunned;
        private Vector2 squash = Vector2.one;
        private Vector3 visualBaseScale = Vector3.one;
        private int step;
        private bool toldArmor;

        protected override void Awake()
        {
            base.Awake();
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            if (visual != null) visualBaseScale = visual.localScale;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            if (bodyHurtbox != null) bodyHurtbox.Blocked += OnBlocked;
            SetCore(false);
        }

        public override void BeginFight()
        {
            if (contactHitbox != null) contactHitbox.Activate();
            StartCoroutine(Brain());
        }

        // ================= The fight loop =================

        private IEnumerator Brain()
        {
            yield return MoveTo(new Vector3(0f, hoverY, 0f));
            while (!Health.IsDead)
            {
                // Phase 1 teaches the attacks in order; phase 2 mixes them up.
                int attack = Phase2 ? Random.Range(0, 3) : step % 3;
                step++;
                if (attack == 0) yield return Orbs();
                else if (attack == 1) yield return Slide();
                else yield return Slam();
                yield return new WaitForSeconds(Phase2 ? 0.4f : 0.7f);
            }
        }

        private IEnumerator MoveTo(Vector3 target, float speedScale = 1f)
        {
            while ((transform.position - target).sqrMagnitude > 0.01f)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * speedScale * Time.deltaTime);
                yield return null;
            }
            transform.position = target;
        }

        private IEnumerator Orbs()
        {
            float x = player != null ? Mathf.Clamp(-player.position.x * 0.5f, -6f, 6f) : 0f;
            yield return MoveTo(new Vector3(x, hoverY, 0f));
            int count = Phase2 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                if (player != null) facing = player.position.x >= transform.position.x ? 1 : -1;
                // Telegraph: the ring spins up and the body swells.
                for (float t = 0f; t < (Phase2 ? 0.45f : 0.65f); t += Time.deltaTime)
                {
                    squash = Vector2.Lerp(Vector2.one, new Vector2(1.2f, 1.2f), t / 0.65f);
                    ringSpin += 900f * Time.deltaTime;
                    yield return null;
                }
                FireOrb(1.5f - i * 0.15f);
                squash = new Vector2(0.85f, 0.85f);
                yield return new WaitForSeconds(0.45f);
            }
            yield return new WaitForSeconds(1.0f);
        }

        private void FireOrb(float flightTime)
        {
            if (orbPrefab == null || player == null) return;
            Vector2 from = (Vector2)transform.position + Vector2.up * bodyHeight * 0.5f + Vector2.down * 0.6f;
            Vector2 to = (Vector2)player.position + Vector2.up * 0.8f;
            float g = orbPrefab.Gravity;
            float vx = (to.x - from.x) / flightTime;
            float vy = (to.y - from.y + 0.5f * g * flightTime * flightTime) / flightTime;
            Projectile orb = Instantiate(orbPrefab, from, Quaternion.identity);
            orb.gameObject.SetActive(true);
            orb.Launch(new Vector2(vx, vy), Team.Enemy, transform);
            Sfx.Play(SfxType.Spit, 0.5f, 0.7f);
        }

        private IEnumerator Slide()
        {
            // Pick the side away from the player, drop to the floor there.
            float side = player != null && player.position.x > 0f ? -1f : 1f;
            yield return MoveTo(new Vector3(side * (wallLimit - 0.5f), hoverY, 0f), 1.4f);
            yield return MoveTo(new Vector3(side * (wallLimit - 0.5f), 0f, 0f), 2.2f);
            ArenaCamera.Shake(0.3f, 0.25f);
            Sfx.Play(SfxType.Land, 0.7f);
            facing = -(int)side;

            // Telegraph: armor up, the core flares red, it grinds in place.
            if (bodyHurtbox != null) bodyHurtbox.Armored = true;
            SetCore(true);
            Sfx.Play(SfxType.Rumble, 0.6f);
            Vector3 home = transform.position;
            for (float t = 0f; t < (Phase2 ? 0.55f : 0.8f); t += Time.deltaTime)
            {
                squash = new Vector2(1.2f, 0.8f);
                transform.position = home + Vector3.right * (Mathf.Sin(t * 70f) * 0.06f);
                yield return null;
            }
            transform.position = home;

            // Slide across.
            tiltTarget = 25f * facing;
            float speed = Phase2 ? slideSpeedAngry : slideSpeed;
            float targetX = facing * wallLimit;
            Sfx.Play(SfxType.Dash, 0.6f, 0.5f);
            while ((targetX - transform.position.x) * facing > 0f)
            {
                transform.position += Vector3.right * (facing * speed * Time.deltaTime);
                yield return null;
            }
            transform.position = new Vector3(targetX, 0f, 0f);
            tiltTarget = 0f;

            // Crack against the wall.
            ArenaCamera.Shake(0.45f, 0.35f);
            Sfx.Play(SfxType.Break, 0.7f);
            if (bodyHurtbox != null) bodyHurtbox.Armored = false;
            SetCore(false);

            if (Phase2)
            {
                yield return new WaitForSeconds(0.35f);
                yield return Slam();
                yield break;
            }

            // Dazed: a short window to hit it.
            if (dizzyStars != null) dizzyStars.SetActive(true);
            if (contactHitbox != null) contactHitbox.Deactivate();
            yield return new WaitForSeconds(dazeTime);
            if (dizzyStars != null) dizzyStars.SetActive(false);
            if (contactHitbox != null) contactHitbox.Activate();
        }

        private IEnumerator Slam()
        {
            // Rise up over the middle, then come crashing down.
            float x = Mathf.Clamp(player != null ? player.position.x * 0.3f : 0f, -3f, 3f);
            yield return MoveTo(new Vector3(x, hoverY + 1.5f, 0f), 1.3f);
            SetCore(true);
            for (float t = 0f; t < (Phase2 ? 0.45f : 0.65f); t += Time.deltaTime)
            {
                squash = new Vector2(0.85f, 1.2f);
                ringSpin += 1200f * Time.deltaTime;
                yield return null;
            }
            Vector3 from = transform.position, to = new Vector3(x, 0f, 0f);
            for (float t = 0f; t < 0.28f; t += Time.deltaTime)
            {
                float k = t / 0.28f;
                transform.position = Vector3.Lerp(from, to, k * k);
                yield return null;
            }
            transform.position = to;
            squash = new Vector2(1.4f, 0.65f);
            ArenaCamera.Shake(0.5f, 0.4f);
            Sfx.Play(SfxType.Break, 0.8f);
            SendWave(-1f);
            SendWave(1f);
            if (Phase2)
            {
                yield return new WaitForSeconds(0.7f);
                squash = new Vector2(1.3f, 0.7f);
                ArenaCamera.Shake(0.3f, 0.25f);
                SendWave(-1f);
                SendWave(1f);
            }
            SetCore(false);
            yield return new WaitForSeconds(0.9f);
            yield return MoveTo(new Vector3(x, hoverY, 0f), 0.8f);
        }

        private void SendWave(float dir)
        {
            if (wavePrefab == null) return;
            Shockwave wave = Instantiate(wavePrefab, new Vector3(transform.position.x + dir * 1.3f, 0f, 0f), Quaternion.identity);
            wave.gameObject.SetActive(true);
            wave.Launch(dir, Phase2 ? 9.5f : 8f, waveLimit);
            Sfx.Play(SfxType.Wave, 0.6f, 0.8f);
        }

        // ================= Getting hit =================

        private void OnBlocked()
        {
            squash = new Vector2(1.06f, 0.95f);
            if (!toldArmor) { toldArmor = true; Hud.Toast("It's armored while it glows red! Jump over it!", Hud.Coral); }
        }

        private void OnDamaged(DamageInfo info)
        {
            Sfx.Play(SfxType.BossHit, 0.6f);
            ArenaCamera.Shake(0.2f, 0.15f);
            squash = new Vector2(1.12f, 0.9f);

            if (!Phase2 && !Health.IsDead && Health.Fraction <= 0.5f)
            {
                Phase2 = true;
                Hud.Toast("The Warden's shell cracks open!", Hud.Coral);
                Sfx.Play(SfxType.Roar, 0.7f, 0.8f);
            }
            if (info.Reflected && !stunned && !Health.IsDead)
            {
                StopAllCoroutines();
                StartCoroutine(Stunned());
            }
        }

        private IEnumerator Stunned()
        {
            stunned = true;
            tiltTarget = 0f;
            SetCore(false);
            if (bodyHurtbox != null) bodyHurtbox.Armored = false;
            if (contactHitbox != null) contactHitbox.Deactivate();
            Health.DamageMultiplier = 2f;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            Sfx.Play(SfxType.Stun, 0.6f);
            Hud.Toast("It's down! Hit it!", Hud.Gold);

            Vector3 from = transform.position, to = new Vector3(Mathf.Clamp(from.x, -10f, 10f), 0f, 0f);
            float fall = Mathf.Max(0.25f, (from.y - to.y) / 14f);
            for (float t = 0f; t < fall; t += Time.deltaTime)
            {
                float k = t / fall;
                transform.position = Vector3.Lerp(from, to, k * k);
                yield return null;
            }
            transform.position = to;
            tiltTarget = 70f;
            ArenaCamera.Shake(0.3f, 0.25f);
            Sfx.Play(SfxType.Land, 0.7f);

            yield return new WaitForSeconds(Phase2 ? stunTimeAngry : stunTime);

            tiltTarget = 0f;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Health.DamageMultiplier = 1f;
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
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Health.DamageMultiplier = 1f;
            SetCore(false);
            StartCoroutine(Shatter());
        }

        private IEnumerator Shatter()
        {
            Vector3 from = transform.position, to = new Vector3(Mathf.Clamp(from.x, -8f, 8f), 0.5f, 0f);
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                float k = t / 1.6f;
                transform.position = Vector3.Lerp(from, to, k) + new Vector3(Mathf.Sin(t * 50f) * 0.08f * k, 0f, 0f);
                ringSpin += 1500f * Time.deltaTime;
                yield return null;
            }
            ArenaCamera.Shake(0.6f, 0.5f);
            Sfx.Play(SfxType.Break, 0.9f);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                if (visual != null) visual.localScale = visualBaseScale * (1f + t * 0.6f) * (1f - t / 0.8f);
                yield return null;
            }
            if (visual != null) visual.gameObject.SetActive(false);
        }

        // ================= Visuals =================

        private void SetCore(bool angry)
        {
            if (coreRenderer != null && coreCalm != null && coreAngry != null) coreRenderer.sharedMaterial = angry ? coreAngry : coreCalm;
        }

        private void Update()
        {
            if (visual == null || !visual.gameObject.activeSelf) return;
            float dt = Time.deltaTime;

            float targetYaw = 180f + facing * 25f;   // Mostly faces the camera, leaning toward where it's looking.
            yaw = Mathf.MoveTowards(yaw, targetYaw, 300f * dt);
            tilt = Mathf.MoveTowards(tilt, tiltTarget, 200f * dt);
            visual.localRotation = Quaternion.Euler(0f, 0f, -tilt) * Quaternion.Euler(0f, yaw, 0f);
            // Bob gently while floating.
            float bob = transform.position.y > 0.5f ? Mathf.Sin(Time.time * 2.4f) * 0.15f : 0f;
            visual.localPosition = Vector3.up * (bodyHeight + bob);

            ringSpin += dt * (stunned ? 30f : 120f);
            if (orbitRing != null) orbitRing.localRotation = Quaternion.Euler(70f, ringSpin, 0f);

            if (!Health.IsDead)
            {
                squash = Vector2.Lerp(squash, Vector2.one, 8f * dt);
                visual.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z * squash.x);
            }
        }
    }
}

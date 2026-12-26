using System.Collections;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// The shared body of every Chapter 2 (Verdant Reach) boss: movement, facing, squash-and-stretch, the
    /// "glow" mood swap, stuns when you reflect a shot back, armor, and the death. Each boss only writes its
    /// own attack loop (Brain) out of the helpers below, all of which telegraph before they hurt:
    ///   Lob / Fire       shots (reflectable ones stun the boss when hit back)
    ///   SendWave         ground shockwaves (jump low ones, flash-step tall ones)
    ///   Strike / Beam    BossKit zones: a pulsing outline, then the hit
    ///   Charge           an armored dash across the arena that ends in a daze against the wall
    /// The arena layout is the same as every boss arena: floor top y = 0, walls at x = +/-12.5.
    /// </summary>
    public abstract class VerdantBoss : Boss
    {
        [Header("Arena")]
        [SerializeField] protected Transform player;
        [SerializeField] protected float hoverY = 0f;        // 0 = a ground boss.
        [SerializeField] protected float wallLimit = 10.6f;
        [SerializeField] protected float waveLimit = 12.5f;
        [SerializeField] protected float bodyHeight = 0f;      // How far the model sits above the root.
        [SerializeField] protected float shotHeight = 1.3f;     // Where shots leave the body (above the root).

        [Header("Parts")]
        [SerializeField] protected Transform visual;
        [SerializeField] protected Renderer[] moodRenderers = new Renderer[0];
        [SerializeField] protected Material moodCalm;
        [SerializeField] protected Material moodAngry;
        [SerializeField] protected GameObject dizzyStars;
        [SerializeField] protected Hitbox contactHitbox;
        [SerializeField] protected Hurtbox bodyHurtbox;
        [SerializeField] protected Collider2D hurtCollider;
        [SerializeField] protected Projectile shotPrefab;      // Reflectable: hit it back to stun.
        [SerializeField] protected Projectile heavyPrefab;     // Not reflectable: dodge it.
        [SerializeField] protected Shockwave wavePrefab;

        [Header("Tuning")]
        [SerializeField] protected float moveSpeed = 7f;
        [SerializeField] protected float stunTime = 2.2f;
        [SerializeField] protected float dazeTime = 1.6f;

        protected int facing = -1;
        protected bool stunned;
        protected Vector2 squash = Vector2.one;
        protected float tilt, tiltTarget, spin;
        protected int step;
        protected string move = "Idle";
        private float yaw = 180f;
        private Vector3 visualBase = Vector3.one;
        private bool toldArmor, toldStun;

        public string Move => move;

        /// <summary>Banners for 50% and 33% health.</summary>
        protected abstract string[] PhaseTitles { get; }
        protected virtual Color Hdr => new Color(1.5f, 2.5f, 1.2f);
        protected virtual string ArmorHint => "It's armored while it glows! Dodge, then strike when it's dazed!";

        protected override void Awake()
        {
            base.Awake();
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            if (visual != null) visualBase = visual.localScale;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            if (bodyHurtbox != null) bodyHurtbox.Blocked += OnBlocked;
            Mood(false);
        }

        public override void BeginFight()
        {
            if (contactHitbox != null) contactHitbox.Activate();
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            if (hoverY > 0f) yield return MoveTo(new Vector3(transform.position.x, hoverY, 0f));
            while (!Health.IsDead)
            {
                yield return Brain();
                move = "Idle";
                Mood(false);
                yield return new WaitForSeconds(Phase3 ? 0.15f : Phase2 ? 0.35f : 0.6f);
            }
        }

        /// <summary>One attack (or a chain of them). Called over and over until the boss falls.</summary>
        protected abstract IEnumerator Brain();

        // ================= Movement =================

        protected float PlayerX => player != null ? player.position.x : 0f;
        protected float AwaySide => PlayerX > 0f ? -1f : 1f;

        protected void Face(float x) => facing = x >= transform.position.x ? 1 : -1;
        protected void FacePlayer() => Face(PlayerX);

        protected IEnumerator MoveTo(Vector3 target, float speedScale = 1f)
        {
            target.x = Mathf.Clamp(target.x, -wallLimit, wallLimit);
            if (Mathf.Abs(target.x - transform.position.x) > 0.1f) Face(target.x);
            while ((transform.position - target).sqrMagnitude > 0.01f)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * speedScale * Time.deltaTime);
                yield return null;
            }
            transform.position = target;
        }

        /// <summary>A hop through the air to x (lands at floor height, or hover height for fliers).</summary>
        protected IEnumerator Leap(float x, float height = 4f, float time = 0.7f)
        {
            x = Mathf.Clamp(x, -wallLimit, wallLimit);
            Face(x);
            Vector3 from = transform.position, to = new Vector3(x, hoverY, 0f);
            squash = new Vector2(1.25f, 0.75f);
            yield return BossKit.Wait(0.18f);
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * height;
                squash = new Vector2(0.85f, 1.2f);
                yield return null;
            }
            transform.position = to;
            squash = new Vector2(1.35f, 0.7f);
            ArenaCamera.Shake(0.25f, 0.2f);
            Sfx.Play(SfxType.Land, 0.6f);
        }

        /// <summary>Wind up (shake + squash) so the player can read what's coming.</summary>
        protected IEnumerator WindUp(float seconds, Vector2 pose, bool angry = true)
        {
            if (angry) Mood(true);
            Vector3 home = transform.position;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                squash = Vector2.Lerp(Vector2.one, pose, t / seconds);
                transform.position = home + Vector3.right * (Mathf.Sin(t * 60f) * 0.05f);
                yield return null;
            }
            transform.position = home;
        }

        // ================= Attacks =================

        protected void Lob(float flightTime, Vector2 target, bool heavy = false)
        {
            Projectile prefab = heavy ? heavyPrefab : shotPrefab;
            if (prefab == null) return;
            Vector2 from = (Vector2)transform.position + Vector2.up * shotHeight;
            BossKit.Shot(prefab, from, BossKit.Lob(from, target, prefab.Gravity, flightTime), transform);
            Sfx.Play(SfxType.Spit, 0.5f, heavy ? 0.7f : 1f);
        }

        protected void LobAtPlayer(float flightTime, bool heavy = false) =>
            Lob(flightTime, player != null ? (Vector2)player.position + Vector2.up * 0.8f : Vector2.zero, heavy);

        protected void Fire(Vector2 velocity, bool heavy = false, float yOffset = 0f)
        {
            Projectile prefab = heavy ? heavyPrefab : shotPrefab;
            if (prefab == null) return;
            BossKit.Shot(prefab, (Vector2)transform.position + Vector2.up * (shotHeight + yOffset), velocity, transform);
            Sfx.Play(SfxType.Spit, 0.45f, 1.2f);
        }

        protected void SendWave(float dir, float speed = 8.5f)
        {
            if (wavePrefab == null) return;
            Shockwave w = Instantiate(wavePrefab, new Vector3(transform.position.x + dir * 1.3f, 0f, 0f), Quaternion.identity);
            w.gameObject.SetActive(true);
            w.Launch(dir, speed, waveLimit);
            Sfx.Play(SfxType.Wave, 0.6f, 0.85f);
        }

        /// <summary>A telegraphed column/burst at x (from the floor up to 'height').</summary>
        protected void Strike(float x, float width, float height, float warn, int damage = 1, ZoneLook look = ZoneLook.Column) =>
            BossKit.Zone(new Vector2(Mathf.Clamp(x, -12f, 12f), height * 0.5f), new Vector2(width, height), warn, 0.35f, Hdr, damage, 9f, null, look);

        /// <summary>A beam right across the arena: LOW (jump it) or HIGH (stay on the floor).</summary>
        protected void Beam(bool low, float warn, int damage = 1) =>
            BossKit.Zone(new Vector2(0f, low ? 0.55f : 2.95f), new Vector2(25f, low ? 0.7f : 1.3f), warn, 0.35f, Hdr, damage, 8f, null, ZoneLook.Beam);

        /// <summary>
        /// An armored charge across the floor to the far wall, then a daze (the opening). Jump over it.
        /// </summary>
        protected IEnumerator Charge(float speed, float windUp, string hint = null)
        {
            float side = AwaySide;
            yield return MoveTo(new Vector3(side * (wallLimit - 0.5f), hoverY, 0f), 1.5f);
            if (hoverY > 0f) yield return MoveTo(new Vector3(transform.position.x, 0f, 0f), 2f);
            facing = -(int)side;
            if (bodyHurtbox != null) bodyHurtbox.Armored = true;
            if (hint != null && step <= 3) Hud.Toast(hint, Hud.Gold);
            Sfx.Play(SfxType.Rumble, 0.6f);
            yield return WindUp(windUp, new Vector2(1.2f, 0.8f));
            tiltTarget = 18f * facing;
            float target = facing * wallLimit;
            Sfx.Play(SfxType.Dash, 0.6f, 0.6f);
            while ((target - transform.position.x) * facing > 0f)
            {
                transform.position += Vector3.right * (facing * speed * Time.deltaTime);
                yield return null;
            }
            transform.position = new Vector3(target, 0f, 0f);
            tiltTarget = 0f;
            ArenaCamera.Shake(0.45f, 0.35f);
            Sfx.Play(SfxType.Break, 0.7f);
            if (bodyHurtbox != null) bodyHurtbox.Armored = false;
            Mood(false);
            yield return Daze(dazeTime);
            if (hoverY > 0f) yield return MoveTo(new Vector3(transform.position.x, hoverY, 0f));
        }

        protected IEnumerator Daze(float seconds)
        {
            if (dizzyStars != null) dizzyStars.SetActive(true);
            if (contactHitbox != null) contactHitbox.Deactivate();
            tiltTarget = 25f * -facing;
            yield return new WaitForSeconds(seconds);
            tiltTarget = 0f;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            if (contactHitbox != null) contactHitbox.Activate();
        }

        // ================= Getting hit =================

        private void OnBlocked()
        {
            squash = new Vector2(1.06f, 0.95f);
            if (!toldArmor) { toldArmor = true; Hud.Toast(ArmorHint, Hud.Coral); }
        }

        private void OnDamaged(DamageInfo info)
        {
            Sfx.Play(SfxType.BossHit, 0.6f);
            ArenaCamera.Shake(0.2f, 0.15f);
            squash = new Vector2(1.12f, 0.9f);
            string[] p = PhaseTitles;
            if (CheckPhases(p[0], p[1], p[2], p[3])) OnPhaseChanged();
            if (info.Reflected && !stunned && !Health.IsDead)
            {
                StopAllCoroutines();
                StartCoroutine(Stunned());
            }
        }

        /// <summary>A hook for bosses that change look or arena at a new phase.</summary>
        protected virtual void OnPhaseChanged() { }

        private IEnumerator Stunned()
        {
            stunned = true;
            move = "Idle";
            tiltTarget = 0f;
            Mood(false);
            if (bodyHurtbox != null) bodyHurtbox.Armored = false;
            if (contactHitbox != null) contactHitbox.Deactivate();
            Health.DamageMultiplier = 1.5f;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            Sfx.Play(SfxType.Stun, 0.6f);
            if (!toldStun) { toldStun = true; Hud.Toast("Stunned by its own shot! Hit it now!", Hud.Gold); }
            Vector3 from = transform.position, to = new Vector3(Mathf.Clamp(from.x, -10f, 10f), 0f, 0f);
            float fall = Mathf.Max(0.2f, (from.y - to.y) / 14f);
            for (float t = 0f; t < fall; t += Time.deltaTime)
            {
                float k = t / fall;
                transform.position = Vector3.Lerp(from, to, k * k);
                yield return null;
            }
            transform.position = to;
            tiltTarget = 60f;
            ArenaCamera.Shake(0.3f, 0.25f);
            yield return new WaitForSeconds(Phase2 ? stunTime * 0.75f : stunTime);
            tiltTarget = 0f;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Health.DamageMultiplier = 1f;
            yield return new WaitForSeconds(0.3f);
            stunned = false;
            if (contactHitbox != null) contactHitbox.Activate();
            StartCoroutine(Run());
        }

        private void OnDied()
        {
            StopAllCoroutines();
            if (contactHitbox != null) contactHitbox.Deactivate();
            if (hurtCollider != null) hurtCollider.enabled = false;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Health.DamageMultiplier = 1f;
            Mood(false);
            StartCoroutine(Fall());
        }

        private IEnumerator Fall()
        {
            Vector3 from = transform.position, to = new Vector3(Mathf.Clamp(from.x, -9f, 9f), 0f, 0f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float k = t / 1.2f;
                transform.position = Vector3.Lerp(from, to, k) + new Vector3(Mathf.Sin(t * 45f) * 0.07f * k, 0f, 0f);
                tiltTarget = 80f * -facing;
                yield return null;
            }
            ArenaCamera.Shake(0.5f, 0.4f);
            Sfx.Play(SfxType.Break, 0.8f);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                if (visual != null) visual.localScale = visualBase * (1f + t * 0.4f) * (1f - t / 0.8f);
                yield return null;
            }
            if (visual != null) visual.gameObject.SetActive(false);
        }

        // ================= Visuals =================

        protected void Mood(bool angry)
        {
            Material m = angry ? moodAngry : moodCalm;
            if (m == null) return;
            foreach (Renderer r in moodRenderers) if (r != null) r.sharedMaterial = m;
        }

        protected virtual void Update()
        {
            if (visual == null || !visual.gameObject.activeSelf) return;
            float dt = Time.deltaTime;
            yaw = Mathf.MoveTowards(yaw, facing > 0 ? 120f : 240f, 500f * dt);
            tilt = Mathf.MoveTowards(tilt, tiltTarget, 220f * dt);
            visual.localRotation = Quaternion.Euler(0f, 0f, -tilt) * Quaternion.Euler(0f, yaw, 0f);
            float bob = hoverY > 0f && transform.position.y > 0.5f ? Mathf.Sin(Time.time * 2.6f) * 0.15f : 0f;
            visual.localPosition = Vector3.up * (bodyHeight + bob);
            if (!Health.IsDead)
            {
                squash = Vector2.Lerp(squash, Vector2.one, 8f * dt);
                visual.localScale = new Vector3(visualBase.x * squash.x, visualBase.y * squash.y, visualBase.z * squash.x);
            }
        }
    }
}

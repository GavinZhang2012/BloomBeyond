using System;
using System.Collections;
using UnityEngine;
using BloomBeyond.Combat.Bosses;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat.Rivals
{
    /// <summary>
    /// Base class for the three RIVALS (Brakka the Forge-Knight, Zephyra the Gale Dancer, K-7 "Kestrel").
    /// Unlike the big bosses they are people your size, so the duel is up close: they walk, dash, leap and
    /// swing, and every attack has a tell (their pose + a glowing outline where it will hit).
    ///
    /// Shared rules:
    ///   - Their body is a FolkRig built in Awake (the scene only holds an empty "Visual").
    ///   - Hitting back one of their REFLECTABLE shots (J rush) knocks them DIZZY: double damage for a moment.
    ///   - Phase 2 at 50%, phase 3 at 33% (a banner each time), faster and with new moves.
    /// Each subclass writes its own Brain() and moves using the helpers here.
    /// </summary>
    public abstract class RivalBoss : Boss
    {
        [Header("Arena")]
        [SerializeField] protected Transform player;
        [SerializeField] protected float wallLimit = 10.8f;

        [Header("Parts")]
        [SerializeField] protected Transform visual;
        [SerializeField] protected Hitbox contactHitbox;
        [SerializeField] protected Hurtbox bodyHurtbox;
        [SerializeField] protected Collider2D hurtCollider;
        [SerializeField] protected GameObject dizzyStars;
        [SerializeField] protected float stunTime = 2.6f;

        /// <summary>The current pose / move, read by the rig ("Windup", "Slash", "Slam", "Spin"... any FolkAct name).</summary>
        public string Move { get; protected set; } = "Idle";
        public bool Stunned => stunned;
        public FolkRig Rig { get; private set; }

        protected int facing = -1;
        protected bool stunned;
        protected Vector2 squash = Vector2.one;
        private Vector3 visualBaseScale = Vector3.one;
        private float yaw = 240f, lastX;
        private float speedSmooth;

        /// <summary>What they look like (each rival defines its own).</summary>
        protected abstract FolkStyle Style { get; }
        protected abstract IEnumerator Brain();
        /// <summary>Lines for the phase banners.</summary>
        protected abstract string[] PhaseTexts { get; }

        protected override void Awake()
        {
            base.Awake();
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            if (visual != null) visualBaseScale = visual.localScale;
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Rig = FolkRig.Build(visual, Style, "Rival Rig");
            if (Rig != null)
            {
                Rig.Speed = () => speedSmooth;
                Rig.Air = () => transform.position.y > 0.15f;
                Rig.State = () =>
                {
                    if (Health.IsDead) return FolkAct.Hurt;
                    if (stunned) return FolkAct.Stunned;
                    return Enum.TryParse(Move, out FolkAct a) ? a : FolkAct.Idle;
                };
                Rig.Flare = () => Phase3 ? 0.7f : Phase2 ? 0.35f : 0f;
                GetComponent<HitFlash>()?.Refresh();
            }
            lastX = transform.position.x;
        }

        public override void BeginFight()
        {
            if (contactHitbox != null) contactHitbox.Activate();
            StartCoroutine(Brain());
        }

        // ================= Helpers for the moves =================

        protected float PlayerX => player != null ? player.position.x : 0f;
        protected float PlayerY => player != null ? player.position.y : 0f;
        protected float DistToPlayer => Mathf.Abs(PlayerX - transform.position.x);

        protected void FacePlayer()
        {
            if (player != null && Mathf.Abs(PlayerX - transform.position.x) > 0.05f) facing = PlayerX >= transform.position.x ? 1 : -1;
        }

        protected IEnumerator Pose(string move, float seconds)
        {
            Move = move;
            yield return new WaitForSeconds(seconds);
        }

        /// <summary>Walks toward the player until within 'range' (or out of time).</summary>
        protected IEnumerator Approach(float range, float speed, float maxTime = 2.5f)
        {
            Move = "Idle";
            for (float t = 0f; t < maxTime; t += Time.deltaTime)
            {
                FacePlayer();
                if (DistToPlayer <= range) yield break;
                Vector3 p = transform.position + Vector3.right * (facing * speed * Time.deltaTime);
                p.x = Mathf.Clamp(p.x, -wallLimit, wallLimit);
                transform.position = p;
                yield return null;
            }
        }

        /// <summary>A fast dash along the floor to x; 'hurts' = a strike zone rides along with them.</summary>
        protected IEnumerator DashTo(float x, float speed, bool hurts, Color hdr, float height = 1.6f)
        {
            x = Mathf.Clamp(x, -wallLimit, wallLimit);
            facing = x >= transform.position.x ? 1 : -1;
            BossZone zone = hurts ? BossKit.Zone((Vector2)transform.position + new Vector2(0f, height * 0.5f), new Vector2(1.4f, height), 0.01f, 5f, hdr, 1, 10f, transform, ZoneLook.Beam) : null;
            while ((x - transform.position.x) * facing > 0.01f)
            {
                transform.position += Vector3.right * (facing * speed * Time.deltaTime);
                if ((x - transform.position.x) * facing < 0f) transform.position = new Vector3(x, transform.position.y, 0f);
                yield return null;
            }
            if (zone != null) Destroy(zone.gameObject);
        }

        /// <summary>A jump arc to (x, y) in 'time' seconds.</summary>
        protected IEnumerator Leap(float x, float y, float height, float time)
        {
            x = Mathf.Clamp(x, -wallLimit, wallLimit);
            Vector3 from = transform.position, to = new Vector3(x, y, 0f);
            if (Mathf.Abs(x - from.x) > 0.05f) facing = x > from.x ? 1 : -1;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (4f * height * k * (1f - k));
                yield return null;
            }
            transform.position = to;
        }

        /// <summary>A telegraphed swing in front of them: windup pose + outline, then the strike.</summary>
        protected IEnumerator Swing(float reach, float height, float warn, Color hdr, string windup = "Windup", string strike = "Slash", int damage = 1)
        {
            FacePlayer();
            Move = windup;
            Vector2 c = (Vector2)transform.position + new Vector2(facing * (reach * 0.5f + 0.3f), height * 0.5f);
            BossKit.Zone(c, new Vector2(reach, height), warn, 0.16f, hdr, damage, 10f);
            yield return new WaitForSeconds(warn);
            Move = strike;
            squash = new Vector2(1.1f, 0.92f);
            transform.position += Vector3.right * (facing * 0.35f);
            Sfx.Play(SfxType.Swing, 0.5f, 0.8f);
            yield return new WaitForSeconds(0.22f);
        }

        /// <summary>
        /// A shot template made at runtime (no prefab): a glowing ball with a hitbox. Clone it with BossKit.Shot.
        /// reflectable = the J rush can hit it back (it then flies home and knocks its owner dizzy).
        /// </summary>
        protected Projectile MakeShotTemplate(string name, Color hdr, float radius, bool reflectable, float gravity, float lifetime = 4f)
        {
            var go = new GameObject(name + " (template)");
            go.SetActive(false);
            go.layer = BossKit.EnemyLayer;
            go.transform.SetParent(transform.parent, false);
            var circle = go.AddComponent<CircleCollider2D>();
            circle.radius = radius;
            circle.isTrigger = true;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var hit = go.AddComponent<Hitbox>();
            hit.Team = Team.Enemy;
            hit.Knockback = 7f;
            var p = go.AddComponent<Projectile>();
            MeshRenderer vis = RigKit.GlowPart("Visual", go.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * radius * 2f, hdr);
            RigKit.GlowPart("Core", vis.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.5f, new Color(3f, 3f, 3f));
            p.Configure(gravity, reflectable, radius, lifetime, false, vis);
            return p;
        }

        // ================= Getting hit =================

        protected virtual void OnDamaged(DamageInfo info)
        {
            Sfx.Play(SfxType.BossHit, 0.6f);
            ArenaCamera.Shake(0.2f, 0.15f);
            squash = new Vector2(1.12f, 0.9f);
            string[] p = PhaseTexts;
            CheckPhases(p[0], p[1], p[2], p[3]);
            if (info.Reflected && !stunned && !Health.IsDead) Stun(stunTime, "Dizzy! Hit them now!");
        }

        /// <summary>Interrupts whatever they're doing: dizzy for 'seconds', double damage.</summary>
        protected void Stun(float seconds, string toast)
        {
            StopAllCoroutines();
            StartCoroutine(StunRoutine(seconds, toast));
        }

        private IEnumerator StunRoutine(float seconds, string toast)
        {
            stunned = true;
            Move = "Idle";
            if (contactHitbox != null) contactHitbox.Deactivate();
            Health.DamageMultiplier = 2f;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            Sfx.Play(SfxType.Stun, 0.6f);
            if (!string.IsNullOrEmpty(toast)) Hud.Toast(toast, Hud.Gold);
            // Drop to the floor if they were in the air.
            Vector3 from = transform.position, to = new Vector3(from.x, 0f, 0f);
            for (float t = 0f; t < 0.25f && from.y > 0.01f; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, to, t / 0.25f); yield return null; }
            transform.position = to;
            OnStunStart();
            yield return new WaitForSeconds(Phase2 ? seconds * 0.8f : seconds);
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Health.DamageMultiplier = 1f;
            squash = new Vector2(0.85f, 1.2f);
            yield return new WaitForSeconds(0.3f);
            stunned = false;
            if (contactHitbox != null) contactHitbox.Activate();
            StartCoroutine(Brain());
        }

        protected virtual void OnStunStart() { }

        private void OnDied()
        {
            StopAllCoroutines();
            stunned = false;
            Move = "Hurt";
            if (contactHitbox != null) contactHitbox.Deactivate();
            if (hurtCollider != null) hurtCollider.enabled = false;
            if (dizzyStars != null) dizzyStars.SetActive(true);
            Health.DamageMultiplier = 1f;
            StartCoroutine(Defeated());
        }

        private IEnumerator Defeated()
        {
            Vector3 from = transform.position, to = new Vector3(from.x, 0f, 0f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { transform.position = Vector3.Lerp(from, to, t / 0.4f); yield return null; }
            transform.position = to;
            yield return new WaitForSeconds(0.8f);
            // A rival isn't destroyed: they kneel (the Pant pose) and stay to talk.
            if (dizzyStars != null) dizzyStars.SetActive(false);
            Move = "Pant";
            if (Rig != null) Rig.State = () => FolkAct.Pant;
        }

        // ================= Visual =================

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            if (visual == null || dt <= 0f) return;
            float x = transform.position.x;
            float speed = Mathf.Abs(x - lastX) / dt;
            lastX = x;
            speedSmooth = Mathf.Lerp(speedSmooth, Mathf.Min(speed, 12f), 1f - Mathf.Exp(-14f * dt));
            float targetYaw = facing > 0 ? 120f : 240f;
            yaw = Mathf.MoveTowards(yaw, targetYaw, 720f * dt);
            visual.localRotation = Quaternion.Euler(0f, yaw, 0f);
            squash = Vector2.Lerp(squash, Vector2.one, 10f * dt);
            visual.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z * squash.x);
        }
    }

    /// <summary>Steers a shot toward a target for a while (K-7's missiles), then lets it fly straight.</summary>
    public class ShotHoming : MonoBehaviour
    {
        public Transform Target;
        public float Seconds = 1f, DegreesPerSecond = 240f, Speed = 8f;
        private Projectile shot;
        private float age;

        private void Start() => shot = GetComponent<Projectile>();

        private void Update()
        {
            age += Time.deltaTime;
            if (shot == null || shot.Reflected || Target == null || age > Seconds) { enabled = false; return; }
            Vector2 want = ((Vector2)Target.position + Vector2.up * 0.9f - (Vector2)transform.position).normalized * Speed;
            shot.Velocity = Vector3.RotateTowards(shot.Velocity, want, DegreesPerSecond * Mathf.Deg2Rad * Time.deltaTime, 4f * Time.deltaTime);
        }
    }

    /// <summary>A glowing thing that flies out and back (Brakka's thrown hammer, Zephyra's wind blades) carrying a strike zone.</summary>
    public class Boomerang : MonoBehaviour
    {
        private Vector3 from, to;
        private float time, age;
        private bool back;
        private Transform spinner;

        public static Boomerang Throw(Vector3 from, Vector3 to, float seconds, bool comesBack, Color hdr, Vector2 size)
        {
            var go = new GameObject("Thrown");
            go.transform.position = from;
            var b = go.AddComponent<Boomerang>();
            b.from = from; b.to = to; b.time = seconds; b.back = comesBack;
            b.spinner = RigKit.Joint("Spin", go.transform, Vector3.zero);
            RigKit.GlowPart("Blade", b.spinner, PrimitiveType.Cube, Vector3.zero, new Vector3(size.x, size.y * 0.3f, 0.2f), hdr);
            RigKit.GlowPart("Blade", b.spinner, PrimitiveType.Cube, Vector3.zero, new Vector3(size.x * 0.3f, size.y, 0.2f), hdr);
            RigKit.GlowPart("Core", b.spinner, PrimitiveType.Sphere, Vector3.zero, Vector3.one * Mathf.Min(size.x, size.y) * 0.5f, new Color(3f, 3f, 3f));
            BossKit.Zone(from, size, 0.01f, seconds * (comesBack ? 2f : 1f) + 0.05f, hdr, 1, 9f, go.transform, ZoneLook.Burst);
            Sfx.Play(SfxType.Swing, 0.5f, 0.6f);
            return b;
        }

        private void Update()
        {
            age += Time.deltaTime;
            spinner.localRotation = Quaternion.Euler(0f, 0f, age * 900f);
            float total = back ? time * 2f : time;
            if (age >= total) { Destroy(gameObject); return; }
            float k = age < time ? age / time : 1f - (age - time) / time;
            transform.position = Vector3.Lerp(from, to, FxKit.EaseOut(Mathf.Clamp01(k)));
        }
    }
}

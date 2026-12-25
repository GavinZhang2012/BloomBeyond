using System.Collections;
using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Bosses
{
    /// <summary>
    /// The Mire Phantom's moves, shared by the real phantom and its shadow clones:
    ///   TeleportTo - glows cyan, shrinks away, reappears somewhere else
    ///   Spit       - glows cyan and swells, then fires one glowing bubble (slow or fast) at the player
    ///   Lunge      - glows RED and crouches, then dashes along the floor across the arena
    ///                (jump over it, or pogo off its head with Down + J)
    /// The "brain" (MirePhantom / the clone owner) decides the order. Every telegraph is a big, clear
    /// glow so the fight is hard but readable with placeholder art.
    /// </summary>
    public class PhantomBody : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Transform mouth;
        [Tooltip("Cyan glow shown before spits and teleports.")]
        [SerializeField] private Transform tellSpit;
        [Tooltip("Red glow shown before a lunge.")]
        [SerializeField] private Transform tellLunge;
        [SerializeField] private Hitbox contactHitbox;
        [SerializeField] private Collider2D hurtCollider;
        [SerializeField] private Projectile bubblePrefab;

        [Header("Tuning")]
        [SerializeField] private float slowFlight = 1.7f;
        [SerializeField] private float fastFlight = 0.95f;
        [SerializeField] private float lungeSpeed = 17f;
        [SerializeField] private float hover = 0.25f;

        /// <summary>Popped (a clone that was hit): its moves stop and it fires nothing more.</summary>
        public bool Dead { get; set; }
        public int Facing { get; private set; } = -1;
        public bool Lunging { get; private set; }
        public float SlowFlight => slowFlight;
        public float FastFlight => fastFlight;

        private Vector3 visualBaseScale = Vector3.one;
        private Vector2 squash = Vector2.one;
        private float yaw = 240f, appear = 1f;
        private Transform player;

        private string move = "Idle";
        /// <summary>Read by the rig: Idle, Spit (cyan tell), Lunge (red tell / dashing).</summary>
        public string Move => Lunging ? "Lunge" : move;
        [Tooltip("Swap the placeholder blob for the code-built hooded wraith rig.")]
        [SerializeField] private bool bossRig = true;

        private void Awake()
        {
            if (visual != null) visualBaseScale = visual.localScale;
            Tell(null, 0f);
            if (bossRig)
            {
                var rig = Rigs.PhantomRig.Build(visual, GetComponent<PhantomClone>() != null);
                if (rig != null)
                {
                    rig.Move = () => Move;
                    GetComponent<HitFlash>()?.Refresh();
                }
            }
        }

        private void Start()
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        public Transform Player => player;

        public void SetContact(bool on)
        {
            if (contactHitbox == null) return;
            if (on) contactHitbox.Activate(); else contactHitbox.Deactivate();
        }

        public void SetHurtable(bool on)
        {
            if (hurtCollider != null) hurtCollider.enabled = on;
        }

        /// <summary>Shows one telegraph glow (or none), pulsing at 'strength' (0-1).</summary>
        public void Tell(Transform which, float strength)
        {
            if (tellSpit != null) tellSpit.gameObject.SetActive(which == tellSpit && strength > 0f);
            if (tellLunge != null) tellLunge.gameObject.SetActive(which == tellLunge && strength > 0f);
            move = which == null || strength <= 0f ? "Idle" : which == tellLunge ? "Lunge" : "Spit";
            if (which != null && strength > 0f)
                which.localScale = Vector3.one * (1.2f + strength * 1.4f + Mathf.Sin(Time.time * 30f) * 0.12f);
        }

        public void FacePlayer()
        {
            if (player != null) Facing = player.position.x >= transform.position.x ? 1 : -1;
        }

        /// <summary>Instantly visible / invisible (used when clones split off or fade).</summary>
        public void SetShown(bool shown) => appear = shown ? 1f : 0f;

        // ================= Moves =================

        public IEnumerator TeleportTo(Vector3 to, float tellTime)
        {
            for (float t = 0f; t < tellTime; t += Time.deltaTime)
            {
                Tell(tellSpit, t / tellTime);
                yield return null;
            }
            Tell(null, 0f);
            SetContact(false);
            Sfx.Play(SfxType.Dash, 0.45f, 0.6f);
            for (float t = 0f; t < 0.15f; t += Time.deltaTime) { appear = 1f - t / 0.15f; yield return null; }
            appear = 0f;
            transform.position = to;
            FacePlayer();
            yield return new WaitForSeconds(0.1f);
            for (float t = 0f; t < 0.15f; t += Time.deltaTime) { appear = t / 0.15f; yield return null; }
            appear = 1f;
            squash = new Vector2(0.8f, 1.25f);
            SetContact(true);
        }

        public IEnumerator Spit(bool fast, float tellTime)
        {
            FacePlayer();
            for (float t = 0f; t < tellTime; t += Time.deltaTime)
            {
                Tell(tellSpit, t / tellTime);
                squash = Vector2.Lerp(Vector2.one, new Vector2(1.15f, 0.9f), t / tellTime);
                yield return null;
            }
            Tell(null, 0f);
            FireBubble(fast ? fastFlight : slowFlight);
            squash = new Vector2(0.85f, 1.2f);
        }

        public IEnumerator Lunge(float toX, float tellTime)
        {
            Facing = toX >= transform.position.x ? 1 : -1;
            for (float t = 0f; t < tellTime; t += Time.deltaTime)
            {
                Tell(tellLunge, t / tellTime);
                squash = new Vector2(1.3f, 0.7f);   // Crouches low: "here it comes".
                yield return null;
            }
            Tell(null, 0f);
            Lunging = true;
            Sfx.Play(SfxType.Dash, 0.6f, 0.8f);
            Vector3 p = transform.position;
            while (Mathf.Abs(toX - p.x) > 0.05f && !Dead)
            {
                p.x = Mathf.MoveTowards(p.x, toX, lungeSpeed * Time.deltaTime);
                transform.position = p;
                squash = new Vector2(1.35f, 0.8f);
                yield return null;
            }
            Lunging = false;
            ArenaCamera.Shake(0.2f, 0.15f);
            squash = new Vector2(0.8f, 1.2f);
            yield return new WaitForSeconds(0.25f);
        }

        private void FireBubble(float flightTime)
        {
            if (bubblePrefab == null || player == null || Dead || !gameObject.activeInHierarchy) return;
            Vector2 from = mouth != null ? (Vector2)mouth.position : (Vector2)transform.position + Vector2.up;
            Vector2 to = (Vector2)player.position + Vector2.up * 0.8f;
            float g = bubblePrefab.Gravity;
            float vx = (to.x - from.x) / flightTime;
            float vy = (to.y - from.y + 0.5f * g * flightTime * flightTime) / flightTime;
            Projectile bubble = Instantiate(bubblePrefab, from, Quaternion.identity);
            bubble.gameObject.SetActive(true);
            bubble.Launch(new Vector2(vx, vy), Team.Enemy, transform);
            Sfx.Play(SfxType.Spit, 0.5f, flightTime < 1.2f ? 1.3f : 0.9f);
        }

        /// <summary>Stops whatever move was running (the brain stops its coroutines too).</summary>
        public void Interrupt()
        {
            Tell(null, 0f);
            Lunging = false;
            appear = 1f;   // In case it was caught halfway through a teleport.
        }

        // ================= Looks =================

        private void Update()
        {
            if (visual == null) return;
            float dt = Time.deltaTime;
            yaw = Mathf.MoveTowards(yaw, Facing > 0 ? 120f : 240f, 900f * dt);
            squash = Vector2.Lerp(squash, Vector2.one, 10f * dt);
            float bob = Mathf.Sin(Time.time * 2.5f + transform.position.x) * 0.08f;
            visual.localRotation = Quaternion.Euler(0f, yaw, 0f);
            visual.localPosition = Vector3.up * (hover + bob);
            visual.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z * squash.x) * appear;
        }
    }
}

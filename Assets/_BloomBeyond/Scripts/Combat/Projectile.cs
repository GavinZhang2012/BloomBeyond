using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// A flying shot (the Marsh-Toad's glowing bubble, the Storm-Crow's notes, falling lava rocks).
    /// Moves itself (no physics body), pops on solid ground or when it hits someone. If 'reflectable',
    /// the player can hit it back: it then switches to the player's team and homes in on whoever fired it.
    /// </summary>
    [RequireComponent(typeof(Hitbox))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private bool reflectable = true;
        [SerializeField] private float gravity = 3f;
        [SerializeField] private float lifetime = 6f;
        [SerializeField] private float radius = 0.35f;
        [SerializeField] private float reflectSpeed = 15f;
        [Tooltip("How fast a reflected shot turns toward its owner (degrees per second).")]
        [SerializeField] private float homingDegrees = 540f;
        [SerializeField] private bool spin = true;
        [SerializeField] private Renderer visual;
        [SerializeField] private Material reflectedMaterial;
        [SerializeField] private GameObject popEffect;

        public Vector2 Velocity { get; set; }
        public float Gravity => gravity;
        public Team Team => hitbox.Team;
        public bool Reflected { get; private set; }
        public bool Reflectable => reflectable && !Reflected;

        private Hitbox hitbox;
        private Transform owner;
        private Collider2D ownerBody;
        private float dieAt;
        private float spawnTime;

        private bool pierce;

        private void Awake()
        {
            hitbox = GetComponent<Hitbox>();
            hitbox.HitHurtbox += _ => { if (!pierce) Pop(); };
        }

        /// <summary>
        /// Sets a shot up from code (the player's Seed Shots and Bloom Beam). Call before Launch.
        /// pierce = goes through enemies instead of popping on the first one (it still hits each only once).
        /// </summary>
        public void Configure(float shotGravity, bool canReflect, float shotRadius, float shotLifetime, bool goesThrough, Renderer wobbleVisual = null)
        {
            gravity = shotGravity;
            reflectable = canReflect;
            radius = shotRadius;
            lifetime = shotLifetime;
            pierce = goesThrough;
            spin = false;
            visual = wobbleVisual;
        }

        public void Launch(Vector2 velocity, Team team, Transform shooter)
        {
            Velocity = velocity;
            hitbox.Team = team;
            owner = shooter;
            Hurtbox hurt = shooter != null ? shooter.GetComponentInChildren<Hurtbox>() : null;
            ownerBody = hurt != null ? hurt.GetComponent<Collider2D>() : null;
            spawnTime = Time.time;
            dieAt = Time.time + lifetime;
            hitbox.Activate();
        }

        private Vector2 OwnerPoint => ownerBody != null && ownerBody.enabled
            ? (Vector2)ownerBody.bounds.center
            : owner != null ? (Vector2)owner.position + Vector2.up * 0.9f : (Vector2)transform.position - Velocity;

        private void Update()
        {
            if (!Reflected) Velocity += Vector2.down * (gravity * Time.deltaTime);
            else if (owner != null)
            {
                // Home in on the owner so moving bosses (the Storm-Crow) can still be hit.
                Vector2 want = (OwnerPoint - (Vector2)transform.position).normalized * reflectSpeed;
                Velocity = Vector3.RotateTowards(Velocity, want, homingDegrees * Mathf.Deg2Rad * Time.deltaTime, 0f);
            }
            transform.position += (Vector3)(Velocity * Time.deltaTime);
            if (spin) transform.Rotate(0f, 0f, 90f * Time.deltaTime);

            // A soft wobble makes it read as a bubble.
            float wobble = 1f + Mathf.Sin(Time.time * 12f) * 0.06f;
            if (visual != null) visual.transform.localScale = new Vector3(wobble, 1f / wobble, 1f) * (radius * 2f);

            bool grace = Time.time - spawnTime < 0.2f;   // Don't pop inside the mouth it came out of.
            if (Time.time > dieAt || (!grace && Physics2D.OverlapCircle(transform.position, radius * 0.8f, Layers.SolidMask)))
                Pop();
        }

        /// <summary>Hit it back! Returns false if it can't be reflected.</summary>
        public bool TryReflect(Team newTeam)
        {
            if (!Reflectable) return false;
            Reflected = true;
            hitbox.Team = newTeam;
            hitbox.MarksReflected = true;
            hitbox.ResetHits();

            Velocity = (OwnerPoint - (Vector2)transform.position).normalized * reflectSpeed;
            dieAt = Time.time + 3f;
            if (visual != null && reflectedMaterial != null) visual.sharedMaterial = reflectedMaterial;
            Sfx.Play(SfxType.Reflect, 0.6f);
            return true;
        }

        /// <summary>Fired once, just before the shot is destroyed (hit, wall, or out of time).</summary>
        public event System.Action<Projectile> Popped;
        private bool popped;

        public void Pop()
        {
            if (popped) return;
            popped = true;
            Popped?.Invoke(this);
            if (popEffect != null)
            {
                GameObject fx = Instantiate(popEffect, transform.position, Quaternion.identity);
                fx.SetActive(true);
                Destroy(fx, 1.5f);
            }
            Destroy(gameObject);
        }
    }
}

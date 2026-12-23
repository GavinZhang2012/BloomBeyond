using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// A tall wave that rolls along the floor (the Storm-Crow's musical shockwave, the Hollow Warden's slam).
    /// Too tall to jump over: DASH through it (the dash makes you invincible for a moment).
    /// It can't be hit back. Disappears at the arena edge.
    /// </summary>
    [RequireComponent(typeof(Hitbox))]
    public class Shockwave : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float pulseSpeed = 14f;

        private Hitbox hitbox;
        private float direction, speed, limitX;
        private Vector3 baseScale = Vector3.one;
        private float born;

        private void Awake()
        {
            hitbox = GetComponent<Hitbox>();
            if (visual != null) baseScale = visual.localScale;
        }

        /// <param name="dir">+1 = moves right, -1 = left.</param>
        /// <param name="limit">Disappears when |x| goes past this.</param>
        public void Launch(float dir, float moveSpeed, float limit, Team team = Team.Enemy)
        {
            direction = Mathf.Sign(dir);
            speed = moveSpeed;
            limitX = limit;
            hitbox.Team = team;
            hitbox.Activate();
            born = Time.time;
        }

        private void Update()
        {
            transform.position += Vector3.right * (direction * speed * Time.deltaTime);
            if (visual != null)
            {
                float grow = Mathf.Clamp01((Time.time - born) / 0.15f);   // Bursts out of the ground.
                float p = 1f + Mathf.Sin(Time.time * pulseSpeed) * 0.08f;
                visual.localScale = new Vector3(baseScale.x * p, baseScale.y * grow, baseScale.z * p);
            }
            if (Mathf.Abs(transform.position.x) > limitX) Destroy(gameObject);
        }
    }
}

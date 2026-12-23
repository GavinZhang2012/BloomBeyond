using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// Side-view camera. Two modes:
    ///   Arena (default): mostly still (the whole arena fits on screen), drifts a little toward the player.
    ///   Side-scroll: follows the player along a long level, kept between minX and maxX.
    /// Either way it shakes on big hits: ArenaCamera.Shake(strength, seconds) from anywhere.
    /// ArenaCamera.Lock(x) holds it still (an ambush), ArenaCamera.Unlock() lets it follow again.
    /// </summary>
    public class ArenaCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("How much of the player's sideways position the camera follows (0 = fixed). Arena mode only.")]
        [SerializeField, Range(0f, 1f)] private float follow = 0.15f;
        [SerializeField] private float maxOffset = 2f;
        [SerializeField] private float smoothing = 4f;

        [Header("Side-scroll levels")]
        [SerializeField] private bool sideScroll;
        [Tooltip("The camera's center never goes left of this...")]
        [SerializeField] private float minX = -1000f;
        [Tooltip("...or right of this.")]
        [SerializeField] private float maxX = 1000f;
        [Tooltip("Looks a little ahead of the player in the direction they face.")]
        [SerializeField] private float lookAhead = 1.5f;

        private static ArenaCamera instance;
        private Vector3 basePosition;
        private float offsetX, ahead;
        private float shakeStrength, shakeUntil, shakeDuration;
        private bool locked;
        private float lockX;

        private void Awake()
        {
            instance = this;
            basePosition = transform.position;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Shake(float strength, float seconds)
        {
            if (instance == null) return;
            instance.shakeStrength = Mathf.Max(strength, Time.unscaledTime < instance.shakeUntil ? instance.shakeStrength : 0f);
            instance.shakeDuration = seconds;
            instance.shakeUntil = Time.unscaledTime + seconds;
        }

        /// <summary>Holds the camera centered on x (an ambush lock-in).</summary>
        public static void Lock(float x)
        {
            if (instance == null) return;
            instance.locked = true;
            instance.lockX = x;
        }

        public static void Unlock()
        {
            if (instance != null) instance.locked = false;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-smoothing * dt);
            if (sideScroll)
            {
                float wanted = offsetX;
                if (locked) wanted = Mathf.Clamp(lockX, minX, maxX) - basePosition.x;
                else if (target != null)
                {
                    var player = target.GetComponent<PlayerController2D>();
                    float face = player != null ? player.Facing : 0f;
                    ahead = Mathf.Lerp(ahead, face * lookAhead, 1f - Mathf.Exp(-2f * dt));
                    wanted = Mathf.Clamp(target.position.x + ahead, minX, maxX) - basePosition.x;
                }
                offsetX = Mathf.Lerp(offsetX, wanted, locked ? k * 0.6f : k);
            }
            else if (target != null)
            {
                float wanted = Mathf.Clamp((target.position.x - basePosition.x) * follow, -maxOffset, maxOffset);
                offsetX = Mathf.Lerp(offsetX, wanted, k);
            }

            Vector3 shake = Vector3.zero;
            float left = shakeUntil - Time.unscaledTime;
            if (left > 0f)
            {
                float s = shakeStrength * (left / Mathf.Max(0.01f, shakeDuration));   // Fades out.
                float t = Time.unscaledTime * 35f;
                shake = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (2f * s);
            }
            transform.position = basePosition + new Vector3(offsetX, 0f, 0f) + shake;
        }
    }
}

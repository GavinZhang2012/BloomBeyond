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

        [Header("Zoom (bigger characters)")]
        [Tooltip("1 = the original framing (the whole arena on screen). Higher zooms in on the player: the camera then " +
                 "follows them, but never shows anything outside the original framing.")]
        [SerializeField, Range(1f, 2.5f)] private float zoom = 1.6f;
        [Tooltip("How high above the player's feet the zoomed camera centers.")]
        [SerializeField] private float zoomFocusHeight = 1.2f;

        private static ArenaCamera instance;
        private Camera cam;
        private float baseSize;
        private float zoomY;
        private bool zoomStarted;
        private Vector3 basePosition;
        private float offsetX, ahead;
        private float shakeStrength, shakeUntil, shakeDuration;
        private bool locked;
        private float lockX;

        private void Awake()
        {
            instance = this;
            basePosition = transform.position;
            cam = GetComponent<Camera>();
            if (cam != null) baseSize = cam.orthographic ? cam.orthographicSize : 0f;
        }

        /// <summary>Zoom level (1 = original framing). Can be changed while playing.</summary>
        public static float Zoom
        {
            get => instance != null ? instance.zoom : 1f;
            set { if (instance != null) instance.zoom = Mathf.Clamp(value, 1f, 2.5f); }
        }

        /// <summary>
        /// Zoomed in: the view (orthographic size / zoom) chases the player and stays inside the original framing.
        /// Returns the extra camera offset (x, y) relative to the unzoomed position.
        /// </summary>
        private Vector2 ZoomOffset(float dt, float wantedX)
        {
            if (cam == null || baseSize <= 0f) return Vector2.zero;
            float z = Mathf.Max(1f, zoom);
            // Arena fights: keep the boss on screen too. When the two are far apart, ease the zoom out so both fit.
            Transform foe = sideScroll ? null : Foe();
            if (foe != null && target != null)
            {
                float need = Mathf.Abs(foe.position.x - target.position.x) * 0.5f + 3f;   // Half-width that fits both + a margin.
                float needH = Mathf.Abs(foe.position.y + FoeTop - target.position.y) * 0.5f + 2f;   // Fliers: half-height for both.
                float fitZ = Mathf.Clamp(Mathf.Min(baseSize * cam.aspect / need, baseSize / needH), 1f, z);
                fightZ = Mathf.Lerp(fightZ <= 0f ? fitZ : fightZ, fitZ, 1f - Mathf.Exp(-3f * dt));
                z = fightZ;
            }
            else fightZ = 0f;
            cam.orthographicSize = baseSize / z;
            if (z <= 1.001f || target == null) { zoomStarted = false; return Vector2.zero; }

            float spareH = baseSize - baseSize / z;   // How far the small view can slide inside the original one.
            float spareW = spareH * cam.aspect;
            // Horizontal: center on the player (plus look-ahead), or between the player and the boss, within the original frame.
            float face = 0f;
            var player = target.GetComponent<PlayerController2D>();
            if (player != null) face = player.Facing;
            float focusX = foe != null ? (target.position.x + foe.position.x) * 0.5f : target.position.x + face * 0.8f;
            float x = Mathf.Clamp(focusX - (basePosition.x + wantedX), -spareW, spareW);
            // Vertical: keep the player a bit below center (or halfway up to a flying boss), within the frame.
            float focusY = foe != null ? Mathf.Max(target.position.y + zoomFocusHeight, (target.position.y + foe.position.y + FoeTop) * 0.5f) : target.position.y + zoomFocusHeight;
            float wantY = Mathf.Clamp(focusY - basePosition.y, -spareH, spareH);
            if (!zoomStarted) { zoomY = wantY; zoomX = x; zoomStarted = true; }
            float k = 1f - Mathf.Exp(-smoothing * 1.5f * dt);
            zoomY = Mathf.Lerp(zoomY, wantY, k);
            zoomX = Mathf.Lerp(zoomX, x, k);
            return new Vector2(zoomX, zoomY);
        }

        private float zoomX;
        private float fightZ;
        private Boss boss;
        private float bossLookAt = -1f;
        private const float FoeTop = 2f;   // Frame roughly the boss's body, not just its feet.

        /// <summary>The living boss in this scene (looked up now and then), or null.</summary>
        private Transform Foe()
        {
            if ((boss == null || boss.Health == null) && Time.unscaledTime >= bossLookAt)
            {
                boss = FindAnyObjectByType<Boss>();
                bossLookAt = Time.unscaledTime + 1f;
            }
            if (boss == null || boss.Health == null || boss.Health.IsDead || !boss.isActiveAndEnabled) return null;
            return boss.transform;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Accessibility: 0 = no camera shake or kick at all, 1 = full.</summary>
        public static float ShakeScale = 1f;

        [Header("Directional hit kick (a spring: snaps along the blow, overshoots once, settles)")]
        [SerializeField] private float kickStiffness = 650f;
        [SerializeField, Range(0.1f, 1f)] private float kickDamping = 0.42f;
        [SerializeField] private float maxKick = 0.6f;
        private Vector2 kick, kickVelocity, shakeAxis;

        public static void Shake(float strength, float seconds) => Shake(strength, seconds, Vector2.zero);

        /// <summary>Shake that leans along 'direction' (a sideways punch shakes mostly sideways). Zero = all around.</summary>
        public static void Shake(float strength, float seconds, Vector2 direction)
        {
            if (instance == null || ShakeScale <= 0f) return;
            bool stronger = Time.unscaledTime >= instance.shakeUntil || strength >= instance.shakeStrength;
            instance.shakeStrength = Mathf.Max(strength, Time.unscaledTime < instance.shakeUntil ? instance.shakeStrength : 0f);
            instance.shakeDuration = seconds;
            instance.shakeUntil = Time.unscaledTime + seconds;
            if (stronger) instance.shakeAxis = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.zero;
        }

        /// <summary>
        /// A directional camera punch: the view jolts 'amount' world units along the hit, springs back past
        /// center once and settles (~0.15 s, real time, so it plays through hit-stop).
        /// </summary>
        public static void Kick(Vector2 direction, float amount)
        {
            if (instance == null || ShakeScale <= 0f || direction.sqrMagnitude < 0.0001f) return;
            Vector2 add = direction.normalized * amount * ShakeScale;
            instance.kick = Vector2.ClampMagnitude(instance.kick + add, instance.maxKick);
            instance.kickVelocity = Vector2.zero;
        }

        /// <summary>Shake and kick are in world units: scale them down with the zoom so they feel the same on screen.</summary>
        private float ZoomShake => 1f / Mathf.Max(1f, zoom);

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
            if (left > 0f && ShakeScale > 0f)
            {
                float fade = left / Mathf.Max(0.01f, shakeDuration);
                float s = shakeStrength * fade * fade * ShakeScale;   // Squared: strong hits pop, then it calms fast.
                float t = Time.unscaledTime * 35f;
                Vector2 n = new Vector2(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f) * (2f * s);
                if (shakeAxis != Vector2.zero)
                {
                    // Directional: full strength along the blow, a third across it.
                    Vector2 across = new Vector2(-shakeAxis.y, shakeAxis.x);
                    n = shakeAxis * (n.x * 1.4f) + across * (n.y * 0.35f);
                }
                shake = n;
            }

            // Kick spring (semi-implicit Euler in small real-time steps, stable at any frame rate or time scale).
            float remaining = Mathf.Min(dt, 0.1f);
            float c = 2f * kickDamping * Mathf.Sqrt(kickStiffness);
            while (remaining > 0f && (kick.sqrMagnitude > 0.000001f || kickVelocity.sqrMagnitude > 0.0001f))
            {
                float step = Mathf.Min(remaining, 1f / 240f);
                remaining -= step;
                kickVelocity += (-kickStiffness * kick - c * kickVelocity) * step;
                kick += kickVelocity * step;
            }
            if (kick.sqrMagnitude <= 0.000001f && kickVelocity.sqrMagnitude <= 0.0001f) { kick = Vector2.zero; kickVelocity = Vector2.zero; }

            Vector2 zoomed = ZoomOffset(dt, offsetX);
            transform.position = basePosition + new Vector3(offsetX + zoomed.x, zoomed.y, 0f) + shake * ZoomShake + (Vector3)kick * ZoomShake;
        }
    }
}

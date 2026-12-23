using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// Side-view arena camera: mostly still (the whole arena fits on screen), drifts a little
    /// toward the player, and shakes on big hits. Call ArenaCamera.Shake(strength, seconds) from anywhere.
    /// </summary>
    public class ArenaCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("How much of the player's sideways position the camera follows (0 = fixed).")]
        [SerializeField, Range(0f, 1f)] private float follow = 0.15f;
        [SerializeField] private float maxOffset = 2f;
        [SerializeField] private float smoothing = 4f;

        private static ArenaCamera instance;
        private Vector3 basePosition;
        private float offsetX;
        private float shakeStrength, shakeUntil, shakeDuration;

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

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (target != null)
            {
                float wanted = Mathf.Clamp((target.position.x - basePosition.x) * follow, -maxOffset, maxOffset);
                offsetX = Mathf.Lerp(offsetX, wanted, 1f - Mathf.Exp(-smoothing * dt));
            }

            Vector3 shake = Vector3.zero;
            float left = shakeUntil - Time.unscaledTime;
            if (left > 0f)
            {
                float k = shakeStrength * (left / Mathf.Max(0.01f, shakeDuration));   // Fades out.
                float t = Time.unscaledTime * 35f;
                shake = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (2f * k);
            }
            transform.position = basePosition + new Vector3(offsetX, 0f, 0f) + shake;
        }
    }
}

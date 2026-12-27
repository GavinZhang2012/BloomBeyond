using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// Third-person camera that orbits the player: move the mouse to look around.
    /// When you stop steering it, it slowly swings back behind you while you run.
    /// It pulls in closer when a wall gets between it and the player (a sphere-cast).
    /// The mouse cursor is hidden and locked while playing, and freed in menus.
    /// </summary>
    public class OrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 7.5f;
        [SerializeField] private float height = 1.5f;
        [SerializeField] private float sensitivity = 3f;
        [SerializeField] private float minPitch = -15f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float startPitch = 18f;
        [SerializeField] private float followSmoothing = 12f;
        [SerializeField] private float autoFollow = 1.2f;
        [SerializeField] private LayerMask obstacles = ~0;

        private float yaw, pitch;
        private float idleTime;
        private Vector3 pivot;
        private float currentDistance;
        private ExplorePlayer player;

        private void Awake()
        {
            pitch = startPitch;
            currentDistance = distance;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                pivot = target.position + Vector3.up * height;
                player = target.GetComponent<ExplorePlayer>();
            }
        }

        public void SnapBehind(float newYaw)
        {
            yaw = newYaw;
            pitch = startPitch;
            if (target != null) pivot = target.position + Vector3.up * height;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime;
            GameFlow flow = GameFlow.Instance;
            bool menus = Hud.MenuOpen || (flow != null && flow.Paused);
            Cursor.lockState = menus ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = menus;

            if (!menus && (flow == null || !flow.InputLocked))
            {
                Vector2 look = InputHelper.LookDelta * sensitivity;
                if (look.sqrMagnitude > 0.0001f) idleTime = 0f; else idleTime += dt;
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);

                // Drift back behind the player when running and not steering the camera.
                if (player != null && idleTime > 1.2f)
                {
                    Vector3 v = player.Velocity;
                    v.y = 0f;
                    if (v.sqrMagnitude > 4f)
                    {
                        float behind = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                        yaw = Mathf.LerpAngle(yaw, behind,1f - Mathf.Exp(-autoFollow * 0.4f * dt));
                    }
                }
            }

            pivot = Vector3.Lerp(pivot, target.position + Vector3.up * height, 1f - Mathf.Exp(-followSmoothing * dt));
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rot * Vector3.back;

            // Don't go through walls: stop well in front of whatever is in the way. The decorative rock skins on cliff
            // walls stand up to ~0.7 m proud of the wall's collider, so keep the lens ~1 m off it (sphere 0.45 + 0.6),
            // or the camera ends up inside a skin and sees its inner (lava-glow) faces as a flat slab.
            float want = distance;
            if (Physics.SphereCast(pivot, 0.45f, back, out RaycastHit hit, distance, obstacles, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<ExplorePlayer>() == null)
                want = Mathf.Max(1.2f, hit.distance - 0.6f);
            currentDistance = want < currentDistance ? want : Mathf.Lerp(currentDistance, want, 1f - Mathf.Exp(-4f * dt));

            transform.position = pivot + back * currentDistance;
            transform.rotation = rot;
        }
    }
}

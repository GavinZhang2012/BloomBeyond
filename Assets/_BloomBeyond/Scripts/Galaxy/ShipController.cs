using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Galaxy
{
    /// <summary>
    /// Flying the ship around the galaxy map (seen from above).
    /// WASD thrusts in that screen direction, the ship turns to face where it's going and
    /// banks into turns. It drifts to a stop when you let go. Planets push it away gently,
    /// and it can't leave the edge of the map.
    /// </summary>
    public class ShipController : MonoBehaviour
    {
        [SerializeField] private float maxSpeed = 14f;
        [SerializeField] private float acceleration = 26f;
        [SerializeField] private float drag = 2.2f;
        [SerializeField] private float mapRadius = 46f;
        [SerializeField] private Transform visual;
        [SerializeField] private ParticleSystem thruster;
        [SerializeField] private Transform cameraTransform;

        public Vector3 Velocity { get; private set; }

        private float yaw, bank;
        private PlanetNode[] planets;
        private AudioSource engine;

        private void Start()
        {
            planets = FindObjectsByType<PlanetNode>();
            yaw = transform.eulerAngles.y;
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            // The engine hum: a seamless loop that rises in pitch and volume with speed.
            AudioClip hum = Sfx.Loop("engine");
            if (hum != null)
            {
                engine = gameObject.AddComponent<AudioSource>();
                engine.clip = hum;
                engine.loop = true;
                engine.spatialBlend = 0f;
                engine.volume = 0.12f;
                engine.Play();
            }
        }

        public void Place(Vector3 position, float facing)
        {
            transform.position = position;
            yaw = facing;
            Velocity = Vector3.zero;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            GameFlow flow = GameFlow.Instance;
            bool locked = flow != null && flow.InputLocked;
            bool menus = Hud.MenuOpen || (flow != null && flow.Paused);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = menus;

            Vector2 input = locked ? Vector2.zero : InputHelper.Move;
            Vector3 fwd = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 wish = Vector3.ClampMagnitude(fwd * input.y + right * input.x, 1f);

            Vector3 v = Velocity + wish * (acceleration * dt);
            v *= Mathf.Exp(-drag * dt * (wish.sqrMagnitude > 0.01f ? 0.35f : 1f));
            v = Vector3.ClampMagnitude(v, maxSpeed);

            // Planets are solid: slide around them.
            Vector3 p = transform.position + v * dt;
            if (planets != null)
                foreach (PlanetNode planet in planets)
                {
                    if (planet == null) continue;
                    Vector3 d = p - planet.transform.position;
                    d.y = 0f;
                    float min = planet.Radius + 1.2f;
                    if (d.sqrMagnitude < min * min && d.sqrMagnitude > 0.0001f)
                    {
                        p = planet.transform.position + d.normalized * min;
                        p.y = transform.position.y;
                        v -= Vector3.Project(v, d.normalized) * (Vector3.Dot(v, d) < 0f ? 1f : 0f);
                    }
                }
            Vector3 flat = new Vector3(p.x, 0f, p.z);
            if (flat.magnitude > mapRadius) { flat = flat.normalized * mapRadius; p.x = flat.x; p.z = flat.z; v *= 0.5f; }
            transform.position = p;
            Velocity = v;

            // Face the direction of travel, bank into turns.
            float turn = 0f;
            if (v.sqrMagnitude > 0.5f)
            {
                float want = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                float before = yaw;
                yaw = Mathf.MoveTowardsAngle(yaw, want, 260f * dt);
                turn = Mathf.DeltaAngle(before, yaw) / dt;
            }
            bank = Mathf.Lerp(bank, Mathf.Clamp(-turn * 0.15f, -35f, 35f), 1f - Mathf.Exp(-6f * dt));
            if (visual != null)
            {
                visual.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, bank);
                visual.localPosition = Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.15f);
            }

            if (thruster != null)
            {
                var emission = thruster.emission;
                emission.rateOverTime = 6f + 60f * (v.magnitude / maxSpeed);
            }
            if (engine != null)
            {
                float s01 = v.magnitude / maxSpeed;
                engine.pitch = Mathf.Lerp(engine.pitch, 0.8f + 0.55f * s01, 1f - Mathf.Exp(-4f * dt));
                engine.volume = Mathf.Lerp(engine.volume, (0.12f + 0.28f * s01) * Sfx.Volume, 1f - Mathf.Exp(-4f * dt));
            }
        }
    }
}

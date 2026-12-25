using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.Interaction;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// Quick self-cleaning 3D effects for the planet stages (the 2D fight FX are made for a side view):
    ///   Burst: a glowing ball that pops out and fades.   Ring: a flat shockwave ring that races outward.
    /// </summary>
    public class Fx3D : MonoBehaviour
    {
        private MeshRenderer r;
        private Color color;
        private float life, age, from, to;
        private bool ring;

        public static void Burst(Vector3 at, Color hdr, float size, float seconds) => Make(at, hdr, size * 0.3f, size, seconds, false);
        public static void Ring(Vector3 at, Color hdr, float radius, float seconds) => Make(at, hdr, 0.3f, radius * 2f, seconds, true);

        private static void Make(Vector3 at, Color hdr, float from, float to, float seconds, bool ring)
        {
            if (ImpactFx.CoreMaterial == null) return;
            var go = new GameObject(ring ? "FX Ring" : "FX Burst");
            go.transform.position = at;
            var fx = go.AddComponent<Fx3D>();
            fx.r = RigKit.GlowPart("Glow", go.transform, ring ? PrimitiveType.Cylinder : PrimitiveType.Sphere, Vector3.zero, Vector3.one, hdr);
            fx.color = hdr;
            fx.life = Mathf.Max(0.05f, seconds);
            fx.from = from;
            fx.to = to;
            fx.ring = ring;
            fx.Apply(0f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float k = age / life;
            if (k >= 1f) { Destroy(gameObject); return; }
            Apply(k);
        }

        private void Apply(float k)
        {
            float e = 1f - (1f - k) * (1f - k);
            float s = Mathf.Lerp(from, to, e);
            r.transform.localScale = ring ? new Vector3(s, 0.02f, s) : Vector3.one * s;
            FxKit.Tint(r, color * (1f - k) * (1f - k));
        }
    }

    /// <summary>The 3D hero's ki blast: flies straight, hits the first thing it touches (IHittable), bursts on walls.</summary>
    public class KiBolt3D : MonoBehaviour
    {
        private Vector3 velocity;
        private Transform owner;
        private float age;
        private MeshRenderer core;
        private LineRenderer trail;
        private readonly Vector3[] points = new Vector3[6];

        public static void Fire(Vector3 from, Vector3 velocity, Transform owner)
        {
            if (ImpactFx.CoreMaterial == null) return;
            var go = new GameObject("Ki Bolt");
            go.transform.position = from;
            var b = go.AddComponent<KiBolt3D>();
            b.velocity = velocity;
            b.owner = owner;
            b.core = RigKit.GlowPart("Core", go.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.32f, RigKit.RimBright * 1.6f);
            RigKit.GlowPart("Halo", go.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.55f, RigKit.RimDeep * 0.5f);
            b.trail = FxKit.Line("Trail", go.transform, b.points.Length);
            b.trail.useWorldSpace = true;
            b.trail.widthMultiplier = 0.22f;
            b.trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            FxKit.Tint(b.trail, RigKit.RimBright);
            for (int i = 0; i < b.points.Length; i++) b.points[i] = from;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age > 1.3f) { Pop(transform.position); return; }
            Vector3 step = velocity * dt;
            var hits = Physics.SphereCastAll(transform.position, 0.3f, velocity.normalized, step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            RaycastHit? first = null;
            foreach (RaycastHit h in hits)
            {
                if (owner != null && h.collider.transform.IsChildOf(owner)) continue;
                bool hittable = h.collider.GetComponentInParent<IHittable>() != null;
                if (h.collider.isTrigger && !hittable) continue;   // Checkpoints, zones, labels...
                if (h.distance < best) { best = h.distance; first = h; }
            }
            if (first.HasValue)
            {
                RaycastHit h = first.Value;
                var target = h.collider.GetComponentInParent<IHittable>();
                if (target != null)
                {
                    if (target is IStrikeable s) s.Strike(owner != null ? owner.position : transform.position, 1);
                    else target.Hit(owner != null ? owner.position : transform.position);
                    Sfx.Play(SfxType.Hit, 0.4f, 1.3f);
                }
                Pop(h.point == Vector3.zero ? transform.position : h.point);
                return;
            }
            transform.position += step;
            for (int i = points.Length - 1; i > 0; i--) points[i] = points[i - 1];
            points[0] = transform.position;
            trail.SetPositions(points);
            core.transform.localScale = Vector3.one * (0.3f + Mathf.Sin(age * 40f) * 0.04f);
        }

        private void Pop(Vector3 at)
        {
            Fx3D.Burst(at, RigKit.RimBright, 1.0f, 0.2f);
            Destroy(gameObject);
        }
    }
}

using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// The look of the player's Ki Blast / Bloom Beam: a white-hot core, a spinning energy-colored rim, a tapered
    /// ribbon trail, two crackling bolts whipping behind it, and a point light that lights up the arena as it flies.
    /// When the shot pops it leaves a small radial shockwave and lets the trail fade out instead of vanishing.
    ///   KiOrbFx.Attach(shotGameObject, projectile, direction, isBeam);
    /// </summary>
    public class KiOrbFx : MonoBehaviour
    {
        private Transform core;
        private LineRenderer rim;
        private LineRenderer[] bolts;
        private TrailRenderer trail;
        private Light glow;
        private Vector2 dir;
        private float size, nextJag, spin;
        private bool beam;

        public static KiOrbFx Attach(GameObject shot, Projectile projectile, Vector2 direction, bool isBeam)
        {
            if (ImpactFx.GlowMaterial == null) return null;
            var fx = shot.AddComponent<KiOrbFx>();
            fx.Build(direction, isBeam);
            if (projectile != null) projectile.Popped += fx.OnPopped;
            return fx;
        }

        private void Build(Vector2 direction, bool isBeam)
        {
            beam = isBeam;
            dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            size = beam ? 1f : 0.55f;

            // White-hot core, stretched a little along the flight (it's moving fast).
            var coreGo = new GameObject("Ki Core");
            coreGo.transform.SetParent(transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 0f, -0.3f);
            coreGo.AddComponent<MeshFilter>().sharedMesh = ImpactFx.SphereMesh;
            var mr = coreGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ImpactFx.CoreMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            FxKit.Tint(mr, ImpactFx.WhiteHot);
            core = coreGo.transform;

            rim = FxKit.Line("Ki Rim", transform, 20);
            rim.loop = true;
            rim.transform.localPosition = new Vector3(0f, 0f, -0.25f);
            FxKit.Tint(rim, ImpactFx.HotAccent);

            bolts = new LineRenderer[2];
            for (int i = 0; i < bolts.Length; i++)
            {
                bolts[i] = FxKit.Line("Crackle", transform, 7);
                bolts[i].transform.localPosition = new Vector3(0f, 0f, -0.2f);
                bolts[i].widthMultiplier = beam ? 0.07f : 0.04f;
                FxKit.Tint(bolts[i], i == 0 ? ImpactFx.HotAccent : ImpactFx.WhiteHot * 0.7f);
            }

            var trailGo = new GameObject("Ki Trail");
            trailGo.transform.SetParent(transform, false);
            trailGo.transform.localPosition = new Vector3(0f, 0f, -0.1f);
            trail = trailGo.AddComponent<TrailRenderer>();
            trail.sharedMaterial = ImpactFx.GlowMaterial;
            trail.time = beam ? 0.28f : 0.16f;
            trail.minVertexDistance = 0.05f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            trail.widthMultiplier = size * 0.9f;
            trail.numCapVertices = 4;
            trail.alignment = LineAlignment.View;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var g = new Gradient();
            Color a = Hue(ImpactFx.HotAccent);
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(a, 0.25f), new GradientColorKey(Hue(ImpactFx.Accent), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.3f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            FxKit.Tint(trail, new Color(2.4f, 2.4f, 2.4f, 1f));

            var lightGo = new GameObject("Ki Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, -1f);
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            glow.color = Hue(ImpactFx.HotAccent);
            glow.range = beam ? 5.5f : 3f;
            glow.intensity = beam ? 5f : 3f;

            Update();
        }

        private static Color Hue(Color c)
        {
            float m = Mathf.Max(c.r, Mathf.Max(c.g, Mathf.Max(c.b, 0.001f)));
            return new Color(c.r / m, c.g / m, c.b / m, 1f);
        }

        private void Update()
        {
            float t = Time.time;
            float pulse = 1f + Mathf.Sin(t * 40f) * 0.08f;
            core.localScale = new Vector3(size * 1.35f * pulse, size * pulse, size);
            core.localRotation = Quaternion.FromToRotation(Vector3.right, dir);

            spin += Time.deltaTime * 900f;
            float r = size * 0.75f * pulse;
            for (int i = 0; i < rim.positionCount; i++)
            {
                float a = (i / (float)rim.positionCount * 360f + spin) * Mathf.Deg2Rad;
                // A slightly squashed, wobbling ring: reads as spinning energy, not a flat disc.
                float wob = 1f + 0.12f * Mathf.Sin(a * 3f + t * 30f);
                rim.SetPosition(i, new Vector3(Mathf.Cos(a) * r * wob * 1.15f, Mathf.Sin(a) * r * wob, 0f));
            }
            rim.widthMultiplier = size * 0.14f;

            if (t >= nextJag)
            {
                nextJag = t + 1f / 40f;   // Re-jag 40 times a second: crackling.
                Vector2 back = -dir, side = new Vector2(-dir.y, dir.x);
                float len = beam ? 2.6f : 1.3f;
                foreach (LineRenderer b in bolts)
                {
                    int n = b.positionCount;
                    for (int i = 0; i < n; i++)
                    {
                        float k = i / (float)(n - 1);
                        float off = i == 0 ? 0f : Random.Range(-1f, 1f) * size * (0.25f + k * 0.6f);
                        b.SetPosition(i, back * (k * len) + side * off);
                    }
                }
            }
            glow.intensity = (beam ? 5f : 3f) * (0.85f + 0.15f * Mathf.PerlinNoise(t * 25f, 0.2f));
        }

        private void OnPopped(Projectile p)
        {
            // A small radial shockwave where it ended (bigger for the beam).
            ImpactFx.Spawn(transform.position, Vector2.zero, beam ? ImpactTier.Medium : ImpactTier.Light);
            // Let the ribbon fade out on its own instead of vanishing with the shot.
            if (trail != null)
            {
                trail.transform.SetParent(null, true);
                trail.emitting = false;
                trail.autodestruct = true;
            }
        }
    }
}

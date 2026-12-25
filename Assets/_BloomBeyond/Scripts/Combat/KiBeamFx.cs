using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// The look of the tapped K shot: a thin, fast ki BEAM instead of a ball. A white-hot core line with an
    /// electric-cyan sheath that stretches out behind the tip as it flies (so it reads as a streak of light),
    /// a crackle running along it, and a light. On popping, the streak snaps shut toward the tip and fades.
    ///   KiBeamFx.Attach(shotGameObject, projectile, direction, length);
    /// </summary>
    public class KiBeamFx : MonoBehaviour
    {
        private LineRenderer core, sheath, crackle;
        private Light glow;
        private Vector2 dir;
        private float maxLength, length, nextJag;
        private Vector3 origin;

        public static KiBeamFx Attach(GameObject shot, Projectile projectile, Vector2 direction, float length)
        {
            if (ImpactFx.GlowMaterial == null) return null;
            var fx = shot.AddComponent<KiBeamFx>();
            fx.dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            fx.maxLength = length;
            fx.Build();
            if (projectile != null) projectile.Popped += fx.OnPopped;
            return fx;
        }

        private void Build()
        {
            origin = transform.position;
            sheath = FxKit.Line("Beam Sheath", transform, 2);
            sheath.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 0.7f), new Keyframe(1f, 0.1f));
            sheath.widthMultiplier = 0.34f;
            sheath.numCapVertices = 4;
            FxKit.Tint(sheath, ImpactFx.HotAccent);

            core = FxKit.Line("Beam Core", transform, 2);
            core.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.25f));
            core.widthMultiplier = 0.13f;
            core.numCapVertices = 4;
            FxKit.Tint(core, ImpactFx.WhiteHot);

            crackle = FxKit.Line("Beam Crackle", transform, 8);
            crackle.widthMultiplier = 0.035f;
            FxKit.Tint(crackle, ImpactFx.HotAccent * 1.2f);

            foreach (LineRenderer l in new[] { sheath, core, crackle })
            {
                l.useWorldSpace = false;
                l.transform.localPosition = new Vector3(0f, 0f, -0.3f);
            }

            var lightGo = new GameObject("Beam Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, -1f);
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            float m = Mathf.Max(ImpactFx.HotAccent.r, Mathf.Max(ImpactFx.HotAccent.g, Mathf.Max(ImpactFx.HotAccent.b, 0.001f)));
            glow.color = new Color(ImpactFx.HotAccent.r / m, ImpactFx.HotAccent.g / m, ImpactFx.HotAccent.b / m);
            glow.range = 3.5f;
            glow.intensity = 4f;
            Update();
        }

        private void Update()
        {
            // The streak grows out of the hand to full length, then travels at that length.
            length = Mathf.Min(maxLength, Vector2.Distance(transform.position, origin) + 0.2f);
            Vector3 back = -(Vector3)dir * length;
            float shimmer = 1f + Mathf.Sin(Time.time * 60f) * 0.1f;
            sheath.SetPosition(0, Vector3.zero); sheath.SetPosition(1, back);
            core.SetPosition(0, (Vector3)dir * 0.05f); core.SetPosition(1, back * 0.85f);
            sheath.widthMultiplier = 0.34f * shimmer;

            if (Time.time >= nextJag)
            {
                nextJag = Time.time + 1f / 45f;
                Vector3 side = new Vector3(-dir.y, dir.x, 0f);
                int n = crackle.positionCount;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (float)(n - 1);
                    crackle.SetPosition(i, back * k + side * (i == 0 || i == n - 1 ? 0f : Random.Range(-0.12f, 0.12f)));
                }
            }
            glow.intensity = 4f * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 25f, 0.4f));
        }

        private void OnPopped(Projectile p)
        {
            ImpactFx.Spawn(transform.position, dir, ImpactTier.Light);
            // Leave the streak behind for a blink, collapsing toward where it hit.
            var ghost = new GameObject("Beam Fade");
            ghost.transform.position = transform.position;
            var fade = ghost.AddComponent<KiBeamFade>();
            fade.Init(core, sheath, (Vector3)dir * -length);
        }
    }

    /// <summary>The leftover streak of a popped ki beam: shrinks toward the impact and fades in a tenth of a second.</summary>
    public class KiBeamFade : MonoBehaviour
    {
        private LineRenderer core, sheath;
        private Vector3 back;
        private float age;
        private const float Life = 0.12f;

        public void Init(LineRenderer srcCore, LineRenderer srcSheath, Vector3 tail)
        {
            back = tail;
            core = Copy(srcCore);
            sheath = Copy(srcSheath);
        }

        private LineRenderer Copy(LineRenderer src)
        {
            LineRenderer l = FxKit.Line(src.name, transform, 2);
            l.useWorldSpace = false;
            l.transform.localPosition = new Vector3(0f, 0f, -0.3f);
            l.widthCurve = src.widthCurve;
            l.widthMultiplier = src.widthMultiplier;
            l.numCapVertices = src.numCapVertices;
            l.sharedMaterial = src.sharedMaterial;
            var block = new MaterialPropertyBlock();
            src.GetPropertyBlock(block);
            l.SetPropertyBlock(block);
            return l;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float k = Mathf.Clamp01(age / Life);
            foreach (LineRenderer l in new[] { sheath, core })
            {
                if (l == null) continue;
                l.SetPosition(0, Vector3.zero);
                l.SetPosition(1, back * (1f - k));
                l.widthMultiplier *= 0.85f;
            }
            if (k >= 1f) Destroy(gameObject);
        }
    }
}

using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>Small shared helpers for the code-built glow effects (tapered lines, HDR tint).</summary>
    public static class FxKit
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static MaterialPropertyBlock block;

        /// <summary>Pointed at both ends, fat in the middle: blades, flames, crescents.</summary>
        public static readonly AnimationCurve Taper = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 3f), new Keyframe(0.45f, 1f, 0f, 0f), new Keyframe(1f, 0f, -3f, 0f));

        /// <summary>Wide at the start, a sharp point at the end: flame tongues, comet tails.</summary>
        public static readonly AnimationCurve Tongue = new AnimationCurve(
            new Keyframe(0f, 0.85f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f, -1.6f, 0f));

        public static LineRenderer Line(string name, Transform parent, int points, Material material = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = points;
            line.sharedMaterial = material != null ? material : ImpactFx.GlowMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCapVertices = 0;
            line.alignment = LineAlignment.View;
            return line;
        }

        /// <summary>Sets the HDR color (and alpha) for one renderer without touching the shared material.</summary>
        public static void Tint(Renderer r, Color c)
        {
            if (r == null) return;
            if (ImpactFx.ReduceFlashing) { c.r *= 0.6f; c.g *= 0.6f; c.b *= 0.6f; }
            block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            block.SetColor(ColorId, c);
            r.SetPropertyBlock(block);
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        public static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }
    }

    /// <summary>
    /// A sharp anime crescent: a wide accent blade with a thin white-hot edge, drawn on in a blink, then it
    /// thins away. Runs on game time, so a hit-stop freezes it mid-air like an anime impact frame.
    ///   SlashArc.Swing(player, localCenter, radius, fromDeg, toDeg, width);   // follows the player
    ///   SlashArc.Cut(point, angleDeg, length);                               // a diagonal cut across a target
    /// </summary>
    public class SlashArc : MonoBehaviour
    {
        private const int Points = 18;
        private LineRenderer blade, edge;
        private float radius, from, to, width, drawAge, age;
        private const float DrawTime = 0.045f, FadeTime = 0.13f;

        public static SlashArc Swing(Transform parent, Vector2 localCenter, float radius, float fromDeg, float toDeg, float width)
        {
            if (ImpactFx.GlowMaterial == null) return null;
            var go = new GameObject("Slash Arc");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localCenter.x, localCenter.y, -0.6f);   // In front of the hero.
            var arc = go.AddComponent<SlashArc>();
            arc.Build(radius, fromDeg, toDeg, width);
            return arc;
        }

        /// <summary>A nearly straight, slightly curved cut through 'point' at 'angleDeg' (0 = horizontal).</summary>
        public static SlashArc Cut(Vector2 point, float angleDeg, float length, float width = 0.22f)
        {
            if (ImpactFx.GlowMaterial == null) return null;
            float r = length * 2.2f;                       // A big radius = a gentle curve.
            float a = angleDeg * Mathf.Deg2Rad;
            Vector2 normal = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
            Vector2 center = point - normal * r;           // The arc's middle passes through the point.
            float mid = (angleDeg + 90f);
            float half = length / r * Mathf.Rad2Deg * 0.5f;
            var go = new GameObject("Slash Cut");
            go.transform.position = new Vector3(center.x, center.y, -1f);
            var arc = go.AddComponent<SlashArc>();
            arc.Build(r, mid + half, mid - half, width);
            return arc;
        }

        private void Build(float r, float fromDeg, float toDeg, float w)
        {
            radius = r; from = fromDeg; to = toDeg; width = w;
            blade = FxKit.Line("Blade", transform, Points);
            blade.widthCurve = FxKit.Taper;
            FxKit.Tint(blade, ImpactFx.HotAccent);
            edge = FxKit.Line("Edge", transform, Points);
            edge.widthCurve = FxKit.Taper;
            edge.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            FxKit.Tint(edge, ImpactFx.WhiteHot);
            Tick(0f);
        }

        private void Update() => Tick(Time.deltaTime);

        private void Tick(float dt)
        {
            // The blade draws on in REAL time (so a hit-stop never freezes it half-drawn), then fades on game time
            // (so the finished crescent hangs in the freeze frame).
            drawAge += Time.unscaledDeltaTime;
            float draw = Mathf.Clamp01(drawAge / DrawTime);
            if (draw >= 1f) age += dt;
            float fade = Mathf.Clamp01(age / FadeTime);
            float end = Mathf.Lerp(from, to, FxKit.EaseOut(draw));
            float start = Mathf.Lerp(from, to, fade * 0.6f);   // The tail chases the tip as it fades.
            float r = radius * (1f + fade * 0.08f);
            for (int i = 0; i < Points; i++)
            {
                float a = Mathf.Lerp(start, end, i / (float)(Points - 1)) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                blade.SetPosition(i, p);
                // The white edge rides the outside of the crescent.
                edge.SetPosition(i, p * (1f + width * 0.25f / Mathf.Max(0.2f, r)));
            }
            float thin = 1f - fade;
            blade.widthMultiplier = width * thin;
            edge.widthMultiplier = width * 0.35f * thin;
            if (fade >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>A radial dust burst along the floor (heavy landings, an enemy going down). Game time.</summary>
    public class DustBurst : MonoBehaviour
    {
        private LineRenderer[] puffs;
        private Vector2[] pos, vel;
        private float[] size;
        private float age;
        private const float Life = 0.5f;
        private static readonly Color Dust = new Color(0.62f, 0.58f, 0.54f, 0.55f);

        public static void Spawn(Vector2 feet, float scale = 1f)
        {
            Material mat = ImpactFx.DustMaterial;
            if (mat == null) return;
            var go = new GameObject("Dust Burst");
            go.transform.position = new Vector3(feet.x, feet.y, -0.7f);
            var d = go.AddComponent<DustBurst>();
            int n = Mathf.RoundToInt(14 * scale);
            d.puffs = new LineRenderer[n];
            d.pos = new Vector2[n];
            d.vel = new Vector2[n];
            d.size = new float[n];
            for (int i = 0; i < n; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                LineRenderer l = FxKit.Line("Puff", go.transform, 2, mat);
                l.numCapVertices = 8;   // Round blobs.
                d.puffs[i] = l;
                d.pos[i] = new Vector2(side * Random.Range(0f, 0.3f), Random.Range(0f, 0.15f));
                d.vel[i] = new Vector2(side * Random.Range(4f, 11f) * scale, Random.Range(0.3f, 2.2f));
                d.size[i] = Random.Range(0.18f, 0.36f) * scale;
            }
            d.Update();
        }

        private void Update()
        {
            age += Time.deltaTime;
            float k = age / Life;
            if (k >= 1f) { Destroy(gameObject); return; }
            float drag = Mathf.Exp(-6f * Time.deltaTime);
            for (int i = 0; i < puffs.Length; i++)
            {
                vel[i] *= drag;
                pos[i] += vel[i] * Time.deltaTime;
                puffs[i].SetPosition(0, pos[i]);
                puffs[i].SetPosition(1, pos[i] - vel[i].normalized * size[i] * 0.6f);   // Smeared along its motion.
                puffs[i].widthMultiplier = size[i] * (1f + k * 1.6f);                  // Billows out...
                FxKit.Tint(puffs[i], FxKit.WithAlpha(Dust, Dust.a * (1f - k) * (1f - k)));   // ...and thins away.
            }
        }
    }

    /// <summary>
    /// The anime "impact frame": the whole screen flashes white for one frame, then the energy color for one
    /// frame. Capped at 3 per second (photosensitivity guideline) and skipped with ImpactFx.ReduceFlashing.
    /// </summary>
    public class ImpactFlash : MonoBehaviour
    {
        private static float[] recent = { -10f, -10f, -10f };
        private static Mesh quad;
        private MeshRenderer view;
        private int frame;

        public static void Play()
        {
            if (ImpactFx.ReduceFlashing || Camera.main == null || ImpactFx.GlowMaterial == null) return;
            float now = Time.unscaledTime;
            if (now - recent[0] < 1f) return;   // Oldest of the last three is under a second old: skip.
            recent[0] = recent[1]; recent[1] = recent[2]; recent[2] = now;

            if (quad == null)
            {
                GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
            }
            var go = new GameObject("Impact Flash");
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var f = go.AddComponent<ImpactFlash>();
            f.view = go.AddComponent<MeshRenderer>();
            f.view.sharedMaterial = ImpactFx.GlowMaterial;
            f.view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f.Place();
        }

        private void Place()
        {
            Camera cam = Camera.main;
            if (cam == null) { Destroy(gameObject); return; }
            float h = cam.orthographic ? cam.orthographicSize * 2f : 2f * (cam.nearClipPlane + 0.1f) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            transform.SetPositionAndRotation(cam.transform.position + cam.transform.forward * (cam.nearClipPlane + 0.1f), cam.transform.rotation);
            transform.localScale = new Vector3(h * cam.aspect * 1.1f, h * 1.1f, 1f);
            // Frame 1: white. Frame 2: the energy color, dimmer.
            FxKit.Tint(view, frame == 0 ? new Color(1f, 1f, 1f, 0.5f) : FxKit.WithAlpha(ImpactFx.HotAccent * 0.35f, 0.5f));
        }

        private void LateUpdate()
        {
            if (frame >= 2) { Destroy(gameObject); return; }
            Place();
            frame++;
        }
    }
}

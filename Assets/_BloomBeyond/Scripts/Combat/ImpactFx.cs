using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Combat
{
    /// <summary>How big a hit is. Picks the whole feedback bundle (VFX, hit-stop, shake) so the game stays proportional.</summary>
    public enum ImpactTier { Clank, Light, Medium, Heavy, Ultimate }

    /// <summary>The player's energy color: DBZ gold (Super Saiyan) or electric cyan.</summary>
    public enum EnergyColor { Gold, Cyan }

    /// <summary>
    /// One call per landed blow: VFX + hit-stop + directional shake + camera kick, all scaled by the tier.
    ///   HitFeedback.Play(point, Vector2.right * facing, ImpactTier.Medium);
    /// </summary>
    public static class HitFeedback
    {
        public static void Play(Vector2 point, Vector2 direction, ImpactTier tier, bool hitStop = true)
        {
            ImpactFx.Spawn(point, direction, tier);
            float stop, shake, shakeTime, kick;
            switch (tier)
            {
                case ImpactTier.Clank:  stop = BloomBeyond.Core.TimeControl.StopLight;    shake = 0.06f; shakeTime = 0.08f; kick = 0.05f; break;
                case ImpactTier.Light:  stop = BloomBeyond.Core.TimeControl.StopJab;      shake = 0.07f; shakeTime = 0.1f;  kick = 0.09f; break;
                case ImpactTier.Medium: stop = BloomBeyond.Core.TimeControl.StopFinisher; shake = 0.16f; shakeTime = 0.16f; kick = 0.2f;  break;
                case ImpactTier.Heavy:  stop = BloomBeyond.Core.TimeControl.StopSmash;    shake = 0.28f; shakeTime = 0.22f; kick = 0.32f; break;
                default:                stop = BloomBeyond.Core.TimeControl.StopUltimate; shake = 0.8f;  shakeTime = 0.45f; kick = 0f;    break;
            }
            if (hitStop) BloomBeyond.Core.TimeControl.HitStop(stop);
            ArenaCamera.Shake(shake, shakeTime, direction);
            if (kick > 0f) ArenaCamera.Kick(direction, kick);
        }
    }

    /// <summary>
    /// Sci-fi hit sparks: a white-hot core flash, an electric-cyan shock ring squashed along the hit,
    /// sparks that streak out in the hit direction (white-hot heads, cyan tails) and jagged cyan arcs
    /// that crackle around the contact point. Built from LineRenderers and one sphere in code (no assets).
    ///
    /// Timing: the flash, ring and arcs run on REAL time, so they pop during the hit-stop freeze; the sparks
    /// and the impact streak run on GAME time, so they burst outward the moment the freeze lets go.
    ///
    ///   ImpactFx.Spawn(point, direction, ImpactTier.Medium);
    ///   ImpactFx.ReduceFlashing = true;   // Accessibility: dimmer core, no arc flicker.
    /// </summary>
    public class ImpactFx : MonoBehaviour
    {
        /// <summary>Accessibility: a softer, dimmer flash and steady (non-flickering) arcs.</summary>
        public static bool ReduceFlashing;

        // Palette (HDR: values above 1 glow through the scenes' Bloom post-processing).
        // Keep ONE channel low on each accent: if every channel goes past 1 the tonemapper clips the hue to plain white.
        public static readonly Color WhiteHot = new Color(4f, 4.1f, 4.4f, 1f);

        /// <summary>The player's energy color (aura, slashes, sparks, ki). Set from PlayerCombat's Inspector.</summary>
        public static EnergyColor Energy { get; private set; }
        /// <summary>Bright accent (rings, inner flames).</summary>
        public static Color HotAccent { get; private set; }
        /// <summary>Deep accent (spark tails, outer flames).</summary>
        public static Color Accent { get; private set; }

        static ImpactFx() => SetEnergy(EnergyColor.Gold);

        public static void SetEnergy(EnergyColor color)
        {
            Energy = color;
            if (color == EnergyColor.Cyan)
            {
                HotAccent = new Color(0.45f, 2.3f, 3.4f, 1f);
                Accent = new Color(0.06f, 1.35f, 2.8f, 1f);
            }
            else
            {
                // Gold: keep green under ~1 on the deep tone, or it clips to flat yellow.
                HotAccent = new Color(2.4f, 1.6f, 0.45f, 1f);
                Accent = new Color(1.6f, 0.72f, 0.04f, 1f);
            }
        }


        private struct Spec
        {
            public float Core, CoreTime, Ring, RingTime, SparkSpeed, SparkLife, Cone, Streak;
            public int Sparks, Arcs, Spikes;
            public bool Colored;
        }

        private static Spec For(ImpactTier tier)
        {
            switch (tier)
            {
                case ImpactTier.Clank:    return new Spec { Core = 0.35f, CoreTime = 0.06f, Ring = 0f,   RingTime = 0f,    Sparks = 5,  SparkSpeed = 9f,  SparkLife = 0.12f, Cone = 70f, Arcs = 0, Streak = 0f,   Colored = false };
                case ImpactTier.Light:    return new Spec { Core = 0.55f, CoreTime = 0.07f, Ring = 0.8f, RingTime = 0.14f, Sparks = 6,  SparkSpeed = 13f, SparkLife = 0.13f, Cone = 35f, Arcs = 2, Streak = 0f,   Colored = true };
                case ImpactTier.Medium:   return new Spec { Core = 0.85f, CoreTime = 0.09f, Ring = 1.3f, RingTime = 0.18f, Sparks = 10, SparkSpeed = 17f, SparkLife = 0.16f, Cone = 30f, Arcs = 3, Streak = 2.4f, Colored = true };
                case ImpactTier.Heavy:    return new Spec { Core = 1.3f,  CoreTime = 0.12f, Ring = 2.1f, RingTime = 0.24f, Sparks = 18, SparkSpeed = 22f, SparkLife = 0.2f,  Cone = 28f, Arcs = 5, Streak = 4.2f, Colored = true, Spikes = 12 };
                default:                  return new Spec { Core = 1.9f,  CoreTime = 0.16f, Ring = 3.2f, RingTime = 0.3f,  Sparks = 28, SparkSpeed = 26f, SparkLife = 0.24f, Cone = 180f, Arcs = 7, Streak = 0f,  Colored = true, Spikes = 16 };
            }
        }

        private class Spark { public LineRenderer Line; public Vector2 Pos, Vel; public float Life, Age, Length, Width; }
        private class Arc { public LineRenderer Line; public float Angle, Length; }
        private class Spike { public LineRenderer Line; public Vector2 Axis; public float Length; }

        private const float FxZ = -0.9f;   // Toward the camera (it looks down +Z), so the sparks draw over the fighters.
        private const float ArcTime = 0.11f;
        private const float SpikeTime = 0.14f;

        private Spec spec;
        private Vector2 dir, perp;
        private Transform core;
        private MeshRenderer coreRenderer;
        private LineRenderer ring, streak, glintLong, glintShort;
        private readonly List<Spark> sparks = new List<Spark>();
        private readonly List<Arc> arcs = new List<Arc>();
        private readonly List<Spike> spikes = new List<Spike>();
        private float realAge, gameAge, nextJitter;
        private MaterialPropertyBlock block;

        private static Material lineMat, coreMat, dustMat;
        private static Mesh sphereMesh;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <param name="point">World contact point.</param>
        /// <param name="direction">Which way the blow travels (sparks fly this way). Zero = all around.</param>
        public static ImpactFx Spawn(Vector2 point, Vector2 direction, ImpactTier tier)
        {
            if (!EnsureMaterials()) return null;
            var go = new GameObject("Impact FX (" + tier + ")");
            go.transform.position = new Vector3(point.x, point.y, FxZ);
            var fx = go.AddComponent<ImpactFx>();
            fx.Build(direction, For(tier));
            return fx;
        }

        // ---------------------------------------------------------------- Build

        private void Build(Vector2 direction, Spec s)
        {
            spec = s;
            block = new MaterialPropertyBlock();
            dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            perp = new Vector2(-dir.y, dir.x);
            bool omni = direction.sqrMagnitude <= 0.0001f || s.Cone >= 180f;

            // White-hot core (a sphere reads as a disc through the orthographic camera).
            var coreGo = new GameObject("Core");
            coreGo.transform.SetParent(transform, false);
            coreGo.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
            coreRenderer = coreGo.AddComponent<MeshRenderer>();
            coreRenderer.sharedMaterial = coreMat;
            coreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            coreRenderer.receiveShadows = false;
            Tint(coreRenderer, ReduceFlashing ? WhiteHot * 0.35f : WhiteHot);
            core = coreGo.transform;
            core.localScale = Vector3.zero;

            // White-hot star glint: two tapered blades crossing at the contact point (long one along the hit).
            glintLong = NewGlint();
            glintShort = NewGlint();

            // Shock ring, squashed along the hit so it reads as a pressure front.
            if (s.Ring > 0f)
            {
                ring = NewLine("Ring", 33);
                ring.loop = true;
                Tint(ring, s.Colored ? HotAccent : WhiteHot);
            }

            // One long thin streak through the target: the "impact line" of a big anime hit.
            if (s.Streak > 0f && !omni)
            {
                streak = NewLine("Streak", 2);
                streak.numCapVertices = 4;
                streak.colorGradient = Fade(WhiteHot, s.Colored ? Accent : WhiteHot, 1f);
                Tint(streak, Color.white);
            }

            for (int i = 0; i < s.Sparks; i++)
            {
                float spread = omni ? Random.Range(0f, 360f) : Random.Range(-s.Cone, s.Cone) * (Random.value < 0.75f ? 0.6f : 1f);
                Vector2 v = Rotate(omni ? Vector2.right : dir, spread);
                if (!omni && i % 5 == 4) v = Rotate(-dir, Random.Range(-50f, 50f));   // A few kick back toward the attacker.
                var spark = new Spark
                {
                    Line = NewLine("Spark", 2),
                    Pos = Vector2.zero,
                    Vel = v * s.SparkSpeed * Random.Range(0.45f, 1.1f),
                    Life = s.SparkLife * Random.Range(0.7f, 1.25f),
                    Length = Random.Range(0.35f, 0.8f) * (s.SparkSpeed / 15f),
                    Width = Random.Range(0.06f, 0.11f) * (s.Core / 0.8f + 0.4f) * 0.7f,
                };
                spark.Line.colorGradient = Fade(WhiteHot, s.Colored ? Accent : new Color(2f, 2f, 2.2f, 1f), 1f);
                Tint(spark.Line, Color.white);
                sparks.Add(spark);
            }

            for (int i = 0; i < s.Arcs; i++)
            {
                float baseAngle = omni ? i * 360f / s.Arcs : Vector2.SignedAngle(Vector2.right, dir) + Random.Range(-75f, 75f);
                var arc = new Arc { Line = NewLine("Arc", 7), Angle = baseAngle, Length = s.Ring * Random.Range(0.3f, 0.55f) + 0.25f };
                arc.Line.widthMultiplier = 0.03f + s.Core * 0.012f;
                Tint(arc.Line, i % 2 == 0 ? HotAccent : Accent);
                arcs.Add(arc);
            }

            // Manga starburst: sharp spikes radiating out of a big hit (real time, so they hold through the freeze).
            for (int i = 0; i < s.Spikes; i++)
            {
                float a = (i + Random.Range(-0.3f, 0.3f)) / s.Spikes * Mathf.PI * 2f;
                var spike = new Spike { Line = NewLine("Spike", 3), Axis = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), Length = s.Ring * Random.Range(0.7f, 1.35f) };
                spike.Line.numCapVertices = 0;
                spike.Line.widthCurve = SpikeTaper;
                Tint(spike.Line, i % 3 == 0 ? HotAccent : WhiteHot * 0.7f);
                spikes.Add(spike);
            }

            Tick();   // Lay everything out before the first render.
        }

        private LineRenderer NewLine(string name, int points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = points;
            line.sharedMaterial = lineMat;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCapVertices = 2;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            return line;
        }

        // ---------------------------------------------------------------- Animate

        private void Update() => Tick();

        private void Tick()
        {
            float realDt = Time.unscaledDeltaTime, gameDt = Time.deltaTime;
            if (realAge > 0f || gameAge > 0f) { realAge += realDt; gameAge += gameDt; }
            else { realAge = 1e-5f; gameAge = 1e-5f; }   // First call (from Build): time zero.

            bool alive = false;

            // Core: snaps big, then collapses (ease-out).
            float kc = Mathf.Clamp01(realAge / spec.CoreTime);
            float pop = kc < 0.2f ? Mathf.Lerp(0.6f, 1.15f, kc / 0.2f) : Mathf.Lerp(1.15f, 0f, EaseOut((kc - 0.2f) / 0.8f));
            float coreSize = spec.Core * 0.42f * pop;   // A small hot pinpoint; the glint carries the size.
            core.localScale = new Vector3(coreSize, coreSize, 0.1f);
            // Glint: blades shoot out fast and stay long while they thin to nothing.
            float reach = spec.Core * Mathf.Lerp(0.5f, 1f, EaseOut(kc * 2.5f));
            float thin = spec.Core * 0.2f * (1f - EaseOut(kc));
            LayGlint(glintLong, dir, reach * 2.6f, thin);
            LayGlint(glintShort, perp, reach * 1.2f, thin * 0.75f);
            if (kc < 1f) alive = true;
            else if (core.gameObject.activeSelf) { core.gameObject.SetActive(false); glintLong.enabled = false; glintShort.enabled = false; }

            if (ring != null)
            {
                float kr = Mathf.Clamp01(realAge / spec.RingTime);
                float r = Mathf.Lerp(0.15f, spec.Ring, EaseOut(kr));
                ring.widthMultiplier = Mathf.Lerp(0.16f, 0f, kr) * (0.6f + spec.Core * 0.5f);
                int n = ring.positionCount;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f;
                    Vector2 p = dir * (Mathf.Cos(a) * r * 0.55f) + perp * (Mathf.Sin(a) * r);   // Flattened along the hit.
                    ring.SetPosition(i, p);
                }
                if (kr < 1f) alive = true; else ring.enabled = false;
            }

            if (streak != null)
            {
                float ks = Mathf.Clamp01(gameAge / 0.16f);
                float len = spec.Streak * (0.6f + 0.4f * EaseOut(ks));
                streak.SetPosition(0, -dir * len * 0.35f);
                streak.SetPosition(1, dir * len);
                streak.widthMultiplier = Mathf.Lerp(0.14f, 0f, EaseOut(ks)) * (spec.Core / 1.3f + 0.3f);
                if (ks < 1f) alive = true; else streak.enabled = false;
            }

            foreach (Spark s in sparks)
            {
                if (!s.Line.enabled) continue;
                s.Age += gameDt;
                float k = s.Age / s.Life;
                if (k >= 1f) { s.Line.enabled = false; continue; }
                alive = true;
                s.Vel *= Mathf.Exp(-7f * gameDt);   // Drag: fast out, then they hang and die.
                s.Pos += s.Vel * gameDt;
                float speed = s.Vel.magnitude;
                Vector2 tail = s.Pos - (speed > 0.01f ? s.Vel / speed : dir) * s.Length * Mathf.Clamp(speed / spec.SparkSpeed, 0.15f, 1f);
                s.Line.SetPosition(0, s.Pos);
                s.Line.SetPosition(1, tail);
                s.Line.widthMultiplier = s.Width * (1f - k * k);
            }

            if (arcs.Count > 0)
            {
                bool arcsOn = realAge < ArcTime;
                if (arcsOn)
                {
                    alive = true;
                    // Re-jag the bolts ~45 times a second: a shape crackle, not a strobe.
                    if (realAge >= nextJitter)
                    {
                        nextJitter = realAge + 1f / 45f;
                        foreach (Arc arc in arcs) Jag(arc);
                    }
                    float fade = 1f - realAge / ArcTime;
                    foreach (Arc arc in arcs)
                    {
                        if (!ReduceFlashing) arc.Line.enabled = Random.value > 0.18f;
                        arc.Line.widthMultiplier = (0.03f + spec.Core * 0.012f) * (0.4f + 0.6f * fade);
                    }
                }
                else foreach (Arc arc in arcs) arc.Line.enabled = false;
            }

            if (spikes.Count > 0)
            {
                float kk = realAge / SpikeTime;
                if (kk < 1f)
                {
                    alive = true;
                    float inner = spec.Core * 0.35f;
                    foreach (Spike sp in spikes)
                    {
                        float outer = inner + sp.Length * EaseOut(kk * 3f);   // Shoots out in the first third...
                        float start = inner + sp.Length * 0.55f * EaseOut(kk);  // ...then the base chases the tip.
                        sp.Line.SetPosition(0, sp.Axis * start);
                        sp.Line.SetPosition(1, sp.Axis * Mathf.Lerp(start, outer, 0.3f));
                        sp.Line.SetPosition(2, sp.Axis * outer);
                        sp.Line.widthMultiplier = (0.12f + spec.Core * 0.06f) * (1f - kk);
                    }
                }
                else
                {
                    foreach (Spike sp in spikes) sp.Line.enabled = false;
                    spikes.Clear();
                }
            }

            if (!alive) Destroy(gameObject);
        }

        private static readonly AnimationCurve SpikeTaper = new AnimationCurve(
            new Keyframe(0f, 0.15f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f));

        /// <summary>
        /// The big-moment bundle (L landing, an enemy going down): starburst impact, a radial dust burst along the
        /// floor and a 2-frame screen flash. Pair it with a hit-stop (HitFeedback does that).
        /// </summary>
        public static void Smash(Vector2 point, float groundY, float size = 1f)
        {
            DustBurst.Spawn(new Vector2(point.x, groundY), size);
            ImpactFlash.Play();
        }

        /// <summary>Soft (alpha-blended, not glowing) material for dust.</summary>
        public static Material DustMaterial => EnsureMaterials() ? dustMat : null;
        /// <summary>Additive material for solid glowing meshes (orb cores).</summary>
        public static Material CoreMaterial => EnsureMaterials() ? coreMat : null;
        public static Mesh SphereMesh => EnsureMaterials() ? sphereMesh : null;

        private static readonly AnimationCurve Taper = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 4f), new Keyframe(0.5f, 1f, 0f, 0f), new Keyframe(1f, 0f, -4f, 0f));

        private LineRenderer NewGlint()
        {
            LineRenderer g = NewLine("Glint", 3);
            g.numCapVertices = 0;
            g.widthCurve = Taper;   // Pointed at both ends: a sleek star blade, not a blob.
            Tint(g, ReduceFlashing ? WhiteHot * 0.4f : WhiteHot);
            return g;
        }

        private static void LayGlint(LineRenderer g, Vector2 axis, float length, float width)
        {
            g.SetPosition(0, -axis * length * 0.5f);
            g.SetPosition(1, Vector3.zero);
            g.SetPosition(2, axis * length * 0.5f);
            g.widthMultiplier = width;
        }

        private void Jag(Arc arc)
        {
            int n = arc.Line.positionCount;
            float a = (arc.Angle + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
            Vector2 along = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 side = new Vector2(-along.y, along.x);
            float start = spec.Core * 0.25f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float wobble = (i == 0 || i == n - 1) ? 0f : Random.Range(-1f, 1f) * arc.Length * 0.16f;
                arc.Line.SetPosition(i, along * (start + t * arc.Length) + side * wobble);
            }
        }

        // ---------------------------------------------------------------- Helpers

        private static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>Head color to tail color, fading out at the tail (vertex colors: used by the Particles shader).</summary>
        private static Gradient Fade(Color head, Color tail, float alpha)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Normalized(head), 0f), new GradientColorKey(Normalized(tail), 1f) },
                new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // Gradients can't hold HDR, so they carry hue; the intensity comes from the material's base color.
        private static Color Normalized(Color c)
        {
            float m = Mathf.Max(c.r, Mathf.Max(c.g, Mathf.Max(c.b, 1f)));
            return new Color(c.r / m, c.g / m, c.b / m, 1f);
        }

        private void Tint(Renderer r, Color hdr)
        {
            // Lines with a gradient get a strong base so white-hot heads still bloom; flat lines get their own color.
            Color c = hdr == Color.white ? new Color(2.4f, 2.45f, 2.6f, 1f) : hdr;
            if (ReduceFlashing) c *= 0.6f;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            block.SetColor(ColorId, c);
            r.SetPropertyBlock(block);
        }

        private static bool EnsureMaterials()
        {
            if (lineMat != null && coreMat != null && dustMat != null && sphereMesh != null) return true;
            if (sphereMesh == null)
            {
                GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphereMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
            }
            // URP Particles/Unlit (already used by the FX_ materials, so it's in builds): additive, vertex colors.
            Shader particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader shader = particles != null ? particles : unlit;
            if (shader == null) return false;
            lineMat = Additive(new Material(shader) { name = "Impact Line (runtime)" });
            coreMat = Additive(new Material(shader) { name = "Impact Core (runtime)" });
            dustMat = Additive(new Material(shader) { name = "Impact Dust (runtime)" });
            dustMat.SetFloat("_Blend", 0f);   // Plain alpha blend: dust darkens/softens instead of glowing.
            dustMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            dustMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 10;   // Under the glow.
            return true;
        }

        /// <summary>The shared additive glow material (for other FX that want the same look).</summary>
        public static Material GlowMaterial => EnsureMaterials() ? lineMat : null;

        private static Material Additive(Material m)
        {
            m.SetFloat("_Surface", 1f);   // Transparent.
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);   // Additive.
            // SrcAlpha + One: additive glow, and the gradient's alpha still fades the spark tails.
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 50;
            return m;
        }
    }
}

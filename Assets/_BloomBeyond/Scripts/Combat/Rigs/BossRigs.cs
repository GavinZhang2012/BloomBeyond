using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Combat.Rigs
{
    /// <summary>
    /// Shared bits for the boss rigs: angle easing, a breathing helper and the glow-list pulse.
    /// Every boss rig is built at runtime under the boss's "Visual" (which the boss script already turns,
    /// squashes and flips), hides the old placeholder and only READS the boss's state through Func hooks.
    /// </summary>
    public abstract class BossRigBase : MonoBehaviour
    {
        /// <summary>The boss's current move ("Idle", "Spit", "Tongue", "Slam"...).</summary>
        public Func<string> Move;
        public Func<bool> Stunned;
        protected readonly List<(MeshRenderer r, Color c)> glows = new List<(MeshRenderer, Color)>();
        protected float seed;
        protected float pulseBoost;

        protected string M => Move != null ? Move() ?? "Idle" : "Idle";
        protected bool Dizzy => Stunned != null && Stunned();

        protected MeshRenderer G(string n, Transform p, PrimitiveType t, Vector3 pos, Vector3 size, Color hdr, Vector3 euler = default)
        {
            MeshRenderer r = RigKit.GlowPart(n, p, t, pos, size, hdr, euler);
            glows.Add((r, hdr));
            return r;
        }

        protected static MeshRenderer P(string n, Transform p, PrimitiveType t, Vector3 pos, Vector3 size, Material m, Vector3 euler = default, float rim = 0f, Color rimColor = default)
            => RigKit.Part(n, p, t, pos, size, m, euler, rim, rimColor);

        protected static float Ease(float cur, float target, float speed) => Mathf.Lerp(cur, target, 1f - Mathf.Exp(-speed * Time.deltaTime));

        protected void PulseGlows(float speed = 2.4f, float amount = 0.15f)
        {
            float k = 1f - amount + amount * Mathf.Sin((Time.time + seed) * speed) + pulseBoost;
            foreach (var (r, c) in glows) if (r != null) FxKit.Tint(r, c * k);
        }

        protected static T Make<T>(Transform visual, string name, params string[] keep) where T : BossRigBase
        {
            if (visual == null || ImpactFx.GlowMaterial == null) return null;
            RigKit.HideOld(visual, keep);
            var go = new GameObject(name);
            go.transform.SetParent(visual, false);
            var rig = go.AddComponent<T>();
            rig.seed = UnityEngine.Random.value * 10f;
            return rig;
        }

        protected static readonly PrimitiveType S = PrimitiveType.Sphere, C = PrimitiveType.Capsule, B = PrimitiveType.Cube, Y = PrimitiveType.Cylinder;
    }

    // =====================================================================================================
    /// <summary>
    /// THE MARSH-TOAD BANDIT, KING GROGG: a huge warty bandit boss in a red mask and a feathered bandit hat,
    /// a leather bandolier over his pale belly, gold earrings and a NET SACK OF THE LANTERNS HE STOLE glowing on
    /// his back. A glowing throat sac swells before every spit, his jaw drops for the tongue lash, and his big
    /// three-fingered hands swing with every move.
    /// </summary>
    public class ToadBossRig : BossRigBase
    {
        public Func<float> Sac;   // 1 = normal, ~1.9 = about to spit.
        private Transform jaw, sac, armL, armR, elL, elR, legL, legR, hat, tongue, sackT;
        private MeshRenderer sacGlow, tongueGlow;
        private float jawA, armLA, armRA, elLA, elRA, legA, tongueLen;

        public static ToadBossRig Build(Transform visual)
        {
            var rig = Make<ToadBossRig>(visual, "Toad King Rig");
            rig?.Assemble();
            return rig;
        }

        private void Assemble()
        {
            Color rimC = new Color(0.4f, 2.2f, 1.2f);
            Material skin = RigKit.Lit(new Color(0.32f, 0.5f, 0.22f), 0.05f, 0.55f);
            Material wart = RigKit.Lit(new Color(0.24f, 0.38f, 0.16f), 0.05f, 0.4f);
            Material belly = RigKit.Lit(new Color(0.88f, 0.84f, 0.6f), 0f, 0.4f);
            Material leather = RigKit.Lit(new Color(0.36f, 0.22f, 0.12f), 0.1f, 0.35f);
            Material red = RigKit.Lit(new Color(0.75f, 0.12f, 0.12f), 0f, 0.35f);
            Material gold = RigKit.Lit(new Color(1f, 0.78f, 0.3f), 0.9f, 0.8f);
            Material dark = RigKit.Lit(new Color(0.05f, 0.05f, 0.06f), 0f, 0.6f);
            Material hatMat = RigKit.Lit(new Color(0.18f, 0.12f, 0.1f), 0.1f, 0.3f);
            Transform t = transform;

            P("Body", t, S, new Vector3(0f, 0.85f, 0f), new Vector3(2.0f, 1.45f, 1.7f), skin, default, 0.02f, rimC);
            P("Belly", t, S, new Vector3(0f, 0.72f, 0.42f), new Vector3(1.45f, 1.05f, 1.0f), belly);
            P("Bandolier", t, B, new Vector3(0f, 0.85f, 0.83f), new Vector3(0.2f, 1.25f, 0.08f), leather, new Vector3(0f, 0f, 35f));
            for (int i = 0; i < 4; i++) G("Bandolier Gem", t, S, new Vector3(-0.27f + i * 0.17f, 0.5f + i * 0.24f, 0.88f), Vector3.one * 0.08f, new Color(0.6f, 2.6f, 1.4f));
            P("Belt", t, Y, new Vector3(0f, 0.38f, 0f), new Vector3(1.75f, 0.08f, 1.5f), leather);
            P("Belt Buckle", t, B, new Vector3(0f, 0.38f, 0.76f), new Vector3(0.26f, 0.2f, 0.05f), gold);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.8f + 0.3f;
                P("Wart", t, S, new Vector3(Mathf.Cos(a) * 0.85f, 1.1f + Mathf.Sin(a * 2f) * 0.25f, -0.3f + Mathf.Sin(a) * 0.4f), Vector3.one * (0.14f + (i % 3) * 0.04f), wart);
            }

            // Head is the top of the body: eye domes, mask, jaw.
            for (int s = -1; s <= 1; s += 2)
            {
                P("Eye Dome", t, S, new Vector3(0.48f * s, 1.55f, 0.45f), Vector3.one * 0.48f, skin, default, 0.02f, rimC);
                G("Eye", t, S, new Vector3(0.5f * s, 1.6f, 0.66f), new Vector3(0.3f, 0.28f, 0.12f), new Color(3f, 2.2f, 0.3f));
                P("Pupil", t, B, new Vector3(0.5f * s, 1.6f, 0.73f), new Vector3(0.05f, 0.22f, 0.02f), dark);
                P("Earring", t, Y, new Vector3(0.98f * s, 1.05f, 0.25f), new Vector3(0.16f, 0.02f, 0.16f), gold, new Vector3(0f, 0f, 90f));
            }
            P("Bandit Mask", t, B, new Vector3(0f, 1.6f, 0.52f), new Vector3(1.4f, 0.2f, 0.42f), red);
            for (int s = -1; s <= 1; s += 2) P("Mask Tail", t, B, new Vector3(0.35f * s, 1.55f, -0.6f), new Vector3(0.12f, 0.45f, 0.04f), red, new Vector3(-30f, 0f, 25f * s));
            P("Upper Lip", t, B, new Vector3(0f, 1.18f, 0.8f), new Vector3(1.3f, 0.08f, 0.12f), dark);
            jaw = RigKit.Joint("Jaw", t, new Vector3(0f, 1.15f, 0.3f));
            P("Lower Jaw", jaw, S, new Vector3(0f, -0.08f, 0.32f), new Vector3(1.4f, 0.32f, 0.7f), skin);
            P("Mouth Inside", jaw, S, new Vector3(0f, 0.0f, 0.42f), new Vector3(1.1f, 0.12f, 0.5f), RigKit.Lit(new Color(0.5f, 0.1f, 0.15f), 0f, 0.5f));
            tongue = RigKit.Joint("Tongue", jaw, new Vector3(0f, 0.02f, 0.5f));
            tongueGlow = RigKit.GlowPart("Tongue", tongue, C, new Vector3(0f, 0f, 0.5f), new Vector3(0.28f, 0.5f, 0.2f), new Color(2.8f, 0.7f, 1.2f), new Vector3(90f, 0f, 0f));
            G("Tongue Tip", tongue, S, new Vector3(0f, 0f, 1f), Vector3.one * 0.36f, new Color(3f, 1.2f, 1.6f));
            tongue.gameObject.SetActive(false);

            sac = RigKit.Joint("Throat Sac", t, new Vector3(0f, 0.95f, 0.78f));
            sacGlow = RigKit.GlowPart("Sac", sac, S, Vector3.zero, new Vector3(0.75f, 0.55f, 0.45f), new Color(0.5f, 2.2f, 1.6f));
            var light = new GameObject("Sac Light").AddComponent<Light>();
            light.transform.SetParent(sac, false);
            light.transform.localPosition = Vector3.forward * 0.6f;
            light.type = LightType.Point; light.color = new Color(0.5f, 1f, 0.8f); light.range = 4f; light.intensity = 1.4f;

            // Bandit hat with a plume.
            hat = RigKit.Joint("Hat", t, new Vector3(0f, 1.85f, -0.05f));
            P("Brim", hat, Y, Vector3.zero, new Vector3(1.6f, 0.04f, 1.3f), hatMat, new Vector3(-8f, 0f, 0f));
            P("Crown", hat, Y, new Vector3(0f, 0.2f, -0.05f), new Vector3(0.8f, 0.2f, 0.7f), hatMat);
            P("Band", hat, Y, new Vector3(0f, 0.08f, -0.05f), new Vector3(0.82f, 0.05f, 0.72f), red);
            for (int i = 0; i < 3; i++) P("Plume", hat, C, new Vector3(0.3f, 0.35f + i * 0.08f, -0.25f - i * 0.12f), new Vector3(0.1f, 0.35f, 0.06f), RigKit.Lit(new Color(0.95f, 0.85f, 0.3f), 0f, 0.4f), new Vector3(-55f - i * 12f, 0f, -15f));

            // Sack of stolen lanterns on his back.
            sackT = RigKit.Joint("Lantern Sack", t, new Vector3(0f, 1.0f, -0.85f));
            P("Net", sackT, S, Vector3.zero, new Vector3(1.0f, 1.1f, 0.6f), RigKit.Lit(new Color(0.45f, 0.36f, 0.2f), 0f, 0.2f));
            for (int i = 0; i < 4; i++)
                G("Stolen Lantern", sackT, S, new Vector3(-0.25f + (i % 2) * 0.5f, -0.2f + (i / 2) * 0.45f, -0.25f), Vector3.one * 0.28f, new Color(2.8f, 1.8f, 0.5f));
            P("Sack Knot", sackT, S, new Vector3(0f, 0.6f, 0.05f), Vector3.one * 0.22f, leather);

            // Arms and legs.
            for (int s = -1; s <= 1; s += 2)
            {
                Transform sh = RigKit.Joint(s < 0 ? "Shoulder L" : "Shoulder R", t, new Vector3(0.9f * s, 1.05f, 0.15f));
                P("Upper Arm", sh, C, new Vector3(0f, -0.25f, 0f), new Vector3(0.32f, 0.3f, 0.32f), skin, default, 0.015f, rimC);
                Transform el = RigKit.Joint("Elbow", sh, new Vector3(0f, -0.5f, 0f));
                P("Forearm", el, C, new Vector3(0f, -0.22f, 0f), new Vector3(0.3f, 0.26f, 0.3f), skin);
                P("Wrist Wrap", el, Y, new Vector3(0f, -0.38f, 0f), new Vector3(0.34f, 0.06f, 0.34f), leather);
                for (int f = -1; f <= 1; f++) P("Finger", el, S, new Vector3(f * 0.1f, -0.55f, 0.08f), new Vector3(0.14f, 0.2f, 0.16f), skin);
                if (s < 0) { armL = sh; elL = el; } else { armR = sh; elR = el; }

                Transform hip = RigKit.Joint(s < 0 ? "Leg L" : "Leg R", t, new Vector3(0.7f * s, 0.45f, -0.1f));
                P("Thigh", hip, S, new Vector3(0.12f * s, -0.05f, 0.15f), new Vector3(0.55f, 0.6f, 0.85f), skin, default, 0.015f, rimC);
                P("Webbed Foot", hip, S, new Vector3(0.18f * s, -0.4f, 0.45f), new Vector3(0.6f, 0.12f, 0.75f), wart);
                if (s < 0) legL = hip; else legR = hip;
            }
        }

        private void LateUpdate()
        {
            float time = Time.time + seed;
            string m = M;
            bool dizzy = Dizzy;
            float sacK = Sac != null ? Sac() : 1f;
            float swell = Mathf.InverseLerp(1f, 1.9f, sacK);

            // Targets.
            float jawT = 0f, aL = -10f, aR = -10f, eL = -20f, eR = -20f, lg = 0f, tongueT = 0f;
            switch (m)
            {
                case "Tongue": jawT = 30f; aL = -40f; aR = -40f; eL = -40f; eR = -40f; tongueT = 1f; break;
                case "TongueWind": jawT = 10f; aL = 20f; aR = 20f; eL = -60f; eR = -60f; break;
                case "Spit": jawT = 22f; aL = -70f; aR = -70f; eL = -30f; eR = -30f; break;
                case "Throw": aR = -170f; eR = -20f; aL = -40f; jawT = 12f; break;
                case "Flop": aL = -165f; aR = -165f; eL = -10f; eR = -10f; jawT = 20f; lg = 45f; break;
                case "Hop": aL = -130f; aR = -130f; lg = 35f; break;
                case "Crouch": aL = 15f; aR = 15f; eL = -70f; eR = -70f; lg = -20f; break;
            }
            if (swell > 0.01f) { jawT = Mathf.Max(jawT, swell * 8f); aL = Mathf.Lerp(aL, -60f, swell); aR = Mathf.Lerp(aR, -60f, swell); }
            if (dizzy) { aL = -120f + Mathf.Sin(time * 9f) * 40f; aR = -120f - Mathf.Sin(time * 9f) * 40f; jawT = 18f; }

            float k = m == "Tongue" ? 30f : 14f;
            jawA = Ease(jawA, jawT, k);
            armLA = Ease(armLA, aL + Mathf.Sin(time * 2f) * 4f, k);
            armRA = Ease(armRA, aR + Mathf.Sin(time * 2f + 1f) * 4f, k);
            elLA = Ease(elLA, eL, k); elRA = Ease(elRA, eR, k);
            legA = Ease(legA, lg, k);
            tongueLen = Ease(tongueLen, tongueT * 4.2f, tongueT > 0f ? 40f : 20f);

            jaw.localRotation = Quaternion.Euler(jawA, 0f, 0f);
            armL.localRotation = Quaternion.Euler(armLA, 0f, -20f);
            armR.localRotation = Quaternion.Euler(armRA, 0f, 20f);
            elL.localRotation = Quaternion.Euler(elLA, 0f, 0f);
            elR.localRotation = Quaternion.Euler(elRA, 0f, 0f);
            legL.localRotation = Quaternion.Euler(-legA, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-legA, 0f, 0f);
            hat.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.6f) * 3f - jawA * 0.3f, 0f, Mathf.Sin(time * 1.1f) * 4f);
            sackT.localRotation = Quaternion.Euler(Mathf.Sin(time * 2.3f) * 5f, 0f, Mathf.Sin(time * 1.7f) * 6f);

            // Throat sac swells (and is pumping gently at rest), body breathes.
            float breathe = Mathf.Sin(time * 2.2f);
            sac.localScale = Vector3.one * (Mathf.Lerp(1f, 2.0f, swell) + breathe * 0.04f);
            FxKit.Tint(sacGlow, new Color(0.5f, 2.2f, 1.6f) * (0.8f + swell * 1.2f));
            transform.localScale = new Vector3(1f + breathe * 0.015f, 1f - breathe * 0.012f, 1f + breathe * 0.015f);

            bool showTongue = tongueLen > 0.05f;
            if (tongue.gameObject.activeSelf != showTongue) tongue.gameObject.SetActive(showTongue);
            if (showTongue) tongue.localScale = new Vector3(1f, 1f, tongueLen);
            PulseGlows();
        }
    }

    // =====================================================================================================
    /// <summary>
    /// THE MAGMA BEETLE: a tank-sized armored rhino beetle. Two lava-veined wing cases (they lift open when it's
    /// dizzy, exposing its glowing core), a curved horn with a molten tip, snapping mandibles, four ember eyes
    /// and six jointed legs that really walk (a tripod gait). Its tail core blazes when it's vulnerable.
    /// </summary>
    public class BeetleRig : BossRigBase
    {
        public Transform OldShell;              // The boss still opens this hinge: the new wing cases copy it.
        public Func<bool> TailBright;
        public Transform TrackMotion;
        private Transform hinge, mandL, mandR, horn;
        private readonly List<Transform> legs = new List<Transform>();
        private readonly List<Transform> shins = new List<Transform>();
        private MeshRenderer tail, core;
        private Vector3 last;
        private float gait, speedSmooth;

        public static BeetleRig Build(Transform visual, Transform oldShell, Func<bool> tailBright)
        {
            var rig = Make<BeetleRig>(visual, "Magma Beetle Rig");
            if (rig == null) return null;
            rig.OldShell = oldShell;
            rig.TailBright = tailBright;
            rig.TrackMotion = visual.parent;
            rig.Assemble();
            return rig;
        }

        private void Assemble()
        {
            Color rimC = new Color(3f, 1.1f, 0.25f) * 0.5f;
            Material chitin = RigKit.Lit(new Color(0.14f, 0.11f, 0.11f), 0.5f, 0.75f);
            Material plate = RigKit.Lit(new Color(0.28f, 0.17f, 0.14f), 0.6f, 0.7f);
            Material legM = RigKit.Lit(new Color(0.1f, 0.09f, 0.09f), 0.4f, 0.6f);
            Color lava = new Color(3f, 1.1f, 0.25f);
            Transform t = RigKit.Joint("Body", transform, new Vector3(0f, -0.75f, 0f));   // Feet at -0.75 (pivot is the center).

            P("Thorax", t, S, new Vector3(0f, 0.8f, 0.55f), new Vector3(1.5f, 0.95f, 1.1f), chitin, default, 0.02f, rimC);
            P("Abdomen", t, S, new Vector3(0f, 0.78f, -0.35f), new Vector3(1.7f, 1.0f, 1.6f), chitin, default, 0.02f, rimC);
            core = G("Under Core", t, S, new Vector3(0f, 0.75f, -0.2f), new Vector3(1.3f, 0.8f, 1.3f), lava * 0.6f);
            for (int i = 0; i < 3; i++) P("Belly Plate", t, B, new Vector3(0f, 0.38f, 0.5f - i * 0.45f), new Vector3(1.0f - i * 0.1f, 0.08f, 0.38f), plate);
            tail = G("Tail Core", t, S, new Vector3(0f, 0.8f, -1.15f), new Vector3(0.62f, 0.56f, 0.5f), lava * 0.25f);

            // Head, horn, mandibles, eyes.
            P("Head", t, S, new Vector3(0f, 0.72f, 1.15f), new Vector3(1.0f, 0.7f, 0.75f), chitin, default, 0.02f, rimC);
            horn = RigKit.Joint("Horn", t, new Vector3(0f, 1.0f, 1.35f));
            P("Horn Base", horn, C, new Vector3(0f, 0.25f, 0.12f), new Vector3(0.28f, 0.35f, 0.28f), plate, new Vector3(-30f, 0f, 0f), 0.015f, rimC);
            P("Horn Curve", horn, C, new Vector3(0f, 0.62f, 0.12f), new Vector3(0.18f, 0.25f, 0.18f), plate, new Vector3(15f, 0f, 0f));
            G("Horn Tip", horn, S, new Vector3(0f, 0.85f, 0.05f), Vector3.one * 0.17f, lava);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int e = 0; e < 2; e++) G("Eye", t, S, new Vector3((0.22f + e * 0.14f) * s, 0.86f - e * 0.08f, 1.45f - e * 0.08f), Vector3.one * (0.13f - e * 0.03f), new Color(3f, 2.3f, 0.4f));
                Transform md = RigKit.Joint(s < 0 ? "Mandible L" : "Mandible R", t, new Vector3(0.25f * s, 0.5f, 1.45f));
                P("Pincer", md, C, new Vector3(0.05f * s, 0f, 0.2f), new Vector3(0.12f, 0.25f, 0.12f), plate, new Vector3(80f, -20f * s, 0f));
                G("Pincer Edge", md, B, new Vector3(0.0f, 0f, 0.3f), new Vector3(0.03f, 0.03f, 0.22f), lava * 0.6f, new Vector3(0f, -20f * s, 0f));
                if (s < 0) mandL = md; else mandR = md;
            }

            // Wing cases on a hinge at the back (copies the old shell's open angle).
            hinge = RigKit.Joint("Wing Case Hinge", t, new Vector3(0f, 1.15f, -0.85f));
            for (int s = -1; s <= 1; s += 2)
            {
                P("Wing Case", hinge, S, new Vector3(0.48f * s, 0.05f, 0.85f), new Vector3(1.0f, 0.75f, 2.3f), plate, new Vector3(0f, 0f, -8f * s), 0.02f, rimC);
                for (int v = 0; v < 3; v++)
                    G("Lava Vein", hinge, B, new Vector3((0.3f + v * 0.22f) * s, 0.38f - v * 0.06f, 0.75f + (v - 1) * 0.15f), new Vector3(0.04f, 0.04f, 1.4f - v * 0.3f), lava * 0.8f, new Vector3(0f, s * (8f - v * 6f), -10f * s));
            }
            G("Center Seam", hinge, B, new Vector3(0f, 0.43f, 0.85f), new Vector3(0.06f, 0.05f, 2.1f), lava);
            for (int i = 0; i < 4; i++) P("Spike", hinge, C, new Vector3(0f, 0.5f, 1.5f - i * 0.45f), new Vector3(0.12f, 0.18f, 0.12f), chitin, new Vector3(-30f, 0f, 0f));

            // Six legs: hip -> knee, the shin points down to the ground.
            for (int i = 0; i < 6; i++)
            {
                int s = i < 3 ? -1 : 1;
                int row = i % 3;
                Transform hip = RigKit.Joint("Leg", t, new Vector3(0.65f * s, 0.6f, 0.75f - row * 0.65f));
                P("Femur", hip, C, new Vector3(0.28f * s, 0.08f, 0f), new Vector3(0.14f, 0.3f, 0.14f), legM, new Vector3(0f, 0f, 70f * s));
                Transform knee = RigKit.Joint("Knee", hip, new Vector3(0.55f * s, 0.18f, 0f));
                P("Tibia", knee, C, new Vector3(0.08f * s, -0.38f, 0f), new Vector3(0.11f, 0.38f, 0.11f), legM, new Vector3(0f, 0f, -12f * s));
                G("Claw Glow", knee, S, new Vector3(0.14f * s, -0.76f, 0f), Vector3.one * 0.08f, lava * 0.5f);
                legs.Add(hip); shins.Add(knee);
            }
            var light = new GameObject("Tail Light").AddComponent<Light>();
            light.transform.SetParent(tail.transform, false);
            light.transform.localPosition = Vector3.back * 0.5f;
            light.type = LightType.Point; light.color = new Color(1f, 0.55f, 0.2f); light.range = 4.5f; light.intensity = 1.5f;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float time = Time.time + seed;
            if (OldShell != null) hinge.localRotation = OldShell.localRotation;
            bool bright = TailBright != null && TailBright();
            FxKit.Tint(tail, new Color(3f, 1.1f, 0.25f) * (bright ? 1.4f + Mathf.Sin(time * 14f) * 0.3f : 0.3f));
            float open = OldShell != null ? Mathf.Clamp01(Mathf.Abs(Mathf.DeltaAngle(0f, OldShell.localEulerAngles.x)) / 40f) : 0f;
            FxKit.Tint(core, new Color(3f, 1.1f, 0.25f) * (0.3f + open * 1.6f));

            float speed = 0f;
            if (TrackMotion != null)
            {
                Vector3 p = TrackMotion.position;
                if (last != Vector3.zero) speed = Mathf.Abs(p.x - last.x) / dt;
                last = p;
            }
            speedSmooth = Ease(speedSmooth, Mathf.Min(speed, 14f), 10f);
            string m = M;
            bool rolling = m == "Roll";
            gait += dt * (2.5f + speedSmooth * 1.4f);
            for (int i = 0; i < legs.Count; i++)
            {
                int s = i < 3 ? -1 : 1;
                // Tripod gait: legs 0, 2, 4 move together, 1, 3, 5 the other half of the cycle.
                float ph = gait + ((i % 2 == 0) ? 0f : Mathf.PI);
                float amp = Mathf.Clamp01(speedSmooth / 4f);
                float swing = Mathf.Sin(ph) * 25f * amp;
                float lift = Mathf.Max(0f, Mathf.Cos(ph)) * 22f * amp;
                if (rolling) { swing = 0f; lift = 55f; }   // Tucked in for a roll.
                if (Dizzy) { swing = Mathf.Sin(time * 14f + i) * 20f; lift = 30f; }
                legs[i].localRotation = Quaternion.Euler(0f, swing * s, lift * s);
                shins[i].localRotation = Quaternion.Euler(0f, 0f, -lift * 0.6f * s);
            }
            float snap = m == "Spit" || m == "Quake" ? 35f : Mathf.Max(0f, Mathf.Sin(time * 3f)) * 12f;
            mandL.localRotation = Quaternion.Euler(0f, -snap, 0f);
            mandR.localRotation = Quaternion.Euler(0f, snap, 0f);
            horn.localRotation = Quaternion.Euler(m == "Geyser" ? -25f : Mathf.Sin(time * 1.5f) * 3f, 0f, 0f);
            pulseBoost = m == "Geyser" || m == "Quake" ? 0.6f : 0f;
            PulseGlows(3f, 0.2f);
        }
    }

    // =====================================================================================================
    /// <summary>
    /// THE STORM-CROW RIVAL, "VOLT": a lanky rock-star crow in a storm-blue feather coat with a hot-pink punk
    /// crest, a gold beak, glowing white eyes and lightning-charged wingtips. His wings (huge, five long
    /// feathers each, with crackling storm edges) follow the boss's flapping, his crest bounces to the beat
    /// and sparks circle him while he sings.
    /// </summary>
    public class CrowBossRig : BossRigBase
    {
        public Transform OldWingL, OldWingR, OldBeak;
        private Transform wingL, wingR, crest, beakLow, head, legL, legR, tailT;
        private readonly List<Transform> sparks = new List<Transform>();
        private Quaternion oldBeakRest;

        public static CrowBossRig Build(Transform visual, Transform wl, Transform wr, Transform beak)
        {
            var rig = Make<CrowBossRig>(visual, "Storm-Crow Rig");
            if (rig == null) return null;
            rig.OldWingL = wl; rig.OldWingR = wr; rig.OldBeak = beak;
            if (beak != null) rig.oldBeakRest = beak.localRotation;
            rig.Assemble();
            return rig;
        }

        private void Assemble()
        {
            Color rimC = new Color(0.6f, 1.4f, 3f) * 0.6f;
            Material coat = RigKit.Lit(new Color(0.14f, 0.15f, 0.32f), 0.3f, 0.6f);
            Material belly = RigKit.Lit(new Color(0.34f, 0.38f, 0.62f), 0.2f, 0.5f);
            Material crestM = RigKit.Lit(new Color(0.98f, 0.32f, 0.72f), 0.2f, 0.6f);
            Material gold = RigKit.Lit(new Color(1f, 0.8f, 0.32f), 0.9f, 0.85f);
            Material wing = RigKit.Lit(new Color(0.1f, 0.11f, 0.26f), 0.4f, 0.6f);
            Color storm = new Color(0.8f, 1.8f, 3.2f);
            Transform t = transform;

            // Legs: thin gold bird legs with talons.
            for (int s = -1; s <= 1; s += 2)
            {
                Transform leg = RigKit.Joint(s < 0 ? "Leg L" : "Leg R", t, new Vector3(0.2f * s, 0.55f, 0f));
                P("Thigh Feathers", leg, S, new Vector3(0f, 0f, 0f), new Vector3(0.32f, 0.36f, 0.32f), coat);
                P("Shank", leg, C, new Vector3(0f, -0.3f, 0.05f), new Vector3(0.07f, 0.24f, 0.07f), gold);
                for (int c = -1; c <= 1; c++) P("Talon", leg, C, new Vector3(c * 0.06f, -0.53f, 0.14f), new Vector3(0.04f, 0.1f, 0.04f), gold, new Vector3(80f, c * 25f, 0f));
                if (s < 0) legL = leg; else legR = leg;
            }
            P("Coat", t, C, new Vector3(0f, 1.0f, 0f), new Vector3(0.95f, 0.65f, 0.8f), coat, default, 0.02f, rimC);
            P("Breast", t, S, new Vector3(0f, 1.0f, 0.24f), new Vector3(0.65f, 0.85f, 0.45f), belly);
            for (int i = 0; i < 3; i++) G("Coat Bolt", t, B, new Vector3(0.12f - i * 0.12f, 0.75f + i * 0.2f, 0.45f), new Vector3(0.05f, 0.18f, 0.02f), storm * 0.7f, new Vector3(0f, 0f, i % 2 == 0 ? 30f : -30f));
            P("Scarf", t, Y, new Vector3(0f, 1.42f, 0.05f), new Vector3(0.62f, 0.07f, 0.55f), crestM);
            P("Scarf End", t, B, new Vector3(0.2f, 1.25f, -0.32f), new Vector3(0.12f, 0.35f, 0.03f), crestM, new Vector3(-25f, 0f, 15f));

            head = RigKit.Joint("Head", t, new Vector3(0f, 1.68f, 0.18f));
            P("Skull", head, S, Vector3.zero, new Vector3(0.6f, 0.58f, 0.62f), coat, default, 0.02f, rimC);
            P("Beak Top", head, C, new Vector3(0f, -0.04f, 0.42f), new Vector3(0.16f, 0.26f, 0.14f), gold, new Vector3(97f, 0f, 0f));
            beakLow = RigKit.Joint("Beak Low", head, new Vector3(0f, -0.1f, 0.25f));
            P("Beak Bottom", beakLow, C, new Vector3(0f, 0f, 0.13f), new Vector3(0.12f, 0.17f, 0.1f), gold, new Vector3(100f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                G("Eye", head, S, new Vector3(0.15f * s, 0.08f, 0.25f), new Vector3(0.13f, 0.08f, 0.06f), new Color(3f, 3f, 3.4f));
                P("Brow", head, B, new Vector3(0.15f * s, 0.15f, 0.27f), new Vector3(0.16f, 0.03f, 0.04f), RigKit.Lit(Color.black, 0f, 0.5f), new Vector3(0f, 0f, 18f * s));
            }
            crest = RigKit.Joint("Crest", head, new Vector3(0f, 0.25f, 0f));
            for (int i = 0; i < 5; i++)
                P("Crest Feather", crest, C, new Vector3(0f, 0.12f + (i == 2 ? 0.05f : 0f), 0.15f - i * 0.1f), new Vector3(0.09f, 0.28f - Mathf.Abs(i - 2) * 0.04f, 0.06f), crestM, new Vector3(-15f - i * 14f, 0f, 0f));
            G("Crest Spark", crest, S, new Vector3(0f, 0.42f, -0.15f), Vector3.one * 0.09f, storm);

            // Wings at the shoulders, copying the old wing pivots (they flap them).
            for (int s = -1; s <= 1; s += 2)
            {
                Transform w = RigKit.Joint(s < 0 ? "Wing L" : "Wing R", t, new Vector3(0.42f * s, 1.15f, -0.05f));
                for (int f = 0; f < 5; f++)
                {
                    float len = 1.25f - f * 0.12f;
                    P("Feather", w, C, new Vector3(s * (0.35f + f * 0.18f), -0.1f - f * 0.06f, -f * 0.02f), new Vector3(0.16f, len * 0.5f, 0.05f), wing, new Vector3(0f, 0f, s * (-80f + f * 10f)), 0.012f, rimC);
                    G("Storm Edge", w, B, new Vector3(s * (0.42f + f * 0.2f + len * 0.35f), -0.18f - f * 0.1f, -0.04f), new Vector3(0.22f, 0.03f, 0.02f), storm, new Vector3(0f, 0f, s * (-10f + f * 10f)));
                }
                if (s < 0) wingL = w; else wingR = w;
            }
            tailT = RigKit.Joint("Tail", t, new Vector3(0f, 0.75f, -0.4f));
            for (int i = -2; i <= 2; i++) P("Tail Feather", tailT, C, new Vector3(i * 0.09f, -0.1f, -0.25f), new Vector3(0.1f, 0.32f, 0.04f), wing, new Vector3(-60f, i * 14f, 0f));
            for (int i = 0; i < 4; i++) sparks.Add(G("Spark", t, S, Vector3.zero, Vector3.one * 0.1f, storm).transform);
        }

        private void LateUpdate()
        {
            float time = Time.time + seed;
            if (OldWingL != null) wingL.localRotation = OldWingL.localRotation;
            if (OldWingR != null) wingR.localRotation = OldWingR.localRotation;
            if (OldBeak != null) beakLow.localRotation = Quaternion.Inverse(oldBeakRest) * OldBeak.localRotation * Quaternion.Euler(8f, 0f, 0f);
            string m = M;
            bool sing = m == "Sing" || m == "Thunder";
            crest.localRotation = Quaternion.Euler(sing ? Mathf.Sin(time * 16f) * 15f : Mathf.Sin(time * 3f) * 5f, 0f, 0f);
            head.localRotation = Quaternion.Euler(sing ? -15f + Mathf.Sin(time * 8f) * 8f : m == "Dive" ? 35f : Mathf.Sin(time * 1.3f) * 4f, Mathf.Sin(time * 0.7f) * 10f, 0f);
            if (sing) beakLow.localRotation = Quaternion.Euler(20f + Mathf.Sin(time * 16f) * 12f, 0f, 0f);
            float tuck = m == "Dive" ? 60f : 0f;
            legL.localRotation = Quaternion.Euler(tuck + Mathf.Sin(time * 2f) * 4f, 0f, 0f);
            legR.localRotation = Quaternion.Euler(tuck - Mathf.Sin(time * 2f) * 4f, 0f, 0f);
            tailT.localRotation = Quaternion.Euler(Mathf.Sin(time * 3f) * 8f, Mathf.Sin(time * 2.1f) * 10f, 0f);
            for (int i = 0; i < sparks.Count; i++)
            {
                float a = time * (sing ? 6f : 2.5f) + i * Mathf.PI * 0.5f;
                float r = sing ? 1.4f : 1.0f;
                sparks[i].localPosition = new Vector3(Mathf.Cos(a) * r, 1.2f + Mathf.Sin(a * 2f) * 0.4f, Mathf.Sin(a) * r);
            }
            pulseBoost = sing ? 0.5f + Mathf.Abs(Mathf.Sin(time * 20f)) * 0.5f : 0f;
            PulseGlows(4f, 0.25f);
        }
    }

    // =====================================================================================================
    /// <summary>
    /// THE HOLLOW WARDEN: a crystal colossus guarding the dim star-heart. A faceted crown, two counter-rotating
    /// cages of crystal plates around a living core with an EYE that follows you, a ring of orbiting shards
    /// linked by light, and two giant floating crystal HANDS that slam, sweep and cast with its moves.
    /// The core turns from calm blue to angry red with the boss's mood.
    /// </summary>
    public class WardenRig : BossRigBase
    {
        public Transform OldRing;
        public Renderer OldCore;
        public Transform Player;
        private Transform cageA, cageB, ring, iris, handL, handR, crown;
        private MeshRenderer coreR, coreInner;
        private Vector3 handLPos, handRPos;

        public static WardenRig Build(Transform visual, Transform ring, Renderer core, Transform player)
        {
            var rig = Make<WardenRig>(visual, "Hollow Warden Rig");
            if (rig == null) return null;
            rig.OldRing = ring; rig.OldCore = core; rig.Player = player;
            rig.Assemble();
            return rig;
        }

        private void Assemble()
        {
            Color violet = new Color(1.3f, 0.7f, 3f);
            Material shell = RigKit.Lit(new Color(0.2f, 0.14f, 0.32f), 0.9f, 0.9f);
            Material shard = RigKit.Lit(new Color(0.5f, 0.4f, 0.85f), 0.9f, 0.95f);
            Material dark = RigKit.Lit(new Color(0.03f, 0.02f, 0.05f), 0.5f, 0.9f);
            Transform t = transform;

            coreR = RigKit.GlowPart("Core", t, S, Vector3.zero, Vector3.one * 0.95f, new Color(1.2f, 1.4f, 3.2f));
            coreInner = RigKit.GlowPart("Core Heart", t, S, Vector3.zero, Vector3.one * 0.55f, new Color(3f, 3f, 3f));
            iris = RigKit.Joint("Eye", t, Vector3.zero);
            P("Iris", iris, S, new Vector3(0f, 0f, 0.45f), new Vector3(0.38f, 0.38f, 0.1f), dark);
            G("Pupil Glow", iris, S, new Vector3(0f, 0f, 0.5f), new Vector3(0.14f, 0.14f, 0.05f), new Color(3f, 2.8f, 3.2f));

            cageA = RigKit.Joint("Cage Outer", t, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                Quaternion q = Quaternion.Euler(0f, i * 60f + 30f, 0f);
                var plate = P("Plate", cageA, B, q * new Vector3(0f, 0f, 0.85f), new Vector3(0.6f, 2.0f, 0.14f), shell, default, 0.02f, violet * 0.4f);
                plate.transform.localRotation = q * Quaternion.Euler(-10f, 0f, 0f);
                G("Plate Rune", plate.transform, B, new Vector3(0f, 0.15f, 0.6f), new Vector3(0.12f, 0.3f, 0.2f), violet * 0.8f);
            }
            cageB = RigKit.Joint("Cage Inner", t, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Quaternion q = Quaternion.Euler(i * 45f, 0f, 90f);
                var band = P("Band", cageB, Y, Vector3.zero, new Vector3(1.45f, 0.02f, 1.45f), shard);
                band.transform.localRotation = q;
            }
            crown = RigKit.Joint("Crown", t, new Vector3(0f, 1.2f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 22f;
                P("Crown Spike", crown, B, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.45f, 0.25f + (i == 2 ? 0.25f : 0f), 0f), new Vector3(0.2f, 0.7f + (i == 2 ? 0.4f : 0f), 0.2f), shard, new Vector3(0f, 45f, -a), 0.015f, violet * 0.4f);
                G("Spike Tip", crown, S, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.62f, 0.62f + (i == 2 ? 0.48f : 0f), 0f), Vector3.one * 0.09f, violet);
            }
            P("Keel", t, B, new Vector3(0f, -1.3f, 0f), new Vector3(0.5f, 0.5f, 0.5f), shell, new Vector3(45f, 0f, 45f));
            G("Keel Drip", t, C, new Vector3(0f, -1.75f, 0f), new Vector3(0.12f, 0.25f, 0.12f), violet);

            ring = RigKit.Joint("Orbit Ring", t, Vector3.zero);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                P("Orbit Shard", ring, B, new Vector3(Mathf.Cos(a) * 1.85f, 0f, Mathf.Sin(a) * 1.85f), new Vector3(0.22f, 0.55f, 0.22f), shard, new Vector3(0f, -i * 36f, 30f), 0.012f, violet * 0.4f);
                G("Link", ring, B, new Vector3(Mathf.Cos(a + 0.31f) * 1.82f, 0f, Mathf.Sin(a + 0.31f) * 1.82f), new Vector3(0.5f, 0.025f, 0.025f), violet * 0.6f, new Vector3(0f, -i * 36f - 108f, 0f));
            }

            // The floating hands: a palm and three long crystal fingers.
            for (int s = -1; s <= 1; s += 2)
            {
                Transform h = RigKit.Joint(s < 0 ? "Hand L" : "Hand R", t, new Vector3(2.4f * s, -0.4f, 0.4f));
                P("Palm", h, B, Vector3.zero, new Vector3(0.6f, 0.7f, 0.25f), shell, new Vector3(0f, 0f, 0f), 0.02f, violet * 0.4f);
                for (int f = -1; f <= 1; f++)
                    P("Finger", h, B, new Vector3(f * 0.2f, -0.6f - (f == 0 ? 0.1f : 0f), 0f), new Vector3(0.15f, 0.6f, 0.15f), shard, new Vector3(0f, 0f, f * 8f));
                P("Thumb", h, B, new Vector3(-0.38f * s, -0.15f, 0.05f), new Vector3(0.13f, 0.4f, 0.13f), shard, new Vector3(0f, 0f, 40f * s));
                G("Palm Eye", h, S, new Vector3(0f, 0f, 0.14f), Vector3.one * 0.16f, violet);
                if (s < 0) { handL = h; handLPos = h.localPosition; } else { handR = h; handRPos = h.localPosition; }
            }
        }

        private void LateUpdate()
        {
            float time = Time.time + seed;
            if (OldRing != null) ring.localRotation = OldRing.localRotation;
            cageA.localRotation = Quaternion.Euler(0f, time * 25f, 0f);
            cageB.localRotation = Quaternion.Euler(time * -40f, time * 15f, 0f);
            crown.localRotation = Quaternion.Euler(0f, Mathf.Sin(time * 0.8f) * 10f, 0f);

            Color core = new Color(1.2f, 1.4f, 3.2f);
            if (OldCore != null && OldCore.sharedMaterial != null && OldCore.sharedMaterial.HasProperty("_BaseColor"))
                core = OldCore.sharedMaterial.GetColor("_BaseColor");
            float beat = 0.85f + 0.25f * Mathf.Pow(Mathf.Abs(Mathf.Sin(time * 2.2f)), 6f);
            FxKit.Tint(coreR, core * beat);
            FxKit.Tint(coreInner, Color.Lerp(core, new Color(3f, 3f, 3f), 0.6f) * beat);
            coreInner.transform.localScale = Vector3.one * (0.5f + 0.06f * beat);

            // The eye follows the player (world space, so it works whatever way the visual is turned).
            if (Player != null)
            {
                Vector3 to = (Player.position + Vector3.up - transform.position);
                Vector3 local = transform.InverseTransformDirection(to.normalized);
                iris.localRotation = Quaternion.Slerp(iris.localRotation, Quaternion.LookRotation(Vector3.Lerp(Vector3.forward, local, 0.6f)), 1f - Mathf.Exp(-8f * Time.deltaTime));
            }

            // Hand poses.
            string m = M;
            Vector3 l = handLPos + new Vector3(0f, Mathf.Sin(time * 1.6f) * 0.2f, 0f), r = handRPos + new Vector3(0f, Mathf.Sin(time * 1.6f + 1.5f) * 0.2f, 0f);
            Vector3 le = new Vector3(0f, 0f, Mathf.Sin(time) * 8f), re = new Vector3(0f, 0f, -Mathf.Sin(time) * 8f);
            switch (m)
            {
                case "Slam": l = new Vector3(-1.6f, 1.8f, 0.6f); r = new Vector3(1.6f, 1.8f, 0.6f); le = new Vector3(0f, 0f, 160f); re = new Vector3(0f, 0f, -160f); break;
                case "SlamDown": l = new Vector3(-1.4f, -1.9f, 0.6f); r = new Vector3(1.4f, -1.9f, 0.6f); break;
                case "Orbs": l = new Vector3(-1.2f, 0.2f, 1.6f); r = new Vector3(1.2f, 0.2f, 1.6f); le = new Vector3(-70f, 0f, 0f); re = new Vector3(-70f, 0f, 0f); break;
                case "Rain": case "Prism": l = new Vector3(-1.5f, 2.0f, 0.2f); r = new Vector3(1.5f, 2.0f, 0.2f); le = new Vector3(0f, 0f, 180f); re = new Vector3(0f, 0f, 180f); break;
                case "Cage": l = new Vector3(-3.0f, 0f, 1.2f); r = new Vector3(3.0f, 0f, 1.2f); le = new Vector3(0f, 90f, 0f); re = new Vector3(0f, -90f, 0f); break;
                case "Slide": l = new Vector3(-2.2f, -0.8f, -0.6f); r = new Vector3(2.2f, -0.8f, -0.6f); break;
            }
            if (Dizzy) { l = handLPos + Vector3.down * 1.3f; r = handRPos + Vector3.down * 1.3f; le = new Vector3(0f, 0f, 30f); re = new Vector3(0f, 0f, -30f); }
            handL.localPosition = Vector3.Lerp(handL.localPosition, l, 1f - Mathf.Exp(-9f * Time.deltaTime));
            handR.localPosition = Vector3.Lerp(handR.localPosition, r, 1f - Mathf.Exp(-9f * Time.deltaTime));
            handL.localRotation = Quaternion.Slerp(handL.localRotation, Quaternion.Euler(le), 1f - Mathf.Exp(-9f * Time.deltaTime));
            handR.localRotation = Quaternion.Slerp(handR.localRotation, Quaternion.Euler(re), 1f - Mathf.Exp(-9f * Time.deltaTime));
            pulseBoost = m == "Prism" || m == "Cage" ? 0.6f : 0f;
            PulseGlows(2f, 0.2f);
        }
    }

    // =====================================================================================================
    /// <summary>
    /// THE MIRE PHANTOM: a hooded swamp wraith. A tattered cloak that streams into a smoky tail (no legs: it
    /// floats), a hollow hood with two lantern eyes, long clawed arms that rise when it casts, a crown of
    /// marsh reeds and drifting wisps. The REAL one keeps its bright core (the tell that tells it from the
    /// clones); the shadow clones are dim and see-through.
    /// </summary>
    public class PhantomRig : BossRigBase
    {
        private Transform armL, armR, hood, tail;
        private readonly List<Transform> wisps = new List<Transform>();
        private bool clone;

        public static PhantomRig Build(Transform visual, bool isClone)
        {
            var rig = Make<PhantomRig>(visual, "Mire Phantom Rig");
            if (rig == null) return null;
            rig.clone = isClone;
            rig.Assemble();
            return rig;
        }

        private void Assemble()
        {
            Color eyeC = clone ? new Color(1f, 0.9f, 1.3f) : new Color(2.8f, 2.6f, 0.8f);
            Color rimC = clone ? new Color(0.5f, 0.4f, 0.9f) : new Color(1.6f, 0.6f, 2.4f) * 0.6f;
            Transform t = transform;
            // Clones are made of dim glow (see-through); the real one is solid cloth.
            Func<string, Transform, PrimitiveType, Vector3, Vector3, Vector3, MeshRenderer> part = (n, p, ty, pos, size, e) =>
                clone ? G(n, p, ty, pos, size, new Color(0.25f, 0.18f, 0.45f), e) : P(n, p, ty, pos, size, RigKit.Lit(new Color(0.16f, 0.1f, 0.26f), 0.2f, 0.5f), e, 0.02f, rimC);

            tail = RigKit.Joint("Tail", t, new Vector3(0f, 0.6f, 0f));
            for (int i = 0; i < 4; i++) part("Smoke Tail", tail, S, new Vector3(0.1f * i, -0.1f - i * 0.15f, -0.15f * i), Vector3.one * (0.75f - i * 0.15f), default);
            part("Cloak", t, C, new Vector3(0f, 1.25f, 0f), new Vector3(1.25f, 0.85f, 1.05f), default);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                part("Tatter", t, B, new Vector3(Mathf.Cos(a) * 0.5f, 0.55f, Mathf.Sin(a) * 0.45f), new Vector3(0.22f, 0.5f, 0.05f), new Vector3(0f, -i * 60f, 10f));
            }
            hood = RigKit.Joint("Hood", t, new Vector3(0f, 2.05f, 0f));
            part("Hood Shell", hood, S, Vector3.zero, new Vector3(1.1f, 0.95f, 1.05f), default);
            part("Hood Peak", hood, C, new Vector3(0f, 0.45f, -0.25f), new Vector3(0.3f, 0.35f, 0.3f), new Vector3(-40f, 0f, 0f));
            P("Hood Hollow", hood, S, new Vector3(0f, -0.05f, 0.3f), new Vector3(0.72f, 0.62f, 0.5f), RigKit.Lit(new Color(0.01f, 0.01f, 0.02f), 0f, 0.2f));
            for (int s = -1; s <= 1; s += 2)
            {
                G("Lantern Eye", hood, S, new Vector3(0.18f * s, 0.05f, 0.52f), new Vector3(0.16f, 0.22f, 0.06f), eyeC);
                part("Reed", hood, C, new Vector3(0.3f * s, 0.55f, -0.05f), new Vector3(0.06f, 0.35f, 0.06f), new Vector3(0f, 0f, -20f * s));
                Transform arm = RigKit.Joint(s < 0 ? "Arm L" : "Arm R", t, new Vector3(0.6f * s, 1.55f, 0.1f));
                part("Sleeve", arm, C, new Vector3(0f, -0.4f, 0f), new Vector3(0.3f, 0.45f, 0.3f), default);
                for (int f = -1; f <= 1; f++) G("Claw", arm, C, new Vector3(f * 0.08f, -0.95f, 0.08f), new Vector3(0.05f, 0.16f, 0.05f), eyeC * 0.6f, new Vector3(20f, 0f, f * 15f));
                if (s < 0) armL = arm; else armR = arm;
            }
            if (!clone) G("Real Core", t, S, new Vector3(0f, 1.25f, -0.5f), Vector3.one * 0.5f, new Color(3f, 1.2f, 2.6f));
            for (int i = 0; i < 4; i++) wisps.Add(G("Wisp", t, S, Vector3.zero, Vector3.one * 0.16f, eyeC * 0.5f).transform);
        }

        private void LateUpdate()
        {
            float time = Time.time + seed;
            string m = M;
            float raise = m == "Spit" || m == "Teleport" ? -150f : m == "Lunge" ? -80f : -20f + Mathf.Sin(time * 1.8f) * 10f;
            armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(raise, 0f, -25f), 1f - Mathf.Exp(-10f * Time.deltaTime));
            armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(raise + (m == "Idle" ? 15f : 0f), 0f, 25f), 1f - Mathf.Exp(-10f * Time.deltaTime));
            hood.localRotation = Quaternion.Euler(m == "Lunge" ? 25f : Mathf.Sin(time * 1.2f) * 6f, Mathf.Sin(time * 0.6f) * 12f, 0f);
            tail.localRotation = Quaternion.Euler(Mathf.Sin(time * 2f) * 12f + (m == "Lunge" ? -30f : 0f), Mathf.Sin(time * 1.4f) * 20f, 0f);
            transform.localPosition = Vector3.up * (Mathf.Sin(time * 1.7f) * 0.12f);
            for (int i = 0; i < wisps.Count; i++)
            {
                float a = time * 1.2f + i * 1.57f;
                wisps[i].localPosition = new Vector3(Mathf.Cos(a) * 1.1f, 0.8f + Mathf.Repeat(time * 0.4f + i * 0.25f, 1f) * 1.8f, Mathf.Sin(a) * 0.8f);
            }
            pulseBoost = m == "Spit" || m == "Teleport" ? 0.6f : 0f;
            PulseGlows(3f, 0.2f);
        }
    }
}

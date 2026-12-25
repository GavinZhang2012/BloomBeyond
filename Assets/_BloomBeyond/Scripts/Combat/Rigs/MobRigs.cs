using UnityEngine;

namespace BloomBeyond.Combat.Rigs
{
    /// <summary>
    /// The practice dummy as a sleek training drone: a hover pad, a segmented torso with glowing seams, a glowing
    /// target core, a sensor head, and optional armor plates (the shell L cracks off). It floats and bobs, and
    /// a hit knocks it into a springy sway (tilt + push) that wobbles back upright.
    /// </summary>
    public class DummyRig : MonoBehaviour
    {
        private static readonly Color Steel = new Color(0.8f, 0.9f, 1f) * 0.9f;            // Cool steel rim.
        private static readonly Color TargetHot = new Color(2.8f, 0.85f, 0.22f);            // Orange target ring.
        private static readonly Color Crack = new Color(2.6f, 1.6f, 0.4f);

        private Transform visual, sway, hoverBeam;
        private Vector3 swayBase;
        private MeshRenderer targetRing, targetDot, eye, beam;
        private MeshRenderer[] seams;
        private float roll, rollV, push, pushV, hitGlow;
        private Health health;

        /// <summary>The armor shell model (null when unarmored): TrainingDummy hides it when L cracks it.</summary>
        public GameObject Shell { get; private set; }

        public static DummyRig Build(Transform visual, Health health, bool armored)
        {
            if (visual == null || ImpactFx.GlowMaterial == null) return null;
            RigKit.HideOld(visual);
            var root = new GameObject("Training Drone Rig");
            root.transform.SetParent(visual, false);
            var rig = root.AddComponent<DummyRig>();
            rig.visual = visual;
            rig.health = health;
            rig.Assemble(armored);
            if (health != null) health.Damaged += rig.OnHit;
            return rig;
        }

        private void OnDestroy()
        {
            if (health != null) health.Damaged -= OnHit;
        }

        private void Assemble(bool armored)
        {
            Material hull = RigKit.Lit(new Color(0.55f, 0.6f, 0.68f), 0.6f, 0.7f);
            Material dark = RigKit.Lit(new Color(0.1f, 0.11f, 0.15f), 0.5f, 0.55f);
            Material plate = RigKit.Lit(new Color(0.2f, 0.22f, 0.28f), 0.65f, 0.6f);
            const float Rim = 0.02f;
            var B = PrimitiveType.Cube; var Y = PrimitiveType.Cylinder; var S = PrimitiveType.Sphere;
            Transform t = transform;

            // Hover pad on the floor (stays put) + a faint lift beam.
            RigKit.Part("Hover Pad", t, Y, new Vector3(0f, 0.04f, 0f), new Vector3(0.66f, 0.04f, 0.66f), dark, default, Rim, Steel);
            RigKit.GlowPart("Pad Ring", t, Y, new Vector3(0f, 0.025f, 0f), new Vector3(0.76f, 0.012f, 0.76f), RigKit.RimDeep * 0.8f);
            beam = RigKit.GlowPart("Lift Beam", t, Y, new Vector3(0f, 0.22f, 0f), new Vector3(0.1f, 0.14f, 0.1f), RigKit.RimDeep * 0.2f);
            hoverBeam = beam.transform;

            sway = RigKit.Joint("Sway", t, new Vector3(0f, 0.4f, 0f));
            swayBase = sway.localPosition;
            RigKit.Part("Thruster", sway, Y, new Vector3(0f, 0.04f, 0f), new Vector3(0.3f, 0.06f, 0.3f), plate, default, Rim, Steel);
            RigKit.GlowPart("Thruster Glow", sway, Y, new Vector3(0f, -0.005f, 0f), new Vector3(0.22f, 0.01f, 0.22f), RigKit.RimBright);

            float[] widths = { 0.5f, 0.66f, 0.56f };
            seams = new MeshRenderer[widths.Length];
            for (int i = 0; i < widths.Length; i++)
            {
                float y = 0.27f + i * 0.33f;
                RigKit.Part("Segment " + (i + 1), sway, B, new Vector3(0f, y, 0f), new Vector3(widths[i], 0.25f, 0.46f), i == 1 ? hull : plate, default, Rim, Steel);
                RigKit.Part("Segment Bevel", sway, B, new Vector3(0f, y, 0f), new Vector3(widths[i] * 0.82f, 0.27f, 0.5f), dark);
                seams[i] = RigKit.GlowPart("Seam", sway, Y, new Vector3(0f, y + 0.165f, 0f), new Vector3(widths[i] * 0.8f, 0.018f, 0.4f), RigKit.RimDeep);
            }
            // Target core on the middle segment's front (opaque disc over a glow disc = a glowing ring).
            Vector3 face = new Vector3(0f, 0.6f, 0.25f);
            var X90 = new Vector3(90f, 0f, 0f);
            RigKit.Part("Target Mount", sway, Y, face, new Vector3(0.4f, 0.015f, 0.4f), dark, X90);
            targetRing = RigKit.GlowPart("Target Ring", sway, Y, face + new Vector3(0f, 0f, 0.012f), new Vector3(0.33f, 0.01f, 0.33f), TargetHot, X90);
            RigKit.Part("Target Inner", sway, Y, face + new Vector3(0f, 0f, 0.022f), new Vector3(0.23f, 0.01f, 0.23f), dark, X90);
            targetDot = RigKit.GlowPart("Target Dot", sway, Y, face + new Vector3(0f, 0f, 0.032f), new Vector3(0.1f, 0.01f, 0.1f), ImpactFx.WhiteHot * 0.6f, X90);

            // Side stabilizers.
            for (int s = -1; s <= 1; s += 2)
            {
                RigKit.Part("Stabilizer", sway, B, new Vector3(0.42f * s, 0.62f, -0.02f), new Vector3(0.08f, 0.36f, 0.2f), plate, new Vector3(0f, 0f, 14f * s), Rim, Steel);
                RigKit.GlowPart("Stabilizer Tip", sway, B, new Vector3(0.47f * s, 0.43f, -0.02f), new Vector3(0.05f, 0.05f, 0.12f), RigKit.RimBright);
            }

            // Sensor head.
            RigKit.Part("Neck", sway, Y, new Vector3(0f, 1.0f, 0f), new Vector3(0.14f, 0.05f, 0.14f), dark);
            RigKit.Part("Head", sway, B, new Vector3(0f, 1.17f, 0f), new Vector3(0.42f, 0.24f, 0.38f), hull, new Vector3(-6f, 0f, 0f), Rim, Steel);
            RigKit.Part("Visor Band", sway, B, new Vector3(0f, 1.16f, 0.17f), new Vector3(0.38f, 0.09f, 0.06f), dark, new Vector3(-6f, 0f, 0f));
            eye = RigKit.GlowPart("Sensor Eye", sway, B, new Vector3(0f, 1.16f, 0.195f), new Vector3(0.3f, 0.035f, 0.03f), RigKit.RimBright, new Vector3(-6f, 0f, 0f));
            RigKit.Part("Antenna", sway, B, new Vector3(0.12f, 1.36f, -0.06f), new Vector3(0.025f, 0.2f, 0.025f), plate, new Vector3(0f, 0f, -10f));
            RigKit.GlowPart("Antenna Light", sway, S, new Vector3(0.14f, 1.47f, -0.06f), Vector3.one * 0.05f, TargetHot * 0.7f);

            if (armored)
            {
                // Armor plates bolted over the torso (the shell): only L cracks them off.
                var shell = new GameObject("Armor Shell");
                shell.transform.SetParent(sway, false);
                Material armor = RigKit.Lit(new Color(0.3f, 0.29f, 0.33f), 0.35f, 0.35f);
                for (int z = -1; z <= 1; z += 2)
                    RigKit.Part("Plate", shell.transform, B, new Vector3(0f, 0.6f, 0.29f * z), new Vector3(0.74f, 0.9f, 0.08f), armor, new Vector3(-5f * z, 0f, 0f), Rim, Steel);
                for (int s = -1; s <= 1; s += 2)
                    RigKit.Part("Side Plate", shell.transform, B, new Vector3(0.38f * s, 0.6f, 0f), new Vector3(0.08f, 0.82f, 0.52f), armor, default, Rim, Steel);
                RigKit.GlowPart("Crack", shell.transform, B, new Vector3(0.08f, 0.68f, 0.34f), new Vector3(0.035f, 0.42f, 0.02f), Crack, new Vector3(0f, 0f, 20f));
                RigKit.GlowPart("Crack", shell.transform, B, new Vector3(-0.1f, 0.46f, 0.34f), new Vector3(0.035f, 0.3f, 0.02f), Crack, new Vector3(0f, 0f, -25f));
                Shell = shell;
            }
        }

        private void OnHit(DamageInfo info)
        {
            float dir = Mathf.Abs(info.Direction.x) > 0.01f ? Mathf.Sign(info.Direction.x) : 1f;
            float strength = Mathf.Clamp(0.6f + info.Knockback * 0.06f, 0.6f, 1.6f);
            rollV += -dir * 260f * strength;   // Top tips away from the hit...
            pushV += dir * 2.6f * strength;    // ...and the body slides back on its hover.
            hitGlow = 1f;
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            float dt = Time.deltaTime, time = Time.time;
            RigKit.Spring(ref roll, ref rollV, 0f, 120f, 0.16f, dt);
            RigKit.Spring(ref push, ref pushV, 0f, 90f, 0.3f, dt);
            roll = Mathf.Clamp(roll, -40f, 40f);
            push = Mathf.Clamp(push, -0.5f, 0.5f);
            hitGlow = Mathf.MoveTowards(hitGlow, 0f, dt * 5f);

            // Sway in the SCREEN plane, whatever way the visual is turned.
            float bob = Mathf.Sin(time * 2.2f) * 0.04f;
            sway.position = visual.TransformPoint(swayBase) + new Vector3(push, bob, 0f);
            sway.rotation = Quaternion.AngleAxis(roll + Mathf.Sin(time * 1.3f) * 1.5f, Vector3.forward) * visual.rotation;

            float pulse = 0.85f + 0.15f * Mathf.Sin(time * 3f);
            FxKit.Tint(targetRing, TargetHot * (pulse + hitGlow * 1.2f));
            FxKit.Tint(targetDot, ImpactFx.WhiteHot * (0.55f + hitGlow * 0.6f));
            FxKit.Tint(eye, Color.Lerp(RigKit.RimBright, TargetHot, hitGlow) * (0.9f + 0.1f * Mathf.Sin(time * 7f)));
            for (int i = 0; i < seams.Length; i++)
                FxKit.Tint(seams[i], RigKit.RimDeep * (0.7f + 0.3f * Mathf.Sin(time * 4f - i * 1.1f) + hitGlow));
            FxKit.Tint(beam, RigKit.RimDeep * (0.14f + 0.06f * Mathf.PerlinNoise(time * 9f, 0.5f)));
            hoverBeam.localScale = new Vector3(0.1f, 0.14f + bob, 0.1f);
        }
    }

    /// <summary>
    /// The Spit-Frog as a crouched swamp creature: wide low body, bulging amber eyes with slit pupils,
    /// glowing bioluminescent spots down its back, and a throat sac that swells and brightens (then flickers)
    /// right before it spits, then snaps small with a flash.
    /// </summary>
    public class FrogRig : MonoBehaviour
    {
        private static readonly Color Bio = new Color(0.3f, 2.3f, 1.55f);
        private static readonly Color BioRim = new Color(0.2f, 1.5f, 1.0f) * 0.75f;
        private static readonly Color Amber = new Color(2.5f, 1.45f, 0.25f);

        private System.Func<float> swell;
        private Transform body, sac;
        private MeshRenderer sacGlow, sacCore;
        private MeshRenderer[] eyes, spots;
        private float lastSwell, spitFlash;

        public static FrogRig Build(Transform visual, System.Func<float> swell)
        {
            if (visual == null || ImpactFx.GlowMaterial == null) return null;
            RigKit.HideOld(visual);
            var root = new GameObject("Spit-Frog Rig");
            root.transform.SetParent(visual, false);
            var rig = root.AddComponent<FrogRig>();
            rig.swell = swell;
            rig.Assemble();
            return rig;
        }

        private void Assemble()
        {
            Material skin = RigKit.Lit(new Color(0.07f, 0.17f, 0.18f), 0.05f, 0.85f);    // Dark, wet.
            Material mottle = RigKit.Lit(new Color(0.03f, 0.08f, 0.1f), 0.05f, 0.8f);
            Material belly = RigKit.Lit(new Color(0.22f, 0.3f, 0.28f), 0.05f, 0.6f);
            Material black = RigKit.Lit(new Color(0.01f, 0.01f, 0.015f), 0f, 0.9f);
            const float Rim = 0.02f;
            var S = PrimitiveType.Sphere; var C = PrimitiveType.Capsule; var B = PrimitiveType.Cube;

            body = RigKit.Joint("Body", transform, Vector3.zero);
            RigKit.Part("Torso", body, S, new Vector3(0f, 0.42f, -0.08f), new Vector3(0.95f, 0.56f, 1.05f), skin, new Vector3(-14f, 0f, 0f), Rim, BioRim);
            RigKit.Part("Belly", body, S, new Vector3(0f, 0.3f, 0.06f), new Vector3(0.72f, 0.4f, 0.82f), belly);
            // Sculpted head (Blender): eye bulges on top and a wide snout.
            RigKit.Part("Head", body, RigKit.Model("Frog_Head"), new Vector3(0f, 0.62f, 0.36f), new Vector3(0.86f, 0.5f, 0.84f), skin, new Vector3(-8f, 0f, 0f), Rim, BioRim);
            RigKit.Part("Mouth Line", body, B, new Vector3(0f, 0.545f, 0.72f), new Vector3(0.36f, 0.02f, 0.03f), black);
            for (int i = 0; i < 4; i++)
                RigKit.Part("Mottle", body, S, new Vector3(-0.25f + i * 0.17f, 0.66f - (i % 2) * 0.05f, -0.2f + (i % 2) * 0.2f), new Vector3(0.2f, 0.07f, 0.18f), mottle);

            eyes = new MeshRenderer[2];
            for (int s = -1, k = 0; s <= 1; s += 2, k++)
            {
                eyes[k] = RigKit.GlowPart("Eye", body, S, new Vector3(0.25f * s, 0.81f, 0.43f), new Vector3(0.2f, 0.2f, 0.16f), Amber);
                RigKit.Part("Pupil Slit", body, B, new Vector3(0.255f * s, 0.81f, 0.51f), new Vector3(0.025f, 0.13f, 0.02f), black);

                // Big folded hind legs and long flat feet: the crouched silhouette.
                RigKit.Part("Hind Thigh", body, S, new Vector3(0.43f * s, 0.27f, -0.22f), new Vector3(0.32f, 0.34f, 0.62f), skin, new Vector3(22f, 0f, 10f * s), Rim, BioRim);
                RigKit.Part("Hind Foot", body, RigKit.Model("Frog_Foot"), new Vector3(0.5f * s, 0.035f, 0.14f), new Vector3(0.36f, 0.08f, 0.52f), skin);
                RigKit.GlowPart("Toe Light", body, S, new Vector3(0.5f * s, 0.06f, 0.36f), Vector3.one * 0.06f, Bio * 0.7f);
                // Front arms propping it up.
                RigKit.Part("Front Arm", body, C, new Vector3(0.29f * s, 0.2f, 0.48f), new Vector3(0.1f, 0.17f, 0.1f), skin, new Vector3(-15f, 0f, 8f * s), Rim, BioRim);
                RigKit.Part("Hand", body, RigKit.Model("Frog_Hand"), new Vector3(0.31f * s, 0.025f, 0.6f), new Vector3(0.24f, 0.05f, 0.22f), skin);
            }

            // Dorsal bioluminescent spots.
            spots = new MeshRenderer[5];
            for (int i = 0; i < spots.Length; i++)
            {
                float z = -0.5f + i * 0.15f;
                float x = (i % 2 == 0 ? 0.14f : -0.14f);
                spots[i] = RigKit.GlowPart("Bio Spot", body, S, new Vector3(x * 0.8f, 0.71f + z * 0.3f, z), Vector3.one * 0.1f, Bio);   // Sits on the sloping back.
            }
            for (int i = 0; i < 3; i++)
                RigKit.Part("Ridge Fin", body, B, new Vector3(0f, 0.7f, -0.38f + i * 0.2f), new Vector3(0.03f, 0.1f, 0.12f), mottle, new Vector3(-30f, 0f, 0f));

            // The throat sac under the chin.
            sac = RigKit.Joint("Throat Sac", body, new Vector3(0f, 0.42f, 0.6f));
            sacGlow = RigKit.GlowPart("Sac", sac, S, Vector3.zero, Vector3.one, Bio);
            sacCore = RigKit.GlowPart("Sac Core", sac, S, new Vector3(0f, 0f, 0.05f), Vector3.one * 0.5f, new Color(1.5f, 3f, 2.6f));
        }

        private void LateUpdate()
        {
            float time = Time.time, dt = Time.deltaTime;
            float s = swell != null ? Mathf.Clamp01(swell()) : 0f;
            if (lastSwell > 0.5f && s < 0.05f) spitFlash = 1f;   // It just spat.
            lastSwell = s;
            spitFlash = Mathf.MoveTowards(spitFlash, 0f, dt * 6f);

            float breath = Mathf.Sin(time * 2.6f);
            body.localScale = new Vector3(1f + breath * 0.02f, 1f + breath * 0.03f, 1f);

            // Sac: a gentle pulse at rest, balloons out and brightens as the spit charges, flickers at the end.
            float grow = 1f + 0.06f * breath + s * s * 1.6f - spitFlash * 0.3f;
            sac.localScale = new Vector3(0.36f * grow * (1f + s * 0.25f), 0.27f * grow, 0.28f * grow);
            sac.localPosition = new Vector3(0f, 0.42f - s * 0.07f, 0.6f + s * 0.08f);
            float flicker = s > 0.75f ? 0.75f + 0.25f * Mathf.Sin(time * 70f) : 1f;
            float bright = (0.65f + 0.1f * breath + s * 2.2f + spitFlash * 2f) * flicker;
            FxKit.Tint(sacGlow, Bio * bright);
            FxKit.Tint(sacCore, new Color(1.5f, 3f, 2.6f) * (0.35f + s * 1.1f + spitFlash) * flicker);

            foreach (MeshRenderer e in eyes) FxKit.Tint(e, Amber * (0.85f + s * 0.8f));
            for (int i = 0; i < spots.Length; i++)
                FxKit.Tint(spots[i], Bio * (0.5f + 0.35f * Mathf.Sin(time * 3f - i * 0.9f) + s * 0.8f));
        }
    }
}

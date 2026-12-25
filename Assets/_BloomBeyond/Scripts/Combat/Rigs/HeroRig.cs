using UnityEngine;
using BloomBeyond.Core;

namespace BloomBeyond.Combat.Rigs
{
    /// <summary>
    /// The hero as a sleek sci-fi fighter, built from code under the controller's "Visual" (the old placeholder
    /// model is hidden). Parts: armored helmet with a glowing visor slit, angled chestplate with glowing core
    /// bars front and back, articulated arms (shoulder/elbow/fist) and legs (hip/knee/boot), a cyan rim outline,
    /// and an energy scarf simulated as a follow-the-leader chain so it trails behind runs and dashes.
    ///
    /// Animation is procedural: every frame a locomotion pose (idle guard / run / air / dash / charging) is
    /// blended with the current action pose (punch, kick, ki thrust, heavy crouch, heavy strike, flinch).
    /// The model faces +Z: X rotations swing limbs forward/back, Y twists the torso.
    /// PlayerCombat calls Punch / Kick / Ki / HeavyCrouch / HeavyStrike / DownStrike.
    /// The same rig drives the 3D planet hero (ExplorePlayer): anything implementing IHeroBody can own it.
    /// </summary>
    public interface IHeroBody
    {
        Transform BodyRoot { get; }
        /// <summary>x = ground speed (sign ignored), y = vertical speed.</summary>
        Vector2 BodyVelocity { get; }
        bool BodyGrounded { get; }
        bool BodyDashing { get; }
        bool BodyPowering { get; }
        Health BodyHealth { get; }
        /// <summary>World direction the scarf streams toward (behind the hero).</summary>
        Vector3 BodyBack { get; }
        /// <summary>True in the side-view fights (the scarf stays in the screen plane).</summary>
        bool BodyPlanar { get; }
    }

    /// <summary>The moves a hero body can show (the code rig and the Mixamo toon hero both do). PlayerCombat calls these.</summary>
    public interface IHeroMoves
    {
        void Punch(int step);
        void Kick();
        void DownStrike();
        void Ki(bool beam);
        void HeavyCrouch();
        void HeavyStrike();
        void Uppercut(float hold);
        void Overhead(float hold);
        void Dive(float hold);
        void Comet(float hold);
        void Tuck(float hold);
        void Stagger();
        void Cartwheel();
    }

    /// <summary>The 2D fighter as an IHeroBody.</summary>
    internal sealed class Body2D : IHeroBody
    {
        private readonly PlayerController2D c;
        private PlayerCombat combat;
        public Body2D(PlayerController2D c) { this.c = c; }
        public Transform BodyRoot => c.transform;
        public Vector2 BodyVelocity => c.Velocity;
        public bool BodyGrounded => c.Grounded;
        public bool BodyDashing => c.IsDashing;
        public bool BodyPowering
        {
            get
            {
                if (combat == null) combat = c.GetComponent<PlayerCombat>();
                return combat != null && (combat.Charging || combat.UsingUltimate);
            }
        }
        public Health BodyHealth => c.Health;
        public Vector3 BodyBack => new Vector3(-c.Facing, 0f, 0f);
        public bool BodyPlanar => true;
    }

    public class HeroRig : MonoBehaviour, IHeroMoves
    {
        // ---------------------------------------------------------------- Pose

        internal struct Pose
        {
            public float HipsY, SpineX, SpineY, NeckX;
            public float UaL, UaR, UzL, UzR, ElL, ElR;   // Upper arm forward/back (X), splay (Z), elbow.
            public float ThL, ThR, KnL, KnR;             // Thigh forward/back, knee.

            public static Pose Lerp(in Pose a, in Pose b, float t) => new Pose
            {
                HipsY = Mathf.Lerp(a.HipsY, b.HipsY, t), SpineX = Mathf.Lerp(a.SpineX, b.SpineX, t),
                SpineY = Mathf.Lerp(a.SpineY, b.SpineY, t), NeckX = Mathf.Lerp(a.NeckX, b.NeckX, t),
                UaL = Mathf.Lerp(a.UaL, b.UaL, t), UaR = Mathf.Lerp(a.UaR, b.UaR, t),
                UzL = Mathf.Lerp(a.UzL, b.UzL, t), UzR = Mathf.Lerp(a.UzR, b.UzR, t),
                ElL = Mathf.Lerp(a.ElL, b.ElL, t), ElR = Mathf.Lerp(a.ElR, b.ElR, t),
                ThL = Mathf.Lerp(a.ThL, b.ThL, t), ThR = Mathf.Lerp(a.ThR, b.ThR, t),
                KnL = Mathf.Lerp(a.KnL, b.KnL, t), KnR = Mathf.Lerp(a.KnR, b.KnR, t),
            };
        }

        // Idle fighting guard: fists up, staggered stance.
        internal static readonly Pose Guard = new Pose { SpineX = 5f, UaL = -38f, UaR = -48f, UzL = 6f, UzR = -6f, ElL = -100f, ElR = -105f, ThL = -12f, ThR = 14f, KnL = 14f, KnR = 20f };
        internal static readonly Pose Air = new Pose { SpineX = 8f, UaL = -60f, UaR = -25f, UzL = 15f, UzR = -15f, ElL = -70f, ElR = -60f, ThL = -50f, ThR = 10f, KnL = 85f, KnR = 55f };
        internal static readonly Pose Dash = new Pose { HipsY = -0.04f, SpineX = 30f, NeckX = -18f, UaL = 55f, UaR = 60f, UzL = 8f, UzR = -8f, ElL = -25f, ElR = -20f, ThL = 30f, ThR = 50f, KnL = 95f, KnR = 80f };
        internal static readonly Pose Power = new Pose { HipsY = -0.08f, SpineX = -6f, NeckX = -6f, UaL = 12f, UaR = 12f, UzL = 28f, UzR = -28f, ElL = -45f, ElR = -45f, ThL = -18f, ThR = 18f, KnL = 28f, KnR = 28f };
        internal static readonly Pose Flinch = new Pose { HipsY = -0.03f, SpineX = -22f, NeckX = -15f, UaL = -110f, UaR = -95f, UzL = 20f, UzR = -20f, ElL = -50f, ElR = -60f, ThL = 10f, ThR = 25f, KnL = 25f, KnR = 15f };

        internal enum Act { None, PunchL, PunchR, Kick, Ki, Beam, Crouch, Heavy, Down, Hurt, Uppercut, Overhead, Dive, Comet, Tuck }

        // Planet-only flourishes while running: a couple of skips, or a full cartwheel.
        private enum Trick { None, Skip, Cartwheel }
        private Trick trick;
        private float trickAge, trickLen, runTime, nextTrickAt = 4f;

        // ---------------------------------------------------------------- Parts

        private IHeroBody controller;
        private Transform hips, spine, chest, neck;
        private Transform shoulderL, shoulderR, elbowL, elbowR, hipL, hipR, kneeL, kneeR;
        private MeshRenderer visor, coreFront, coreBack;
        private Vector3 hipsBase;
        private Act act;
        private float actAge, actIn, actHold, actOut;
        private float runPhase, locoAir, locoDash, locoRun, locoPower;
        private EnergyScarf scarf;

        /// <summary>Builds the rig under 'visual' and hides the old placeholder model there.</summary>
        public static HeroRig Build(Transform visual, PlayerController2D owner) => owner == null ? null : Build(visual, new Body2D(owner));

        /// <summary>Builds the rig for any body (the 3D planet hero passes itself).</summary>
        public static HeroRig Build(Transform visual, IHeroBody owner, params string[] keep)
        {
            if (visual == null || owner == null || ImpactFx.GlowMaterial == null) return null;
            RigKit.HideOld(visual, keep);
            var root = new GameObject("Hero Rig (sci-fi)");
            root.transform.SetParent(visual, false);
            var rig = root.AddComponent<HeroRig>();
            rig.controller = owner;
            rig.Assemble();
            if (owner.BodyHealth != null) owner.BodyHealth.Damaged += rig.OnHurt;
            return rig;
        }

        /// <summary>A flinch from outside (the 3D hero falling in lava, bumping into a critter).</summary>
        public void Stagger() => Play(Act.Hurt, 0.03f, 0.12f, 0.2f);

        private void Assemble()
        {
            Material armor = RigKit.Lit(new Color(0.66f, 0.71f, 0.8f), 0.55f, 0.72f);   // Light armor plates.
            Material suit = RigKit.Lit(new Color(0.08f, 0.09f, 0.13f), 0.2f, 0.45f);    // Dark under-suit.
            Material plate = RigKit.Lit(new Color(0.17f, 0.19f, 0.25f), 0.6f, 0.65f);   // Gunmetal details.
            Color rimC = RigKit.RimDeep * 0.6f;   // Subtle: an edge light, not neon tubing.
            const float Rim = 0.012f;
            Transform t = transform;
            var S = PrimitiveType.Sphere; var C = PrimitiveType.Capsule; var B = PrimitiveType.Cube; var Y = PrimitiveType.Cylinder;

            hips = RigKit.Joint("Hips", t, new Vector3(0f, 0.74f, 0f));
            hipsBase = hips.localPosition;
            RigKit.Part("Pelvis", hips, B, new Vector3(0f, -0.02f, 0f), new Vector3(0.34f, 0.16f, 0.22f), suit, default, Rim, rimC);

            for (int s = -1; s <= 1; s += 2)
            {
                Transform hip = RigKit.Joint(s < 0 ? "Hip L" : "Hip R", hips, new Vector3(0.1f * s, -0.06f, 0f));
                RigKit.Part("Thigh", hip, C, new Vector3(0f, -0.16f, 0f), new Vector3(0.15f, 0.17f, 0.15f), suit, default, Rim, rimC);
                RigKit.Part("Thigh Plate", hip, B, new Vector3(0f, -0.14f, 0.07f), new Vector3(0.15f, 0.18f, 0.05f), armor);
                Transform knee = RigKit.Joint("Knee", hip, new Vector3(0f, -0.33f, 0f));
                RigKit.Part("Shin", knee, C, new Vector3(0f, -0.15f, 0f), new Vector3(0.13f, 0.16f, 0.13f), suit, default, Rim, rimC);
                RigKit.Part("Shin Guard", knee, B, new Vector3(0f, -0.14f, 0.06f), new Vector3(0.14f, 0.21f, 0.05f), armor);
                RigKit.Part("Boot", knee, B, new Vector3(0f, -0.33f, 0.04f), new Vector3(0.15f, 0.09f, 0.27f), plate, default, Rim, rimC);
                RigKit.GlowPart("Sole Light", knee, B, new Vector3(0f, -0.375f, 0.04f), new Vector3(0.152f, 0.014f, 0.24f), RigKit.RimDeep);
                if (s < 0) { hipL = hip; kneeL = knee; } else { hipR = hip; kneeR = knee; }
            }

            spine = RigKit.Joint("Spine", hips, new Vector3(0f, 0.04f, 0f));
            chest = RigKit.Joint("Chest", spine, Vector3.zero);
            RigKit.Part("Waist", chest, B, new Vector3(0f, 0.1f, 0f), new Vector3(0.3f, 0.16f, 0.2f), suit, default, Rim, rimC);
            RigKit.Part("Chestplate", chest, B, new Vector3(0f, 0.31f, 0.01f), new Vector3(0.44f, 0.3f, 0.27f), armor, new Vector3(-7f, 0f, 0f), Rim, rimC);
            RigKit.Part("Collar", chest, B, new Vector3(0f, 0.48f, 0f), new Vector3(0.36f, 0.07f, 0.24f), plate);
            coreFront = RigKit.GlowPart("Core Bar (front)", chest, B, new Vector3(0f, 0.31f, 0.155f), new Vector3(0.05f, 0.19f, 0.02f), RigKit.RimBright, new Vector3(-7f, 0f, 0f));
            RigKit.Part("Back Unit", chest, B, new Vector3(0f, 0.33f, -0.18f), new Vector3(0.3f, 0.28f, 0.12f), plate, default, Rim, rimC);
            coreBack = RigKit.GlowPart("Core Bar (back)", chest, B, new Vector3(0f, 0.33f, -0.245f), new Vector3(0.045f, 0.21f, 0.02f), RigKit.RimBright);

            for (int s = -1; s <= 1; s += 2)
            {
                RigKit.Part("Shoulder Pad", chest, S, new Vector3(0.27f * s, 0.45f, 0f), new Vector3(0.2f, 0.15f, 0.21f), armor, new Vector3(0f, 0f, -12f * s), Rim, rimC);
                Transform sh = RigKit.Joint(s < 0 ? "Shoulder L" : "Shoulder R", chest, new Vector3(0.28f * s, 0.42f, 0f));
                RigKit.Part("Upper Arm", sh, C, new Vector3(0f, -0.12f, 0f), new Vector3(0.1f, 0.13f, 0.1f), suit, default, Rim, rimC);
                Transform el = RigKit.Joint("Elbow", sh, new Vector3(0f, -0.25f, 0f));
                RigKit.Part("Gauntlet", el, C, new Vector3(0f, -0.11f, 0f), new Vector3(0.115f, 0.12f, 0.115f), armor, default, Rim, rimC);
                RigKit.Part("Fist", el, S, new Vector3(0f, -0.25f, 0.01f), new Vector3(0.13f, 0.13f, 0.14f), plate, default, Rim, rimC);
                RigKit.GlowPart("Knuckle Light", el, B, new Vector3(0f, -0.26f, 0.07f), new Vector3(0.1f, 0.025f, 0.02f), RigKit.RimDeep);
                if (s < 0) { shoulderL = sh; elbowL = el; } else { shoulderR = sh; elbowR = el; }
            }

            neck = RigKit.Joint("Neck", chest, new Vector3(0f, 0.52f, 0f));
            RigKit.Part("Neck", neck, Y, new Vector3(0f, 0.03f, 0f), new Vector3(0.12f, 0.04f, 0.12f), suit);
            RigKit.Part("Helmet", neck, S, new Vector3(0f, 0.2f, 0f), new Vector3(0.34f, 0.34f, 0.36f), armor, default, Rim, rimC);
            RigKit.Part("Faceplate", neck, B, new Vector3(0f, 0.11f, 0.1f), new Vector3(0.25f, 0.1f, 0.15f), plate, new Vector3(12f, 0f, 0f));
            RigKit.Part("Visor Band", neck, B, new Vector3(0f, 0.21f, 0.14f), new Vector3(0.3f, 0.08f, 0.06f), suit);
            visor = RigKit.GlowPart("Visor Slit", neck, B, new Vector3(0f, 0.21f, 0.155f), new Vector3(0.3f, 0.04f, 0.06f), RigKit.RimBright);
            RigKit.Part("Crest Fin", neck, B, new Vector3(0f, 0.37f, -0.04f), new Vector3(0.035f, 0.11f, 0.26f), plate, new Vector3(22f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                RigKit.Part("Ear Fin", neck, B, new Vector3(0.175f * s, 0.2f, -0.03f), new Vector3(0.03f, 0.1f, 0.15f), plate, new Vector3(-15f, 0f, 0f));
                RigKit.GlowPart("Ear Light", neck, B, new Vector3(0.19f * s, 0.21f, 0.03f), new Vector3(0.008f, 0.07f, 0.02f), RigKit.RimBright);
            }

            // The energy scarf hangs off the back of the neck, but lives OUTSIDE the visual (so it can trail freely).
            scarf = EnergyScarf.Create(controller.BodyRoot, neck, new Vector3(0f, 0.04f, -0.15f), ScarfColor());
        }

        /// <summary>The scarf takes the blade color bought at the Bloom Station; otherwise theme cyan.</summary>
        private static Color ScarfColor()
        {
            Shop.Item item = Shop.Get(Shop.EquippedBlade);
            if (item != null && item.Id != Shop.BladeClassic) return item.BladeColor;
            return RigKit.RimBright;
        }

        private void OnDestroy()
        {
            if (controller != null && controller.BodyHealth != null) controller.BodyHealth.Damaged -= OnHurt;
            if (scarf != null) Destroy(scarf.gameObject);
        }

        // ---------------------------------------------------------------- Actions (called by PlayerCombat)

        public void Punch(int step) => Play(step % 2 == 1 ? Act.PunchR : Act.PunchL, 0.035f, 0.07f, 0.12f);
        public void Kick() => Play(Act.Kick, 0.04f, 0.12f, 0.16f);
        public void DownStrike() => Play(Act.Down, 0.04f, 0.1f, 0.15f);
        public void Ki(bool beam) => Play(beam ? Act.Beam : Act.Ki, 0.04f, beam ? 0.3f : 0.12f, 0.16f);
        public void HeavyCrouch() => Play(Act.Crouch, 0.05f, 0.25f, 0.1f);
        public void HeavyStrike() => Play(Act.Heavy, 0.03f, 0.13f, 0.2f);
        private void OnHurt(DamageInfo _) => Play(Act.Hurt, 0.03f, 0.12f, 0.2f);
        // Combo moves: "hold" is how long the pose stays before easing back out.
        public void Uppercut(float hold) => Play(Act.Uppercut, 0.04f, hold, 0.18f);
        public void Overhead(float hold) => Play(Act.Overhead, 0.06f, hold, 0.08f);   // Meteor Smash: fists locked overhead.
        public void Dive(float hold) => Play(Act.Dive, 0.04f, hold, 0.2f);            // Meteor Smash: diving down.
        public void Comet(float hold) => Play(Act.Comet, 0.03f, hold, 0.16f);         // Comet Rush: superman punch.
        public void Tuck(float hold) => Play(Act.Tuck, 0.03f, hold, 0.2f);            // Bouncing off a stomped critter.

        private void Play(Act a, float fadeIn, float hold, float fadeOut)
        {
            act = a; actAge = 0f; actIn = fadeIn; actHold = hold; actOut = fadeOut;
        }

        internal static Pose ActionPose(Act a)
        {
            switch (a)
            {
                case Act.PunchR: return new Pose { SpineX = 10f, SpineY = -20f, UaR = -90f, ElR = -4f, UzR = -4f, UaL = -25f, ElL = -118f, UzL = 10f, ThL = -25f, ThR = 20f, KnL = 20f, KnR = 10f };
                case Act.PunchL: return new Pose { SpineX = 10f, SpineY = 20f, UaL = -90f, ElL = -4f, UzL = 4f, UaR = -25f, ElR = -118f, UzR = -10f, ThL = -25f, ThR = 20f, KnL = 20f, KnR = 10f };
                case Act.Kick: return new Pose { SpineX = -16f, SpineY = -10f, NeckX = 12f, UaL = -50f, UaR = 30f, UzL = 15f, UzR = -25f, ElL = -100f, ElR = -40f, ThR = -100f, KnR = 4f, ThL = 8f, KnL = 18f };
                case Act.Down: return new Pose { SpineX = 32f, NeckX = 10f, UaL = -25f, UaR = -25f, UzL = 8f, UzR = -8f, ElL = -5f, ElR = -5f, ThL = -65f, ThR = -40f, KnL = 105f, KnR = 95f };
                case Act.Ki: return new Pose { SpineX = -6f, UaL = -86f, UaR = -86f, UzL = -6f, UzR = 6f, ElL = -6f, ElR = -6f, ThL = -25f, ThR = 25f, KnL = 22f, KnR = 8f };
                case Act.Beam: return new Pose { HipsY = -0.06f, SpineX = -10f, NeckX = 6f, UaL = -84f, UaR = -84f, UzL = -9f, UzR = 9f, ElL = -4f, ElR = -4f, ThL = -35f, ThR = 35f, KnL = 35f, KnR = 10f };
                case Act.Crouch: return new Pose { HipsY = -0.2f, SpineX = 20f, NeckX = -14f, SpineY = 14f, UaR = 50f, ElR = -115f, UzR = -6f, UaL = -60f, ElL = -70f, UzL = 12f, ThL = -60f, ThR = -15f, KnL = 92f, KnR = 75f };
                case Act.Heavy: return new Pose { HipsY = -0.06f, SpineX = 32f, NeckX = -20f, SpineY = -28f, UaR = -94f, ElR = 0f, UzR = -2f, UaL = 45f, ElL = -60f, UzL = 15f, ThL = -62f, ThR = 45f, KnL = 35f, KnR = 6f };
                case Act.Hurt: return Flinch;
                case Act.Uppercut: return new Pose { SpineX = -14f, SpineY = -22f, NeckX = -12f, UaR = -172f, ElR = -4f, UzR = -6f, UaL = 25f, ElL = -95f, UzL = 12f, ThL = -75f, KnL = 85f, ThR = 12f, KnR = 12f };
                case Act.Overhead: return new Pose { SpineX = -18f, NeckX = -10f, UaL = -168f, UaR = -168f, UzL = 6f, UzR = -6f, ElL = -45f, ElR = -45f, ThL = -62f, ThR = -40f, KnL = 105f, KnR = 95f };
                case Act.Dive: return new Pose { SpineX = 42f, NeckX = -24f, UaL = -30f, UaR = -30f, UzL = 4f, UzR = -4f, ElL = -8f, ElR = -8f, ThL = -12f, ThR = 22f, KnL = 65f, KnR = 75f };
                case Act.Comet: return new Pose { HipsY = -0.04f, SpineX = 55f, NeckX = -42f, UaR = -150f, ElR = -3f, UzR = -3f, UaL = 45f, ElL = -30f, UzL = 10f, ThL = 40f, ThR = 72f, KnL = 30f, KnR = 60f };
                case Act.Tuck: return new Pose { HipsY = 0.04f, SpineX = 18f, NeckX = -10f, UaL = -150f, UaR = -150f, UzL = 30f, UzR = -30f, ElL = -20f, ElR = -20f, ThL = -95f, ThR = -85f, KnL = 120f, KnR = 115f };
                default: return Guard;
            }
        }

        // ---------------------------------------------------------------- Animate

        private void LateUpdate()
        {
            if (controller == null || controller.BodyRoot == null) return;
            float dt = Time.deltaTime;   // Game time: a hit-stop freezes the pose at its peak.
            float time = Time.time;

            Vector2 v = controller.BodyVelocity;
            bool planet = !controller.BodyPlanar;   // The 3D planet hero: bigger, bouncier strides seen from behind.
            float speed01 = controller.BodyGrounded ? Mathf.Clamp01(Mathf.Abs(v.x) / (planet ? 6f : 7.5f)) : 0f;
            bool charging = controller.BodyPowering;
            float k = 1f - Mathf.Exp(-14f * dt);
            locoRun = Mathf.Lerp(locoRun, speed01, k);
            locoAir = Mathf.Lerp(locoAir, controller.BodyGrounded ? 0f : 1f, k);
            locoDash = Mathf.Lerp(locoDash, controller.BodyDashing ? 1f : 0f, 1f - Mathf.Exp(-30f * dt));
            locoPower = Mathf.Lerp(locoPower, charging ? 1f : 0f, k);

            // ---- Locomotion ----
            Pose p = Guard;
            // Idle breathing sway.
            p.SpineX += Mathf.Sin(time * 2.4f) * 1.5f;
            p.UaL += Mathf.Sin(time * 2.4f + 0.5f) * 3f;
            p.UaR += Mathf.Sin(time * 2.4f + 1.1f) * 3f;

            if (locoRun > 0.01f)
            {
                runPhase += Mathf.Abs(v.x) * dt * (planet ? 2.3f : 2.1f);
                float sL = Mathf.Sin(runPhase), sR = Mathf.Sin(runPhase + Mathf.PI);
                float amp = planet ? 1.3f : 1f;
                var run = new Pose
                {
                    HipsY = -0.03f + Mathf.Abs(Mathf.Cos(runPhase)) * (planet ? 0.08f : 0.04f),
                    SpineX = planet ? 14f : 16f, NeckX = -8f, SpineY = sL * 8f * amp,
                    ThL = -42f * amp * sL - 5f, ThR = -42f * amp * sR - 5f,
                    KnL = 20f + Mathf.Max(0f, -sL) * 75f * amp, KnR = 20f + Mathf.Max(0f, -sR) * 75f * amp,   // Tuck on the back-swing.
                    UaL = 38f * amp * sL - 10f, UaR = 38f * amp * sR - 10f, UzL = 8f, UzR = -8f,             // Arms counter-swing.
                    ElL = -85f, ElR = -85f,
                };
                p = Pose.Lerp(p, run, locoRun);
            }
            p = Pose.Lerp(p, Air, locoAir);
            p = Pose.Lerp(p, Power, locoPower);
            p = Pose.Lerp(p, Dash, locoDash);

            // ---- Action on top ----
            if (act != Act.None)
            {
                actAge += dt;
                float w;
                if (actAge < actIn) w = FxKit.EaseOut(actAge / actIn);
                else if (actAge < actIn + actHold) w = 1f;
                else w = 1f - FxKit.EaseOut((actAge - actIn - actHold) / actOut);
                if (actAge >= actIn + actHold + actOut) { act = Act.None; w = 0f; }
                if (w > 0f) p = Pose.Lerp(p, ActionPose(act), w);
            }

            float splay = planet ? Tricks(dt, v, ref p) : 0f;
            Apply(p, time);
            if (splay != 0f)
            {
                hipL.localRotation = Quaternion.Euler(0f, 0f, -splay) * hipL.localRotation;
                hipR.localRotation = Quaternion.Euler(0f, 0f, splay) * hipR.localRotation;
            }
            scarf?.Tick(controller.BodyBack, controller.BodyPlanar, controller.BodyDashing);
        }

        /// <summary>
        /// While running on a planet, every few seconds: two skips (knee up, opposite arm high) ; Shift (via Cartwheel())
        /// turns the rig side-on and wheels it over along the run, arms and legs spread. Visual only: the body keeps running.
        /// Returns how far to splay the legs sideways.
        /// </summary>
        /// <summary>Planet only: a real cartwheel (turn side-on, hands down, wheel over along the run). Shift calls it.</summary>
        public void Cartwheel()
        {
            if (controller.BodyPlanar || act != Act.None) return;
            trick = Trick.Cartwheel;
            trickLen = 0.55f;
            trickAge = 0f;
            runTime = 0f;
            Sfx.Play(SfxType.Swing, 0.3f, 0.85f);
        }

        private float Tricks(float dt, Vector2 v, ref Pose p)
        {
            bool running = controller.BodyGrounded && Mathf.Abs(v.x) > 4.5f && !controller.BodyDashing && act == Act.None;
            // A skip drops if you jump, stop or attack; a cartwheel (from Shift) plays out unless you attack.
            if (trick == Trick.Skip && !running) trick = Trick.None;
            if (trick == Trick.Cartwheel && act != Act.None) trick = Trick.None;
            if (trick == Trick.None)
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                runTime = running ? runTime + dt : 0f;
                if (runTime < nextTrickAt) return 0f;
                runTime = 0f;
                nextTrickAt = Random.Range(3.5f, 8f);
                trick = Trick.Skip;   // (Cartwheels are on Shift now.)
                trickLen = 0.75f;
                trickAge = 0f;
            }

            trickAge += dt;
            float k = Mathf.Clamp01(trickAge / trickLen);
            float blend = Mathf.Clamp01(Mathf.Min(trickAge, trickLen - trickAge) / 0.08f);
            float splay = 0f;
            if (trick == Trick.Skip)
            {
                float hops = k * 2f;
                int side = hops < 1f ? 1 : -1;
                float h = Mathf.Sin(Mathf.Repeat(hops, 1f) * Mathf.PI);
                var skip = new Pose
                {
                    SpineX = 6f, NeckX = -6f,
                    ThL = side > 0 ? -85f * h : 12f, KnL = side > 0 ? 95f * h : 10f,
                    ThR = side < 0 ? -85f * h : 12f, KnR = side < 0 ? 95f * h : 10f,
                    UaR = side > 0 ? -150f : 35f, UaL = side < 0 ? -150f : 35f,
                    UzL = 14f, UzR = -14f, ElL = -40f, ElR = -40f,
                };
                p = Pose.Lerp(p, skip, blend);
                transform.localPosition = Vector3.up * h * 0.28f;
                transform.localRotation = Quaternion.identity;
            }
            else
            {
                float e = k * k * (3f - 2f * k);   // Smoothstep: push off, wheel over, land.
                var wheel = new Pose
                {
                    SpineX = 0f, UaL = -172f, UaR = -172f, UzL = 32f, UzR = -32f, ElL = -4f, ElR = -4f,
                    ThL = -6f, ThR = 6f, KnL = 4f, KnR = 4f,
                };
                p = Pose.Lerp(p, wheel, blend);
                splay = 40f * blend;   // Star shape: legs wide.
                // Turn side-on, then wheel over the run direction (head leads forward, hands plant, feet follow).
                float side = Mathf.Clamp01(Mathf.Min(trickAge, trickLen - trickAge) / 0.1f);
                side = side * side * (3f - 2f * side);
                var pivot = new Vector3(0f, 0.9f, 0f);
                Quaternion r = Quaternion.Euler(360f * e, 0f, 0f) * Quaternion.Euler(0f, 90f * side, 0f);
                transform.localRotation = r;
                transform.localPosition = pivot - r * pivot + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.35f;
            }
            if (trickAge >= trickLen)
            {
                trick = Trick.None;
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }
            return splay;
        }

        private void Apply(in Pose p, float time)
        {
            hips.localPosition = hipsBase + new Vector3(0f, p.HipsY, 0f);
            spine.localRotation = Quaternion.Euler(p.SpineX, p.SpineY, 0f);
            neck.localRotation = Quaternion.Euler(p.NeckX - p.SpineX * 0.35f, -p.SpineY * 0.4f, 0f);   // Head stays on target.
            // Splay values are "+ = outward" for the left arm; Unity applies Z first, so outward is -Z on the left.
            shoulderL.localRotation = Quaternion.Euler(p.UaL, 0f, -p.UzL);
            shoulderR.localRotation = Quaternion.Euler(p.UaR, 0f, -p.UzR);
            elbowL.localRotation = Quaternion.Euler(p.ElL, 0f, 0f);
            elbowR.localRotation = Quaternion.Euler(p.ElR, 0f, 0f);
            hipL.localRotation = Quaternion.Euler(p.ThL, 0f, 0f);
            hipR.localRotation = Quaternion.Euler(p.ThR, 0f, 0f);
            kneeL.localRotation = Quaternion.Euler(p.KnL, 0f, 0f);
            kneeR.localRotation = Quaternion.Euler(p.KnR, 0f, 0f);

            // Breathing: the chest swells a touch.
            float breath = Mathf.Sin(time * 2.4f);
            chest.localScale = new Vector3(1f + breath * 0.015f, 1f + breath * 0.025f, 1f + breath * 0.02f);

            // Visor and cores pulse; flare while powering up or mid-attack.
            float flare = Mathf.Max(locoPower, act == Act.None || act == Act.Hurt ? 0f : 0.6f);
            float pulse = 0.8f + 0.25f * Mathf.Sin(time * 3.2f) + flare * 0.6f;
            FxKit.Tint(visor, RigKit.RimBright * pulse);
            FxKit.Tint(coreFront, RigKit.RimBright * (0.7f + 0.2f * Mathf.Sin(time * 2.4f) + flare * 0.7f));
            FxKit.Tint(coreBack, RigKit.RimBright * (0.7f + 0.2f * Mathf.Sin(time * 2.4f + 1f) + flare * 0.7f));
        }
    }

    /// <summary>
    /// A glowing ribbon tied to the neck: a follow-the-leader chain with light gravity, a steady breeze
    /// streaming it backward and a traveling wave, so it flows when idle and whips straight back in a dash.
    /// </summary>
    public class EnergyScarf : MonoBehaviour
    {
        private const int Count = 9;
        private const float Segment = 0.14f;
        private Transform anchor;
        private Vector3 anchorLocal, lastAnchor;
        private readonly Vector3[] points = new Vector3[Count];
        private readonly Vector3[] prev = new Vector3[Count];
        private LineRenderer line;
        private bool started;

        public static EnergyScarf Create(Transform owner, Transform anchor, Vector3 local, Color color)
        {
            var go = new GameObject("Energy Scarf");
            go.transform.SetParent(owner, false);
            var s = go.AddComponent<EnergyScarf>();
            s.anchor = anchor;
            s.anchorLocal = local;
            s.line = FxKit.Line("Ribbon", go.transform, Count);
            s.line.useWorldSpace = true;
            s.line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.75f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.12f));
            s.line.widthMultiplier = 0.13f;
            s.line.numCapVertices = 3;
            var g = new Gradient();
            float m = Mathf.Max(color.r, Mathf.Max(color.g, Mathf.Max(color.b, 0.001f)));
            Color hue = new Color(color.r / m, color.g / m, color.b / m, 1f);
            Color deep = Color.Lerp(hue, new Color(0.12f, 0.71f, 1f), 0.35f);
            g.SetKeys(new[] { new GradientColorKey(Color.Lerp(hue, Color.white, 0.15f), 0f), new GradientColorKey(hue, 0.35f), new GradientColorKey(deep, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
            s.line.colorGradient = g;
            FxKit.Tint(s.line, new Color(1.3f, 1.3f, 1.3f, 1f));
            return s;
        }

        /// <summary>back = the world direction behind the hero; planar = side view (keep the ribbon in the screen plane).</summary>
        public void Tick(Vector3 back, bool planar, bool dashing)
        {
            if (anchor == null || line == null) return;
            Vector3 a = anchor.TransformPoint(anchorLocal);
            if (planar) a.z = transform.position.z + 0.3f;   // Behind the body.
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            back.y = 0f;
            back = back.sqrMagnitude > 0.0001f ? back.normalized : Vector3.left;

            if (!started || (a - lastAnchor).sqrMagnitude > 2.25f)
            {
                // First frame or a teleport (chase flash-step, respawn): lay it out straight behind.
                for (int i = 0; i < Count; i++) points[i] = prev[i] = a + back * (Segment * i) + Vector3.down * (0.02f * i);
                started = true;
            }
            lastAnchor = a;

            float time = Time.time;
            points[0] = a;
            prev[0] = a;
            for (int i = 1; i < Count; i++)
            {
                Vector3 vel = (points[i] - prev[i]) * (dashing ? 0.8f : 0.9f);
                prev[i] = points[i];
                float along = i / (float)(Count - 1);
                // Breeze streams it back; the wave travels down its length; light "energy" gravity.
                Vector3 accel = back * 2.2f + Vector3.up * (Mathf.Sin(time * 5f - i * 0.8f) * 3.2f * along) + Vector3.down * 4.5f;
                if (dashing) accel += back * 30f;   // Whip it straight back.
                points[i] += vel + accel * (dt * dt);
                if (planar) points[i].z = a.z;
            }
            for (int i = 1; i < Count; i++)
            {
                Vector3 d = points[i] - points[i - 1];
                float len = d.magnitude;
                points[i] = points[i - 1] + (len > 0.0001f ? d / len : back) * Segment;
            }
            line.SetPositions(points);
        }
    }
}

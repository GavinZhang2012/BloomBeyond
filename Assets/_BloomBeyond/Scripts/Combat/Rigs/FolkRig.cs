using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Combat.Rigs
{
    /// <summary>Which people / creature a FolkRig looks like.</summary>
    public enum FolkLook
    {
        Toad, Raider, Crow, Knight, Echo,          // Story-fight people (bandits, raiders, the Squall, hollow knights).
        Frog, Nomad, Bird, Moth,                   // Planet villagers.
        Mudjaw, Golem, Corvus,                     // Special characters.
        Forge, Gale, Android,                      // The three rivals (Brakka, Zephyra, K-7 Kestrel).
    }

    /// <summary>What they carry in their right hand.</summary>
    public enum FolkGear { None, Sword, Launcher, Staff, Hammer, Horn, Brush, Fan, Blaster, Lantern }

    /// <summary>Body poses a driver can hold (State) or flash for a moment (Play).</summary>
    public enum FolkAct { Idle, Windup, Slash, Recover, Aim, Throw, Brace, Pant, Cheer, Talk, Charge, Stunned, Hurt, Cast, Point, Bow, Slam, Spin, Dance }

    public struct FolkStyle
    {
        public FolkLook Look;
        public Color Skin, Cloth, Trim;
        public Color Glow;          // HDR accent (eyes, seams, gear).
        public float Size;          // Overall scale (1 = a 1.75 m person).
        public float Bulk;          // 1 = normal build, 1.5 = a brute.
        public FolkGear Gear;
        public bool Shield, Cape;
        public float Rim;           // > 0: outline in the glow color (combat characters).
    }

    /// <summary>
    /// A code-built, procedurally animated character for every person and creature in the game: villagers, bandits,
    /// raiders, crows, knights, the special characters and the rivals. Same rules as the hero rig: primitive meshes,
    /// no colliders (it never touches gameplay), built facing +Z with its feet on y = 0, under whatever "visual"
    /// transform the gameplay script already turns and squashes.
    ///
    /// Drive it by assigning the Func hooks (Speed, Air, State) or by calling Play(act) for a quick gesture.
    /// "Source" hooks mirror parts of the old placeholder model the gameplay script still toggles (the swing
    /// tell glow, a shield that breaks, an armor shell that cracks), so no gameplay code has to know about the rig.
    /// </summary>
    public class FolkRig : MonoBehaviour
    {
        // ---------------------------------------------------------------- Pose

        private struct Pose
        {
            public float HipsY, SpineX, SpineY, SpineZ, NeckX, NeckY;
            public float UaL, UaR, UzL, UzR, ElL, ElR;
            public float ThL, ThR, KnL, KnR;
            public float Wing;   // 0 folded .. 1 spread.

            public static Pose Lerp(in Pose a, in Pose b, float t) => new Pose
            {
                HipsY = Mathf.Lerp(a.HipsY, b.HipsY, t), SpineX = Mathf.Lerp(a.SpineX, b.SpineX, t), SpineY = Mathf.Lerp(a.SpineY, b.SpineY, t),
                SpineZ = Mathf.Lerp(a.SpineZ, b.SpineZ, t), NeckX = Mathf.Lerp(a.NeckX, b.NeckX, t), NeckY = Mathf.Lerp(a.NeckY, b.NeckY, t),
                UaL = Mathf.Lerp(a.UaL, b.UaL, t), UaR = Mathf.Lerp(a.UaR, b.UaR, t), UzL = Mathf.Lerp(a.UzL, b.UzL, t), UzR = Mathf.Lerp(a.UzR, b.UzR, t),
                ElL = Mathf.Lerp(a.ElL, b.ElL, t), ElR = Mathf.Lerp(a.ElR, b.ElR, t), ThL = Mathf.Lerp(a.ThL, b.ThL, t), ThR = Mathf.Lerp(a.ThR, b.ThR, t),
                KnL = Mathf.Lerp(a.KnL, b.KnL, t), KnR = Mathf.Lerp(a.KnR, b.KnR, t), Wing = Mathf.Lerp(a.Wing, b.Wing, t),
            };
        }

        private static readonly Pose Rest = new Pose { UaL = -6f, UaR = -6f, UzL = 9f, UzR = 9f, ElL = -18f, ElR = -18f, KnL = 4f, KnR = 4f };
        private static readonly Pose AirPose = new Pose { SpineX = 6f, UaL = -45f, UaR = -30f, UzL = 30f, UzR = 30f, ElL = -50f, ElR = -40f, ThL = -45f, ThR = 10f, KnL = 70f, KnR = 40f, Wing = 1f };

        private static Pose ActPose(FolkAct a, float t)
        {
            float wob = Mathf.Sin(t * 9f);
            switch (a)
            {
                case FolkAct.Windup: return new Pose { HipsY = -0.05f, SpineX = -12f, SpineY = 25f, NeckX = 8f, UaR = -165f, ElR = -35f, UzR = 10f, UaL = -50f, ElL = -60f, UzL = 15f, ThL = -25f, ThR = 20f, KnL = 25f, KnR = 15f };
                case FolkAct.Slash: return new Pose { HipsY = -0.08f, SpineX = 24f, SpineY = -25f, NeckX = -15f, UaR = -55f, ElR = -4f, UzR = 6f, UaL = 30f, ElL = -40f, UzL = 20f, ThL = -45f, ThR = 30f, KnL = 40f, KnR = 8f };
                case FolkAct.Recover: return new Pose { HipsY = -0.06f, SpineX = 28f, NeckX = -18f, UaR = 15f, ElR = -10f, UzR = 12f, UaL = 10f, ElL = -15f, UzL = 12f, ThL = -15f, ThR = 10f, KnL = 25f, KnR = 15f };
                case FolkAct.Aim: return new Pose { SpineX = -4f, SpineY = 12f, UaR = -88f, ElR = -6f, UzR = 4f, UaL = -70f, ElL = -45f, UzL = -10f, ThL = -18f, ThR = 18f, KnL = 12f, KnR = 8f };
                case FolkAct.Throw: return new Pose { SpineX = 18f, SpineY = -18f, UaR = -70f, ElR = -2f, UaL = 20f, ElL = -30f, UzL = 18f, ThL = -30f, ThR = 25f, KnL = 25f, KnR = 6f };
                case FolkAct.Brace: return new Pose { HipsY = -0.05f, SpineX = 8f, UaL = -80f, ElL = -75f, UzL = -18f, UaR = -20f, ElR = -60f, UzR = 10f, ThL = -20f, ThR = 20f, KnL = 25f, KnR = 18f };
                case FolkAct.Pant: return new Pose { HipsY = -0.08f + Mathf.Abs(Mathf.Sin(t * 6f)) * 0.03f, SpineX = 32f + Mathf.Sin(t * 6f) * 4f, NeckX = -10f, UaL = 15f, UaR = 15f, UzL = 15f, UzR = 15f, ElL = -10f, ElR = -10f, ThL = -10f, ThR = 10f, KnL = 25f, KnR = 25f };
                case FolkAct.Cheer: return new Pose { HipsY = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.06f, SpineX = -8f, NeckX = -12f, UaL = -165f + Mathf.Sin(t * 7f) * 15f, UaR = -165f - Mathf.Sin(t * 7f) * 15f, UzL = 20f, UzR = 20f, ElL = -20f, ElR = -20f, KnL = 10f, KnR = 10f, Wing = 1f };
                case FolkAct.Talk: return new Pose { SpineX = 4f, SpineY = Mathf.Sin(t * 1.7f) * 6f, NeckX = Mathf.Sin(t * 2.6f) * 4f, UaR = -55f + Mathf.Sin(t * 3.1f) * 18f, ElR = -75f + Mathf.Sin(t * 2.3f) * 15f, UzR = 18f, UaL = -12f, ElL = -25f, UzL = 12f, KnL = 4f, KnR = 6f };
                case FolkAct.Charge: return new Pose { HipsY = -0.06f, SpineX = 38f, NeckX = -28f, UaL = 45f, UaR = 45f, UzL = 12f, UzR = 12f, ElL = -30f, ElR = -30f, ThL = -40f, ThR = 35f, KnL = 60f, KnR = 20f };
                case FolkAct.Stunned: return new Pose { HipsY = -0.12f, SpineX = -10f + wob * 6f, SpineZ = wob * 10f, NeckX = 12f, NeckY = wob * 20f, UaL = 10f, UaR = 10f, UzL = 35f, UzR = 35f, ElL = -10f, ElR = -10f, ThL = -10f, ThR = 10f, KnL = 35f, KnR = 30f };
                case FolkAct.Hurt: return new Pose { HipsY = -0.04f, SpineX = -24f, NeckX = -16f, UaL = -100f, UaR = -90f, UzL = 25f, UzR = 25f, ElL = -50f, ElR = -60f, ThL = 10f, ThR = 25f, KnL = 25f, KnR = 15f };
                case FolkAct.Cast: return new Pose { HipsY = -0.04f, SpineX = -14f, NeckX = -10f, UaL = -150f, UaR = -150f, UzL = 25f, UzR = 25f, ElL = -15f, ElR = -15f, ThL = -15f, ThR = 15f, KnL = 15f, KnR = 15f, Wing = 1f };
                case FolkAct.Point: return new Pose { SpineY = 10f, UaR = -95f, ElR = -2f, UzR = 2f, UaL = -10f, ElL = -30f, UzL = 12f, ThL = -8f, ThR = 8f, KnL = 6f, KnR = 4f };
                case FolkAct.Bow: return new Pose { HipsY = -0.03f, SpineX = 40f, NeckX = 15f, UaL = 10f, UaR = -40f, ElL = -10f, ElR = -100f, UzL = 10f, UzR = -10f, KnL = 8f, KnR = 8f };
                case FolkAct.Slam: return new Pose { HipsY = -0.2f, SpineX = 40f, NeckX = -22f, UaL = -60f, UaR = -60f, UzL = 6f, UzR = 6f, ElL = -5f, ElR = -5f, ThL = -70f, ThR = 30f, KnL = 95f, KnR = 60f };
                case FolkAct.Spin: return new Pose { SpineY = t * 1440f % 360f, UaL = -90f, UaR = -90f, UzL = 80f, UzR = 80f, ElL = -5f, ElR = -5f, ThL = -20f, ThR = 10f, KnL = 30f, KnR = 15f, Wing = 1f };
                case FolkAct.Dance: return new Pose { HipsY = Mathf.Abs(Mathf.Sin(t * 5f)) * 0.05f, SpineZ = Mathf.Sin(t * 2.5f) * 10f, SpineY = Mathf.Sin(t * 2.5f) * 20f, UaL = -120f + Mathf.Sin(t * 5f) * 40f, UaR = -60f - Mathf.Sin(t * 5f) * 40f, UzL = 30f, UzR = 30f, ElL = -50f, ElR = -50f, ThL = Mathf.Sin(t * 5f) * 25f, ThR = -Mathf.Sin(t * 5f) * 25f, KnL = 20f, KnR = 20f, Wing = 0.6f };
                default: return Rest;
            }
        }

        // ---------------------------------------------------------------- Hooks (drivers)

        /// <summary>Horizontal speed in m/s (walk cycle and lean). Null = measured from TrackMotion.</summary>
        public Func<float> Speed;
        public Func<bool> Air;
        /// <summary>The held body state (Idle walks/breathes).</summary>
        public Func<FolkAct> State;
        /// <summary>Measures speed from this transform's movement when Speed isn't set.</summary>
        public Transform TrackMotion;
        /// <summary>The old model's glowing "about to swing" tell: its visibility and scale light up the rig's tell.</summary>
        public Transform TellSource;
        /// <summary>The old shield / armor objects: the rig's versions follow their on/off state (broken = gone).</summary>
        public GameObject ShieldSource, ArmorSource;
        /// <summary>0..1 extra glow on the eyes / gear (charging up, a special move).</summary>
        public Func<float> Flare;

        public FolkStyle Style { get; private set; }
        public Transform GearTip { get; private set; }
        public Transform Head => neck;
        public Transform HandR => handR;

        // ---------------------------------------------------------------- Parts

        private Transform hips, spine, chest, neck;
        private Transform shL, shR, elL, elR, hipL, hipR, knL, knR, handR, handL;
        private Transform wingL, wingR, tail;
        private readonly List<Transform> cape = new List<Transform>();
        private readonly List<Transform> eyes = new List<Transform>();
        private readonly List<(MeshRenderer r, Color c)> glows = new List<(MeshRenderer, Color)>();
        private MeshRenderer tellGlow;
        private GameObject shieldGo, armorGo;
        private Vector3 hipsBase, lastTrack;
        private bool critter;
        private float phase, speedSmooth, airSmooth, stateW, blinkAt, blinkT, wingFlap;
        private FolkAct heldState = FolkAct.Idle, shownState = FolkAct.Idle;
        private FolkAct act = FolkAct.Idle;
        private float actAge, actHold;
        private float seed;
        private FolkToon toon;
        private GameObject custom;   // TRELLIS body prefab, if this character has one.

        // ---------------------------------------------------------------- Building

        /// <summary>Builds a rig under 'parent' (its feet at parent's origin, facing parent's +Z).</summary>
        public static FolkRig Build(Transform parent, FolkStyle style, string name = "Folk Rig")
        {
            if (parent == null || ImpactFx.GlowMaterial == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<FolkRig>();
            if (style.Size <= 0f) style.Size = 1f;
            if (style.Bulk <= 0f) style.Bulk = 1f;
            rig.Style = style;
            rig.seed = UnityEngine.Random.value * 10f;
            rig.custom = TrellisBody(parent, style);
            if (FolkToon.Wanted(style))
            {
                // 3D planets: a Mixamo-animated toon villager instead of the code-built body.
                rig.toon = FolkToon.Build(go.transform, style, rig.custom);
                if (rig.toon != null)
                {
                    rig.neck = rig.toon.Head;
                    rig.handR = rig.toon.HandR;
                    rig.GearTip = rig.toon.HandR;
                    return rig;
                }
            }
            else if (FolkToon.WantedFighter(style))
            {
                // Story fighters and rivals: the Mixamo body, dressed in their own head, wings, armor and weapon.
                go.transform.localScale = Vector3.one * style.Size;
                rig.toon = FolkToon.BuildFighter(go.transform, style, rig.custom);
                if (rig.toon != null && rig.DressToon()) return rig;
                if (rig.toon != null) { Destroy(rig.toon.Anim.gameObject); rig.toon = null; }
            }
            rig.Assemble();
            return rig;
        }

        /// <summary>
        /// The character's TRELLIS body (Resources/Characters/Trellis, made by the editor's TrellisCharacters tool),
        /// or null: the rivals by their look (Corvus, Brakka), anyone else by their object's name, so a villager
        /// called "Lumen" uses Lumen.prefab. "Corvus (Ember Pass)" counts as "Corvus"; spaces are dropped.
        /// </summary>
        private static GameObject TrellisBody(Transform parent, FolkStyle style)
        {
            if (style.Look == FolkLook.Corvus) return ToonCharacter.CustomBody("Corvus");
            if (style.Look == FolkLook.Forge) return ToonCharacter.CustomBody("Brakka");
            for (Transform t = parent; t != null; t = t.parent)
            {
                string n = t.name;
                int cut = n.IndexOf(" (");
                if (cut > 0) n = n.Substring(0, cut);
                n = n.Replace(" ", "");
                if (n.Length == 0 || n == HeroAvatar.CustomKey) continue;   // Never the hero's body on someone else.
                GameObject body = ToonCharacter.CustomBody(n);
                if (body != null) return body;
            }
            return null;
        }

        private static readonly PrimitiveType S = PrimitiveType.Sphere, C = PrimitiveType.Capsule, B = PrimitiveType.Cube, Y = PrimitiveType.Cylinder;

        private MeshRenderer Part(string n, Transform p, PrimitiveType t, Vector3 pos, Vector3 size, Material m, Vector3 euler = default, bool rim = false)
        {
            float r = rim ? Style.Rim : 0f;
            return RigKit.Part(n, p, t, pos, size, m, euler, r, Style.Glow * 0.35f);
        }

        private MeshRenderer Part(string n, Transform p, Mesh mesh, Vector3 pos, Vector3 size, Material m, Vector3 euler = default, bool rim = false)
        {
            float r = rim ? Style.Rim : 0f;
            return RigKit.Part(n, p, mesh, pos, size, m, euler, r, Style.Glow * 0.35f);
        }

        private MeshRenderer Glow(string n, Transform p, PrimitiveType t, Vector3 pos, Vector3 size, Color hdr, Vector3 euler = default)
        {
            MeshRenderer r = RigKit.GlowPart(n, p, t, pos, size, hdr, euler);
            glows.Add((r, hdr));
            return r;
        }

        private void Assemble()
        {
            FolkLook look = Style.Look;
            critter = look == FolkLook.Frog || look == FolkLook.Nomad || look == FolkLook.Bird || look == FolkLook.Moth;
            float bulk = Style.Bulk;
            if (look == FolkLook.Mudjaw || look == FolkLook.Golem) bulk = Mathf.Max(bulk, 1.7f);
            if (look == FolkLook.Forge) bulk = Mathf.Max(bulk, 1.3f);
            transform.localScale = Vector3.one * Style.Size;

            Material skin = RigKit.Lit(Style.Skin, look == FolkLook.Knight || look == FolkLook.Echo || look == FolkLook.Android ? 0.5f : 0.05f, look == FolkLook.Knight || look == FolkLook.Echo ? 0.85f : 0.4f);
            Material cloth = RigKit.Lit(Style.Cloth, 0.05f, 0.3f);
            Material trim = RigKit.Lit(Style.Trim, 0.5f, 0.6f);
            Material dark = RigKit.Lit(new Color(0.04f, 0.04f, 0.06f), 0.2f, 0.7f);
            bool rim = Style.Rim > 0f;

            // Proportions.
            float hipY = critter ? 0.34f : look == FolkLook.Mudjaw || look == FolkLook.Golem ? 0.62f : 0.8f;
            float thigh = critter ? 0.15f : (hipY - 0.06f) * 0.5f;
            float shin = critter ? 0.17f : thigh;
            float legW = critter ? 0.14f : 0.13f * Mathf.Lerp(1f, bulk, 0.6f);
            float hipW = critter ? 0.16f : 0.1f * bulk;

            hips = RigKit.Joint("Hips", transform, new Vector3(0f, hipY, 0f));
            hipsBase = hips.localPosition;

            // Legs.
            for (int s = -1; s <= 1; s += 2)
            {
                Transform hip = RigKit.Joint(s < 0 ? "Hip L" : "Hip R", hips, new Vector3(hipW * s, -0.03f, 0f));
                Part("Thigh", hip, C, new Vector3(0f, -thigh * 0.5f, 0f), new Vector3(legW, thigh * 0.55f, legW), look == FolkLook.Golem ? skin : cloth, default, rim);
                Transform knee = RigKit.Joint("Knee", hip, new Vector3(0f, -thigh, 0f));
                Part("Shin", knee, C, new Vector3(0f, -shin * 0.5f, 0f), new Vector3(legW * 0.9f, shin * 0.55f, legW * 0.9f), critter ? skin : look == FolkLook.Golem ? skin : trim, default, rim);
                Vector3 foot = new Vector3(critter ? legW * 1.8f : legW * 1.2f, 0.08f, critter ? legW * 2.6f : 0.26f * Mathf.Lerp(1f, bulk, 0.5f));
                if (look == FolkLook.Frog)   // Sculpted webbed foot (Blender).
                    Part("Foot", knee, RigKit.Model("Frog_Foot"), new Vector3(0f, -shin + 0.01f, 0.1f), new Vector3(0.3f, 0.07f, 0.36f), skin);
                else
                    Part("Foot", knee, look == FolkLook.Golem ? B : S, new Vector3(0f, -shin - 0.01f, foot.z * 0.25f), foot, look == FolkLook.Bird ? skin : dark, default, rim);
                if (look == FolkLook.Android || look == FolkLook.Knight || look == FolkLook.Echo)
                    Glow("Shin Light", knee, B, new Vector3(0f, -shin * 0.45f, legW * 0.45f), new Vector3(legW * 0.3f, shin * 0.5f, 0.015f), Style.Glow * 0.8f);
                if (s < 0) { hipL = hip; knL = knee; } else { hipR = hip; knR = knee; }
            }

            spine = RigKit.Joint("Spine", hips, new Vector3(0f, 0.03f, 0f));
            chest = RigKit.Joint("Chest", spine, Vector3.zero);

            // Torso.
            float shoulderY, shoulderW, neckY, armLen, armW;
            if (critter)
            {
                float fat = look == FolkLook.Frog ? 1.15f : look == FolkLook.Moth ? 0.9f : 1f;
                if (look == FolkLook.Frog)
                {
                    // Sculpted pear body with haunches (Blender), and a pale belly.
                    Part("Body", chest, RigKit.Model("Frog_Body"), new Vector3(0f, 0.28f, 0f), new Vector3(0.74f, 0.72f, 0.6f), skin, default, rim);
                    Part("Belly", chest, S, new Vector3(0f, 0.22f, 0.16f), new Vector3(0.52f, 0.52f, 0.36f), RigKit.Lit(Color.Lerp(Style.Skin, new Color(0.95f, 0.95f, 0.7f), 0.7f), 0f, 0.3f));
                }
                else Part("Body", chest, S, new Vector3(0f, 0.28f, 0f), new Vector3(0.72f * fat, 0.68f, 0.64f * fat), look == FolkLook.Nomad ? cloth : skin, default, rim);
                if (look == FolkLook.Bird) Part("Breast", chest, S, new Vector3(0f, 0.3f, 0.16f), new Vector3(0.46f, 0.5f, 0.38f), RigKit.Lit(Color.Lerp(Style.Skin, Color.white, 0.5f), 0f, 0.4f));
                shoulderY = 0.42f; shoulderW = look == FolkLook.Frog ? 0.33f : 0.34f * fat; neckY = 0.58f; armLen = 0.17f; armW = 0.11f;
            }
            else
            {
                float w = 0.44f * bulk, d = 0.28f * Mathf.Lerp(1f, bulk, 0.7f);
                Part("Waist", chest, B, new Vector3(0f, 0.1f, 0f), new Vector3(w * 0.72f, 0.18f, d * 0.85f), look == FolkLook.Golem ? skin : cloth, default, rim);
                Part("Torso", chest, look == FolkLook.Mudjaw || look == FolkLook.Golem ? S : B, new Vector3(0f, 0.34f * Mathf.Lerp(1f, bulk, 0.3f), 0f),
                     new Vector3(w, 0.36f * Mathf.Lerp(1f, bulk, 0.5f), d), look == FolkLook.Knight || look == FolkLook.Echo || look == FolkLook.Android || look == FolkLook.Forge ? trim : look == FolkLook.Mudjaw || look == FolkLook.Golem ? skin : cloth, new Vector3(-6f, 0f, 0f), rim);
                Part("Belt", chest, B, new Vector3(0f, 0.04f, 0f), new Vector3(w * 0.78f, 0.07f, d * 0.92f), dark);
                Glow("Buckle", chest, B, new Vector3(0f, 0.04f, d * 0.47f), new Vector3(0.07f, 0.05f, 0.015f), Style.Glow * 0.7f);
                shoulderY = 0.5f * Mathf.Lerp(1f, bulk, 0.35f); shoulderW = w * 0.62f; neckY = 0.58f * Mathf.Lerp(1f, bulk, 0.3f);
                armLen = 0.25f * Mathf.Lerp(1f, bulk, 0.35f); armW = 0.1f * Mathf.Lerp(1f, bulk, 0.9f);
            }

            // Arms.
            for (int s = -1; s <= 1; s += 2)
            {
                Transform sh = RigKit.Joint(s < 0 ? "Shoulder L" : "Shoulder R", chest, new Vector3(shoulderW * s, shoulderY, 0f));
                Part("Upper Arm", sh, C, new Vector3(0f, -armLen * 0.5f, 0f), new Vector3(armW, armLen * 0.55f, armW), critter ? skin : look == FolkLook.Golem || look == FolkLook.Mudjaw ? skin : cloth, default, rim);
                Transform el = RigKit.Joint("Elbow", sh, new Vector3(0f, -armLen, 0f));
                Part("Forearm", el, C, new Vector3(0f, -armLen * 0.45f, 0f), new Vector3(armW * 0.95f, armLen * 0.5f, armW * 0.95f), critter ? skin : look == FolkLook.Forge || look == FolkLook.Knight || look == FolkLook.Echo || look == FolkLook.Android ? trim : skin, default, rim);
                Transform hand = RigKit.Joint("Hand", el, new Vector3(0f, -armLen * 0.95f, 0f));
                if (look == FolkLook.Frog) Part("Hand", hand, RigKit.Model("Frog_Hand"), new Vector3(0f, -0.04f, 0f), new Vector3(0.18f, 0.045f, 0.16f), skin, new Vector3(90f, 0f, 0f));
                else Part("Hand", hand, look == FolkLook.Golem ? B : S, Vector3.zero, Vector3.one * armW * (look == FolkLook.Mudjaw || look == FolkLook.Golem ? 1.7f : 1.25f), critter || look == FolkLook.Golem || look == FolkLook.Mudjaw ? skin : dark, default, rim);
                if (!critter && look != FolkLook.Golem && look != FolkLook.Mudjaw)
                    Part("Shoulder Pad", chest, S, new Vector3(shoulderW * s * 1.05f, shoulderY + 0.02f, 0f), new Vector3(0.2f, 0.13f, 0.2f) * Mathf.Lerp(1f, bulk, 0.7f), trim, new Vector3(0f, 0f, -14f * s), rim);
                if (s < 0) { shL = sh; elL = el; handL = hand; } else { shR = sh; elR = el; handR = hand; }
            }

            neck = RigKit.Joint("Neck", chest, new Vector3(0f, neckY, critter ? 0.04f : 0f));
            Dress(look, skin, cloth, trim, dark, rim);
        }

        /// <summary>Head, extras (wings, cape, shield...), weapon and the attack-tell glow, on whatever joints the body has.</summary>
        private void Dress(FolkLook look, Material skin, Material cloth, Material trim, Material dark, bool rim)
        {
            BuildHead(look, skin, cloth, trim, dark, rim);
            BuildExtras(look, skin, cloth, trim, dark, rim);
            BuildGear(Style.Gear, trim, dark);

            // The "about to attack" glow (hidden until the driver's tell lights).
            Transform tellAt = GearTip != null ? GearTip : handR;
            tellGlow = RigKit.GlowPart("Tell Glow", tellAt, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.5f, new Color(3f, 0.45f, 0.3f));
            tellGlow.gameObject.SetActive(false);
            blinkAt = Time.time + 1f + seed % 3f;
        }

        /// <summary>
        /// The Mixamo fighter body (FolkToon.BuildFighter): paints it in the style's colors and puts this rig's joints on
        /// its bones at the heights the code-built body had them, so BuildHead / BuildExtras / BuildGear dress it exactly
        /// as before (helmets, beaks, mohawks, wings, capes, shields, weapons) and everything follows the animation.
        /// </summary>
        private bool DressToon()
        {
            FolkLook look = Style.Look;
            bool armored = look == FolkLook.Knight || look == FolkLook.Echo || look == FolkLook.Android || look == FolkLook.Forge;
            bool brute = look == FolkLook.Mudjaw || look == FolkLook.Golem || look == FolkLook.Toad;
            Material skin = RigKit.Lit(Style.Skin, armored ? 0.5f : 0.05f, look == FolkLook.Knight || look == FolkLook.Echo ? 0.85f : 0.4f);
            Material cloth = RigKit.Lit(Style.Cloth, 0.05f, 0.3f);
            Material trim = RigKit.Lit(Style.Trim, 0.5f, 0.6f);
            Material dark = RigKit.Lit(new Color(0.04f, 0.04f, 0.06f), 0.2f, 0.7f);
            bool rim = Style.Rim > 0f;
            if (custom == null)
                ToonCharacter.Paint(toon.Anim, armored ? trim : brute ? skin : cloth, brute ? RigKit.Lit(Color.Lerp(Style.Skin, Color.black, 0.35f), 0.05f, 0.4f) : dark);

            // Joint heights match the code body (hips 0.8, chest 0.88, shoulders +0.5, neck +0.58 in rig units).
            hips = toon.At(HumanBodyBones.Hips, 0.8f, "Hips");
            chest = toon.At(HumanBodyBones.Chest, 0.88f, "Chest");
            spine = chest;
            neck = toon.At(HumanBodyBones.Neck, 1.46f, "Neck");
            // The heads were sized for the chunky code bodies: on the slimmer Mixamo body they need to be smaller.
            if (neck != null && custom == null) neck.localScale *= look == FolkLook.Forge || look == FolkLook.Golem || look == FolkLook.Mudjaw ? 0.6f : 0.74f;
            shL = toon.Along(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "Shoulder L");
            shR = toon.Along(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, "Shoulder R");
            elL = toon.Along(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "Elbow L");
            elR = toon.Along(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "Elbow R");
            handL = toon.Along(HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, "Hand L", true);
            handR = toon.Along(HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, "Hand R", true);
            hipL = toon.Along(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, "Hip L");
            hipR = toon.Along(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, "Hip R");
            knL = toon.Along(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "Knee L");
            knR = toon.Along(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "Knee R");
            if (hips == null || chest == null || neck == null || handR == null || handL == null || elL == null) return false;
            hipsBase = hips.localPosition;
            if (custom != null)
            {
                // The TRELLIS model already has its own head, armor, wings and cape: only the weapon and tell go on.
                BuildGear(Style.Gear, trim, dark);
                Transform tellAt = GearTip != null ? GearTip : handR;
                tellGlow = RigKit.GlowPart("Tell Glow", tellAt, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.5f, new Color(3f, 0.45f, 0.3f));
                tellGlow.gameObject.SetActive(false);
                blinkAt = Time.time + 1f + seed % 3f;
                return true;
            }
            toon.HideHead();
            Dress(look, skin, cloth, trim, dark, rim);
            return true;
        }

        private void Eye(Transform p, Vector3 pos, float size, Color hdrOrDark, bool glow)
        {
            Transform t = glow ? Glow("Eye", p, S, pos, Vector3.one * size, hdrOrDark).transform
                               : Part("Eye", p, S, pos, Vector3.one * size, RigKit.Lit(hdrOrDark, 0f, 0.95f)).transform;
            eyes.Add(t);
        }

        private void BuildHead(FolkLook look, Material skin, Material cloth, Material trim, Material dark, bool rim)
        {
            Transform h = neck;
            Color g = Style.Glow;
            switch (look)
            {
                case FolkLook.Toad:
                case FolkLook.Mudjaw:
                {
                    bool big = look == FolkLook.Mudjaw;
                    float k = big ? 1.5f : 1f;
                    Part("Head", h, S, new Vector3(0f, 0.15f * k, 0.03f), new Vector3(0.62f, 0.4f, 0.56f) * k, skin, default, rim);
                    Part("Jaw", h, S, new Vector3(0f, 0.06f * k, 0.12f * k), new Vector3(0.56f, 0.2f, 0.42f) * k, skin);
                    Part("Mouth", h, B, new Vector3(0f, 0.07f * k, 0.31f * k), new Vector3(0.42f, 0.02f, 0.05f) * k, dark);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part("Eye Bump", h, S, new Vector3(0.17f * s, 0.32f, 0.12f) * k, Vector3.one * 0.2f * k, skin);
                        Eye(h, new Vector3(0.18f * s, 0.34f, 0.21f) * k, 0.1f * k, big ? g : new Color(0.02f, 0.02f, 0.03f), big);
                        if (big) Part("Tusk", h, C, new Vector3(0.18f * s, 0.12f, 0.36f) * k, new Vector3(0.07f, 0.13f, 0.07f) * k, RigKit.Lit(new Color(0.95f, 0.9f, 0.8f), 0f, 0.5f), new Vector3(-20f, 0f, -12f * s));
                    }
                    Part("Bandit Mask", h, B, new Vector3(0f, 0.27f, 0.19f) * k, new Vector3(0.5f, 0.09f, 0.22f) * k, RigKit.Lit(new Color(0.7f, 0.12f, 0.12f), 0f, 0.3f));
                    Part("Knot Tail", h, B, new Vector3(0.05f, 0.25f, -0.28f) * k, new Vector3(0.06f, 0.18f, 0.03f) * k, RigKit.Lit(new Color(0.7f, 0.12f, 0.12f), 0f, 0.3f), new Vector3(-30f, 0f, 20f));
                    for (int i = 0; i < 4; i++)   // Glowing swamp warts.
                        Glow("Wart", h, S, new Vector3(-0.18f + i * 0.12f, 0.27f + (i % 2) * 0.05f, -0.12f) * k, Vector3.one * 0.05f * k, g * 0.6f);
                    break;
                }
                case FolkLook.Raider:
                {
                    Part("Head", h, S, new Vector3(0f, 0.17f, 0f), new Vector3(0.34f, 0.36f, 0.34f), skin, default, rim);
                    Part("Skull Mask", h, B, new Vector3(0f, 0.15f, 0.12f), new Vector3(0.28f, 0.22f, 0.14f), RigKit.Lit(new Color(0.85f, 0.8f, 0.7f), 0f, 0.4f), new Vector3(8f, 0f, 0f), rim);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Eye(h, new Vector3(0.065f * s, 0.18f, 0.195f), 0.055f, g, true);
                        Part("Horn", h, C, new Vector3(0.16f * s, 0.34f, 0f), new Vector3(0.06f, 0.14f, 0.06f), RigKit.Lit(new Color(0.15f, 0.12f, 0.1f), 0.2f, 0.6f), new Vector3(0f, 0f, -35f * s));
                        Part("Horn Tip", h, C, new Vector3(0.24f * s, 0.46f, 0f), new Vector3(0.04f, 0.08f, 0.04f), RigKit.Lit(new Color(0.15f, 0.12f, 0.1f), 0.2f, 0.6f), new Vector3(0f, 0f, -10f * s));
                    }
                    for (int i = 0; i < 4; i++)   // An ember mohawk.
                        Glow("Ember Crest", h, B, new Vector3(0f, 0.37f - i * 0.02f, 0.08f - i * 0.08f), new Vector3(0.03f, 0.12f - i * 0.015f, 0.06f), g * (1f - i * 0.15f));
                    break;
                }
                case FolkLook.Crow:
                case FolkLook.Corvus:
                {
                    Part("Head", h, S, new Vector3(0f, 0.17f, 0f), new Vector3(0.34f, 0.34f, 0.36f), skin, default, rim);
                    Part("Beak Top", h, C, new Vector3(0f, 0.15f, 0.25f), new Vector3(0.09f, 0.14f, 0.08f), RigKit.Lit(new Color(0.95f, 0.65f, 0.2f), 0.1f, 0.6f), new Vector3(95f, 0f, 0f));
                    Part("Beak Low", h, C, new Vector3(0f, 0.11f, 0.22f), new Vector3(0.07f, 0.1f, 0.06f), RigKit.Lit(new Color(0.8f, 0.5f, 0.15f), 0.1f, 0.6f), new Vector3(100f, 0f, 0f));
                    for (int s = -1; s <= 1; s += 2) Eye(h, new Vector3(0.09f * s, 0.2f, 0.14f), 0.05f, g, true);
                    for (int i = 0; i < 3; i++)
                        Part("Crest Feather", h, C, new Vector3(0f, 0.34f - i * 0.03f, -0.06f - i * 0.06f), new Vector3(0.05f, 0.1f, 0.03f), cloth, new Vector3(-40f - i * 15f, 0f, 0f));
                    if (look == FolkLook.Corvus)
                    {
                        Part("Hood", h, S, new Vector3(0f, 0.2f, -0.03f), new Vector3(0.42f, 0.42f, 0.42f), cloth, default, rim);
                        Part("Hood Rim", h, Y, new Vector3(0f, 0.17f, 0.12f), new Vector3(0.38f, 0.02f, 0.3f), cloth, new Vector3(80f, 0f, 0f));
                    }
                    break;
                }
                case FolkLook.Knight:
                case FolkLook.Echo:
                {
                    Part("Helm", h, S, new Vector3(0f, 0.18f, 0f), new Vector3(0.36f, 0.4f, 0.38f), skin, default, rim);
                    Part("Crest", h, B, new Vector3(0f, 0.4f, -0.02f), new Vector3(0.04f, 0.16f, 0.32f), trim, new Vector3(15f, 0f, 0f));
                    Part("Face Guard", h, B, new Vector3(0f, 0.12f, 0.13f), new Vector3(0.24f, 0.14f, 0.12f), trim);
                    Transform v = Glow("Visor", h, B, new Vector3(0f, 0.19f, 0.185f), new Vector3(0.26f, 0.035f, 0.03f), g).transform;
                    eyes.Add(v);
                    for (int i = 0; i < 3; i++) Glow("Crystal Shard", h, B, new Vector3(-0.08f + i * 0.08f, 0.33f + (i == 1 ? 0.05f : 0f), -0.1f), new Vector3(0.03f, 0.1f, 0.03f), g * 0.6f, new Vector3(0f, 0f, (i - 1) * -20f));
                    break;
                }
                case FolkLook.Frog:
                {
                    // Sculpted head (Blender): wide snout, eye bulges on top, a smile crease.
                    Part("Head", h, RigKit.Model("Frog_Head"), new Vector3(0f, 0.13f, 0.05f), new Vector3(0.7f, 0.4f, 0.68f), skin, default, rim);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Part("Eye White", h, S, new Vector3(0.205f * s, 0.27f, 0.08f), new Vector3(0.19f, 0.19f, 0.17f), RigKit.Lit(Color.white, 0f, 0.85f));
                        Eye(h, new Vector3(0.215f * s, 0.28f, 0.155f), 0.1f, new Color(0.02f, 0.02f, 0.03f), false);
                        Glow("Eye Shine", h, S, new Vector3(0.19f * s, 0.31f, 0.2f), Vector3.one * 0.035f, new Color(2.2f, 2.2f, 2.2f));
                        Glow("Cheek", h, S, new Vector3(0.25f * s, 0.11f, 0.2f), new Vector3(0.1f, 0.05f, 0.05f), new Color(1.6f, 0.6f, 0.8f) * 0.6f);
                    }
                    Part("Smile", h, B, new Vector3(0f, 0.085f, 0.355f), new Vector3(0.24f, 0.018f, 0.02f), dark);
                    break;
                }
                case FolkLook.Nomad:
                {
                    Part("Hood", h, S, new Vector3(0f, 0.12f, 0f), new Vector3(0.5f, 0.48f, 0.5f), cloth, default, rim);
                    Part("Face Shadow", h, S, new Vector3(0f, 0.1f, 0.13f), new Vector3(0.32f, 0.3f, 0.26f), dark);
                    for (int s = -1; s <= 1; s += 2) Eye(h, new Vector3(0.07f * s, 0.12f, 0.24f), 0.06f, g, true);
                    Part("Beard Stone", h, S, new Vector3(0f, -0.04f, 0.2f), new Vector3(0.2f, 0.16f, 0.12f), skin);
                    break;
                }
                case FolkLook.Bird:
                {
                    Part("Head", h, S, new Vector3(0f, 0.15f, 0.04f), new Vector3(0.42f, 0.4f, 0.4f), RigKit.Lit(Color.Lerp(Style.Skin, Color.white, 0.6f), 0f, 0.4f), default, rim);
                    Part("Beak", h, C, new Vector3(0f, 0.13f, 0.27f), new Vector3(0.08f, 0.1f, 0.07f), RigKit.Lit(new Color(1f, 0.68f, 0.25f), 0f, 0.5f), new Vector3(95f, 0f, 0f));
                    for (int s = -1; s <= 1; s += 2) Eye(h, new Vector3(0.1f * s, 0.19f, 0.2f), 0.06f, new Color(0.02f, 0.02f, 0.03f), false);
                    Part("Beret", h, Y, new Vector3(0.03f, 0.34f, -0.02f), new Vector3(0.4f, 0.04f, 0.4f), cloth, new Vector3(-8f, 0f, -12f));
                    Part("Beret Stem", h, C, new Vector3(0.03f, 0.39f, -0.02f), new Vector3(0.04f, 0.04f, 0.04f), cloth);
                    break;
                }
                case FolkLook.Moth:
                {
                    Part("Head", h, S, new Vector3(0f, 0.14f, 0.03f), new Vector3(0.4f, 0.38f, 0.38f), skin, default, rim);
                    for (int i = 0; i < 8; i++)   // A fluffy collar.
                    {
                        float a = i / 8f * Mathf.PI * 2f;
                        Part("Fluff", h, S, new Vector3(Mathf.Cos(a) * 0.22f, -0.04f, Mathf.Sin(a) * 0.2f), Vector3.one * 0.16f, skin);
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Eye(h, new Vector3(0.1f * s, 0.16f, 0.17f), 0.13f, new Color(0.04f, 0.03f, 0.08f), false);
                        Part("Antenna", h, C, new Vector3(0.09f * s, 0.38f, 0.04f), new Vector3(0.025f, 0.14f, 0.025f), dark, new Vector3(-20f, 0f, -25f * s));
                        Glow("Antenna Tip", h, S, new Vector3(0.16f * s, 0.5f, 0f), Vector3.one * 0.06f, g);
                    }
                    break;
                }
                case FolkLook.Golem:
                {
                    Part("Head", h, B, new Vector3(0f, 0.2f, 0.06f), new Vector3(0.5f, 0.4f, 0.46f), skin, new Vector3(4f, 0f, 0f), rim);
                    Part("Brow", h, B, new Vector3(0f, 0.3f, 0.26f), new Vector3(0.5f, 0.1f, 0.1f), dark, new Vector3(12f, 0f, 0f));
                    for (int s = -1; s <= 1; s += 2) Eye(h, new Vector3(0.12f * s, 0.22f, 0.29f), 0.09f, g, true);
                    Glow("Mouth Glow", h, B, new Vector3(0f, 0.08f, 0.29f), new Vector3(0.26f, 0.03f, 0.02f), g * 0.8f);
                    break;
                }
                case FolkLook.Forge:   // BRAKKA: a forge-knight helm with a glowing T visor.
                {
                    Part("Helm", h, B, new Vector3(0f, 0.18f, 0f), new Vector3(0.36f, 0.38f, 0.38f), trim, default, rim);
                    Part("Helm Top", h, S, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.36f, 0.16f, 0.38f), trim);
                    Transform v = Glow("T-Visor", h, B, new Vector3(0f, 0.22f, 0.195f), new Vector3(0.26f, 0.04f, 0.02f), g).transform;
                    eyes.Add(v);
                    Glow("T-Visor Stem", h, B, new Vector3(0f, 0.15f, 0.195f), new Vector3(0.04f, 0.12f, 0.02f), g);
                    for (int s = -1; s <= 1; s += 2) Part("Horn Plate", h, B, new Vector3(0.21f * s, 0.32f, -0.04f), new Vector3(0.05f, 0.18f, 0.12f), dark, new Vector3(0f, 0f, -22f * s));
                    Part("Braid", h, C, new Vector3(0f, 0.08f, -0.24f), new Vector3(0.07f, 0.16f, 0.07f), RigKit.Lit(new Color(0.9f, 0.35f, 0.15f), 0f, 0.3f), new Vector3(25f, 0f, 0f));
                    break;
                }
                case FolkLook.Gale:    // ZEPHYRA: a masked wind dancer with a feather plume.
                {
                    Part("Head", h, S, new Vector3(0f, 0.17f, 0f), new Vector3(0.3f, 0.34f, 0.32f), skin, default, rim);
                    Part("Mask", h, B, new Vector3(0f, 0.19f, 0.13f), new Vector3(0.28f, 0.1f, 0.08f), RigKit.Lit(new Color(0.95f, 0.95f, 1f), 0.3f, 0.8f), new Vector3(0f, 0f, 0f), rim);
                    for (int s = -1; s <= 1; s += 2) Eye(h, new Vector3(0.07f * s, 0.195f, 0.175f), 0.045f, g, true);
                    for (int i = 0; i < 4; i++)
                        Part("Plume", h, C, new Vector3(0f, 0.36f + i * 0.02f, -0.05f - i * 0.07f), new Vector3(0.045f, 0.13f, 0.03f), cloth, new Vector3(-50f - i * 12f, 0f, 0f));
                    Glow("Plume Tip", h, S, new Vector3(0f, 0.36f, -0.36f), Vector3.one * 0.05f, g);
                    break;
                }
                case FolkLook.Android: // K-7 KESTREL: a sleek drone-knight with a single ring eye.
                {
                    Part("Head", h, S, new Vector3(0f, 0.17f, 0f), new Vector3(0.32f, 0.3f, 0.36f), trim, default, rim);
                    Part("Face", h, S, new Vector3(0f, 0.16f, 0.07f), new Vector3(0.26f, 0.22f, 0.26f), dark);
                    Transform ring = Glow("Ring Eye", h, Y, new Vector3(0f, 0.17f, 0.2f), new Vector3(0.12f, 0.01f, 0.12f), g, new Vector3(90f, 0f, 0f)).transform;
                    eyes.Add(ring);
                    Glow("Eye Core", h, S, new Vector3(0f, 0.17f, 0.205f), Vector3.one * 0.035f, g * 1.5f);
                    for (int s = -1; s <= 1; s += 2) Part("Antenna Fin", h, B, new Vector3(0.15f * s, 0.27f, -0.06f), new Vector3(0.02f, 0.16f, 0.12f), trim, new Vector3(-25f, 0f, -18f * s));
                    break;
                }
            }
        }

        private void BuildExtras(FolkLook look, Material skin, Material cloth, Material trim, Material dark, bool rim)
        {
            Color g = Style.Glow;
            switch (look)
            {
                case FolkLook.Crow:
                case FolkLook.Corvus:
                case FolkLook.Bird:
                case FolkLook.Gale:
                {
                    // Wings on the back (spread while airborne / attacking).
                    float span = look == FolkLook.Bird ? 0.32f : look == FolkLook.Gale ? 0.36f : 0.5f;
                    Material wingMat = look == FolkLook.Bird ? RigKit.Lit(new Color(0.62f, 0.8f, 1f), 0f, 0.4f) : cloth;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Transform w = RigKit.Joint(s < 0 ? "Wing L" : "Wing R", chest, new Vector3(0.12f * s, critter ? 0.38f : 0.46f, critter ? -0.24f : -0.14f));
                        for (int i = 0; i < 4; i++)
                            Part("Feather", w, C, new Vector3(s * (0.08f + i * span * 0.22f), -i * 0.03f, -0.02f), new Vector3(0.07f, span * 0.45f - i * 0.02f, 0.025f), wingMat, new Vector3(0f, 0f, s * (-70f + i * 12f)), rim);
                        if (look == FolkLook.Gale) Glow("Wing Edge", w, B, new Vector3(s * span * 0.5f, -0.06f, -0.03f), new Vector3(span * 0.8f, 0.015f, 0.015f), g * 0.7f, new Vector3(0f, 0f, s * -15f));
                        if (s < 0) wingL = w; else wingR = w;
                    }
                    tail = RigKit.Joint("Tail", hips, new Vector3(0f, 0f, -0.16f));
                    for (int i = -1; i <= 1; i++)
                        Part("Tail Feather", tail, C, new Vector3(i * 0.06f, -0.05f, -0.14f), new Vector3(0.05f, 0.16f, 0.02f), wingMat, new Vector3(-110f, i * 18f, 0f));
                    break;
                }
                case FolkLook.Moth:
                {
                    Material wing = RigKit.Lit(Color.Lerp(Style.Cloth, Color.white, 0.4f), 0f, 0.7f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Transform w = RigKit.Joint(s < 0 ? "Wing L" : "Wing R", chest, new Vector3(0.1f * s, 0.42f, -0.22f));
                        Part("Upper Wing", w, S, new Vector3(0.34f * s, 0.12f, 0f), new Vector3(0.6f, 0.46f, 0.03f), wing, new Vector3(0f, 0f, 20f * s));
                        Part("Lower Wing", w, S, new Vector3(0.26f * s, -0.18f, 0f), new Vector3(0.42f, 0.3f, 0.03f), wing, new Vector3(0f, 0f, -15f * s));
                        Glow("Wing Eye", w, S, new Vector3(0.38f * s, 0.14f, -0.02f), new Vector3(0.12f, 0.12f, 0.02f), g * 0.7f);
                        if (s < 0) wingL = w; else wingR = w;
                    }
                    break;
                }
                case FolkLook.Nomad:
                {
                    // A rock carapace (backpack) with glowing cracks.
                    Part("Carapace", chest, S, new Vector3(0f, 0.36f, -0.26f), new Vector3(0.78f, 0.72f, 0.56f), skin, default, rim);
                    for (int i = 0; i < 3; i++)
                        Part("Carapace Rock", chest, S, new Vector3(-0.2f + i * 0.2f, 0.62f + (i == 1 ? 0.06f : 0f), -0.3f), Vector3.one * (0.2f + (i == 1 ? 0.06f : 0f)), skin);
                    Glow("Carapace Crack", chest, B, new Vector3(0.08f, 0.38f, -0.545f), new Vector3(0.03f, 0.26f, 0.02f), g * 0.7f, new Vector3(0f, 0f, 18f));
                    Part("Scarf", chest, Y, new Vector3(0f, 0.55f, 0.02f), new Vector3(0.44f, 0.05f, 0.44f), RigKit.Lit(new Color(0.85f, 0.4f, 0.25f), 0f, 0.2f));
                    break;
                }
                case FolkLook.Frog:
                {
                    for (int i = 0; i < 7; i++)   // A bead necklace.
                    {
                        float a = (i - 3) * 22f * Mathf.Deg2Rad;
                        Glow("Bead", chest, S, new Vector3(Mathf.Sin(a) * 0.27f, 0.5f - Mathf.Cos(a) * 0.04f, 0.2f + Mathf.Cos(a) * 0.06f), Vector3.one * 0.055f, new Color(1.6f, 1.1f, 0.3f));
                    }
                    break;
                }
                case FolkLook.Golem:
                case FolkLook.Mudjaw:
                {
                    for (int i = 0; i < 5; i++)
                    {
                        if (look == FolkLook.Golem)
                            Glow("Magma Crack", chest, B, new Vector3(-0.3f + i * 0.15f, 0.25f + (i % 3) * 0.12f, 0.36f), new Vector3(0.04f, 0.22f, 0.02f), g, new Vector3(0f, 0f, i % 2 == 0 ? 25f : -20f));
                        else
                            Part("Moss Clump", chest, S, new Vector3(-0.3f + i * 0.15f, 0.62f - Mathf.Abs(i - 2) * 0.05f, -0.22f), new Vector3(0.2f, 0.12f, 0.2f), RigKit.Lit(new Color(0.2f, 0.42f, 0.16f), 0f, 0.1f));
                    }
                    break;
                }
                case FolkLook.Knight:
                case FolkLook.Echo:
                case FolkLook.Raider:
                {
                    Glow("Chest Seam", chest, B, new Vector3(0f, 0.34f, 0.145f), new Vector3(0.05f, 0.2f, 0.015f), g * 0.7f, new Vector3(-6f, 0f, 0f));
                    break;
                }
                case FolkLook.Forge:
                {
                    Glow("Forge Core", chest, Y, new Vector3(0f, 0.4f, 0.19f), new Vector3(0.14f, 0.015f, 0.14f), g, new Vector3(90f, 0f, 0f));
                    // On the slimmer Mixamo body the shoulders sit lower and closer in.
                    float padX = toon != null ? 0.22f : 0.33f, padY = toon != null ? 0.5f : 0.66f, padK = toon != null ? 0.8f : 1f;
                    for (int s = -1; s <= 1; s += 2) Part("Anvil Pauldron", chest, B, new Vector3(padX * s, padY, 0f), new Vector3(0.24f, 0.12f, 0.3f) * padK, dark, new Vector3(0f, 0f, -15f * s), rim);
                    break;
                }
                case FolkLook.Android:
                {
                    Glow("Core Ring", chest, Y, new Vector3(0f, 0.36f, 0.15f), new Vector3(0.12f, 0.012f, 0.12f), g, new Vector3(90f, 0f, 0f));
                    Part("Jet Pack", chest, B, new Vector3(0f, 0.36f, -0.2f), new Vector3(0.3f, 0.32f, 0.12f), dark, default, rim);
                    for (int s = -1; s <= 1; s += 2) Glow("Jet", chest, C, new Vector3(0.1f * s, 0.16f, -0.24f), new Vector3(0.07f, 0.08f, 0.07f), g * 0.8f);
                    break;
                }
            }

            if (Style.Cape || look == FolkLook.Corvus)
            {
                Material capeMat = look == FolkLook.Corvus ? cloth : RigKit.Lit(Color.Lerp(Style.Cloth, Style.Glow * 0.25f, 0.35f), 0f, 0.3f);
                Transform parent = chest;
                Vector3 at = new Vector3(0f, critter ? 0.5f : toon != null ? 0.48f : 0.54f, critter ? -0.3f : toon != null ? -0.13f : -0.16f);
                float capeW = toon != null ? 0.75f : 1f;   // The Mixamo back is narrower.
                for (int i = 0; i < 3; i++)
                {
                    Transform seg = RigKit.Joint("Cape " + i, parent, at);
                    Part("Cloth", seg, B, new Vector3(0f, -0.13f, 0f), new Vector3((0.42f + i * 0.04f) * capeW, 0.27f, 0.025f), capeMat);
                    cape.Add(seg);
                    parent = seg;
                    at = new Vector3(0f, -0.26f, 0f);
                }
            }
            if (Style.Shield)
            {
                shieldGo = RigKit.Joint("Shield", elL, new Vector3(0f, -0.12f, 0.1f)).gameObject;
                Part("Shield Plate", shieldGo.transform, B, Vector3.zero, new Vector3(0.5f, 0.62f, 0.06f), RigKit.Lit(Color.Lerp(Style.Trim, Color.white, 0.2f), 0.6f, 0.7f), new Vector3(0f, 0f, 0f), true);
                Glow("Shield Boss", shieldGo.transform, S, new Vector3(0f, 0f, 0.04f), new Vector3(0.16f, 0.16f, 0.05f), Style.Glow);
                Glow("Shield Rim", shieldGo.transform, B, new Vector3(0f, 0.3f, 0.035f), new Vector3(0.46f, 0.02f, 0.02f), Style.Glow * 0.6f);
            }
        }

        private void BuildGear(FolkGear gear, Material trim, Material dark)
        {
            if (gear == FolkGear.None) return;
            var socket = RigKit.Joint("Gear", handR, Vector3.zero);
            socket.localRotation = Quaternion.Euler(90f, 0f, 0f);   // Points forward along the forearm when the arm points down.
            Color g = Style.Glow;
            Material metal = RigKit.Lit(new Color(0.78f, 0.8f, 0.86f), 0.85f, 0.8f);
            switch (gear)
            {
                case FolkGear.Sword:
                    Part("Grip", socket, Y, new Vector3(0f, 0f, 0f), new Vector3(0.04f, 0.07f, 0.04f), dark);
                    Part("Guard", socket, B, new Vector3(0f, 0.08f, 0f), new Vector3(0.2f, 0.03f, 0.05f), trim);
                    Part("Blade", socket, B, new Vector3(0f, 0.46f, 0f), new Vector3(0.06f, 0.72f, 0.02f), metal, default, true);
                    Glow("Edge", socket, B, new Vector3(0f, 0.46f, 0.012f), new Vector3(0.015f, 0.7f, 0.01f), g * 0.6f);
                    GearTip = RigKit.Joint("Tip", socket, new Vector3(0f, 0.82f, 0f));
                    break;
                case FolkGear.Hammer:
                    Part("Haft", socket, Y, new Vector3(0f, 0.32f, 0f), new Vector3(0.05f, 0.42f, 0.05f), dark);
                    Part("Head", socket, B, new Vector3(0f, 0.78f, 0f), new Vector3(0.38f, 0.22f, 0.22f), trim, default, true);
                    Glow("Rune", socket, B, new Vector3(0f, 0.78f, 0.115f), new Vector3(0.14f, 0.08f, 0.01f), g);
                    GearTip = RigKit.Joint("Tip", socket, new Vector3(0f, 0.8f, 0f));
                    break;
                case FolkGear.Staff:
                case FolkGear.Lantern:
                    Part("Staff", socket, Y, new Vector3(0f, 0.25f, 0f), new Vector3(0.04f, 0.65f, 0.04f), RigKit.Lit(new Color(0.42f, 0.3f, 0.18f), 0f, 0.3f));
                    Glow("Gem", socket, S, new Vector3(0f, 0.92f, 0f), Vector3.one * (gear == FolkGear.Lantern ? 0.16f : 0.11f), gear == FolkGear.Lantern ? new Color(2.6f, 1.6f, 0.5f) : g);
                    GearTip = RigKit.Joint("Tip", socket, new Vector3(0f, 0.92f, 0f));
                    break;
                case FolkGear.Launcher:
                case FolkGear.Blaster:
                    Part("Barrel", socket, Y, new Vector3(0f, 0.18f, 0f), new Vector3(0.1f, 0.18f, 0.1f), gear == FolkGear.Blaster ? trim : metal, default, true);
                    Part("Stock", socket, B, new Vector3(0f, 0.02f, -0.06f), new Vector3(0.08f, 0.12f, 0.1f), dark);
                    Glow("Muzzle", socket, Y, new Vector3(0f, 0.37f, 0f), new Vector3(0.085f, 0.01f, 0.085f), g);
                    GearTip = RigKit.Joint("Tip", socket, new Vector3(0f, 0.38f, 0f));
                    break;
                case FolkGear.Horn:
                    Part("Horn Tube", socket, Y, new Vector3(0f, 0.14f, 0f), new Vector3(0.05f, 0.14f, 0.05f), RigKit.Lit(new Color(1f, 0.78f, 0.3f), 0.9f, 0.8f));
                    Part("Bell", socket, Y, new Vector3(0f, 0.3f, 0f), new Vector3(0.18f, 0.04f, 0.18f), RigKit.Lit(new Color(1f, 0.78f, 0.3f), 0.9f, 0.8f));
                    GearTip = RigKit.Joint("Tip", socket, new Vector3(0f, 0.32f, 0f));
                    break;
                case FolkGear.Brush:
                    Part("Handle", socket, Y, new Vector3(0f, 0.15f, 0f), new Vector3(0.03f, 0.18f, 0.03f), RigKit.Lit(new Color(0.42f, 0.3f, 0.18f), 0f, 0.3f));
                    Glow("Paint Tip", socket, S, new Vector3(0f, 0.35f, 0f), new Vector3(0.06f, 0.09f, 0.06f), new Color(2.6f, 1.2f, 2.2f));
                    GearTip = RigKit.Joint("Tip", socket, new Vector3(0f, 0.36f, 0f));
                    break;
                case FolkGear.Fan:
                    for (int i = -2; i <= 2; i++)
                        Part("Fan Blade", socket, B, new Vector3(0f, 0.17f, 0f), new Vector3(0.05f, 0.34f, 0.01f), RigKit.Lit(new Color(0.95f, 0.95f, 1f), 0.4f, 0.8f), new Vector3(0f, 0f, i * 14f));
                    Glow("Fan Edge", socket, B, new Vector3(0f, 0.34f, 0f), new Vector3(0.3f, 0.02f, 0.012f), g);
                    GearTip = RigKit.Joint("Tip", socket, new Vector3(0f, 0.34f, 0f));
                    // A second fan in the left hand.
                    var left = RigKit.Joint("Gear L", handL, Vector3.zero);
                    left.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    for (int i = -2; i <= 2; i++)
                        Part("Fan Blade", left, B, new Vector3(0f, 0.17f, 0f), new Vector3(0.05f, 0.34f, 0.01f), RigKit.Lit(new Color(0.95f, 0.95f, 1f), 0.4f, 0.8f), new Vector3(0f, 0f, i * 14f));
                    Glow("Fan Edge", left, B, new Vector3(0f, 0.34f, 0f), new Vector3(0.3f, 0.02f, 0.012f), g);
                    break;
            }
        }

        // ---------------------------------------------------------------- Driving

        /// <summary>A quick gesture on top of whatever the body is doing.</summary>
        public void Play(FolkAct a, float hold = 0.15f)
        {
            act = a;
            actAge = 0f;
            actHold = hold;
        }

        /// <summary>Holds a state without a driver hook (Idle releases it).</summary>
        public void Hold(FolkAct a) => heldState = a;

        // ---------------------------------------------------------------- Animate

        private Vector3 parentRest;
        private bool hasParentRest;

        /// <summary>
        /// Gameplay scripts squash and stretch their "visual" (this rig's parent) for juice. On a skinned body that reads
        /// as rubbery wobbling, so the rig cancels the uneven part and keeps only the overall size (a death shrink still works).
        /// </summary>
        private void KeepProportions()
        {
            Transform p = transform.parent;
            if (p == null) return;
            Vector3 now = p.localScale;
            if (!hasParentRest) { parentRest = now; hasParentRest = true; }
            float sx = Mathf.Abs(now.x / (parentRest.x == 0f ? 1f : parentRest.x));
            float sy = Mathf.Abs(now.y / (parentRest.y == 0f ? 1f : parentRest.y));
            float sz = Mathf.Abs(now.z / (parentRest.z == 0f ? 1f : parentRest.z));
            if (sx < 1e-4f || sy < 1e-4f || sz < 1e-4f) return;
            float mean = Mathf.Pow(sx * sy * sz, 1f / 3f);
            transform.localScale = Style.Size * new Vector3(mean / sx, mean / sy, mean / sz);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float t = Time.time + seed;
            if (dt <= 0f) return;
            KeepProportions();

            // Inputs.
            float speed;
            if (Speed != null) speed = Mathf.Abs(Speed());
            else if (TrackMotion != null)
            {
                Vector3 p = TrackMotion.position;
                Vector3 d = p - lastTrack;
                d.y = 0f;
                speed = lastTrack == Vector3.zero || d.magnitude > 3f ? 0f : d.magnitude / dt;
                lastTrack = p;
            }
            else speed = 0f;
            bool air = Air != null && Air();
            FolkAct state = State != null ? State() : heldState;
            if (toon != null)
            {
                toon.Tick(speed, state, act, actAge, actHold);
                if (act != FolkAct.Idle) { actAge += dt; if (actAge > actHold + 0.3f) act = FolkAct.Idle; }
                // Wings spread in the air and on attacks; capes stream when running.
                airSmooth = Mathf.Lerp(airSmooth, air ? 1f : 0f, 1f - Mathf.Exp(-12f * dt));
                bool attacking = state == FolkAct.Windup || state == FolkAct.Slash || state == FolkAct.Charge || state == FolkAct.Cast || state == FolkAct.Spin || state == FolkAct.Slam;
                ApplyFx(new Pose { Wing = Mathf.Max(airSmooth, attacking ? 0.85f : 0f) }, t, dt, Mathf.Clamp01(speed / 3.5f));
                return;
            }

            float k = 1f - Mathf.Exp(-12f * dt);
            speedSmooth = Mathf.Lerp(speedSmooth, speed, k);
            airSmooth = Mathf.Lerp(airSmooth, air ? 1f : 0f, k);
            if (state != shownState)
            {
                // Cross-fade: drop the old state's weight, then switch.
                stateW = Mathf.MoveTowards(stateW, 0f, dt * 14f);
                if (stateW <= 0.01f) shownState = state;
            }
            else stateW = Mathf.MoveTowards(stateW, state == FolkAct.Idle ? 0f : 1f, dt * (state == FolkAct.Slash ? 30f : 12f));

            // Locomotion.
            Pose p0 = Rest;
            float idleSway = Style.Rim > 0f ? 0f : 1f;   // Combat characters stand still; villagers breathe and look around.
            p0.SpineX += idleSway * Mathf.Sin(t * 2.2f) * 1.5f;
            p0.UaL += idleSway * Mathf.Sin(t * 2.2f + 0.5f) * 3f;
            p0.UaR += idleSway * Mathf.Sin(t * 2.2f + 1.1f) * 3f;
            p0.NeckY = idleSway * Mathf.Sin(t * 0.37f) * 10f;   // Looks around a little.
            float run01 = Mathf.Clamp01(speedSmooth / 3.5f);
            if (run01 > 0.02f)
            {
                float stride = critter ? 3.6f : 2.4f;
                phase += speedSmooth * dt * stride;
                float sL = Mathf.Sin(phase), sR = Mathf.Sin(phase + Mathf.PI);
                float big = critter ? 40f : 36f;
                var walk = new Pose
                {
                    HipsY = Mathf.Abs(Mathf.Cos(phase)) * (critter ? 0.035f : 0.04f) - 0.02f,
                    SpineX = 6f + run01 * 10f, SpineY = sL * 6f, NeckX = -4f,
                    ThL = -big * sL, ThR = -big * sR,
                    KnL = 10f + Mathf.Max(0f, -sL) * 60f, KnR = 10f + Mathf.Max(0f, -sR) * 60f,
                    UaL = 30f * sL - 8f, UaR = 30f * sR - 8f, UzL = 8f, UzR = 8f, ElL = -40f, ElR = -40f,
                };
                p0 = Pose.Lerp(p0, walk, run01);
            }
            p0 = Pose.Lerp(p0, AirPose, airSmooth);
            if (stateW > 0f) p0 = Pose.Lerp(p0, ActPose(shownState, t), stateW);

            // Gesture on top.
            if (act != FolkAct.Idle)
            {
                actAge += dt;
                const float fadeIn = 0.06f, fadeOut = 0.18f;
                float w = actAge < fadeIn ? FxKit.EaseOut(actAge / fadeIn) : actAge < fadeIn + actHold ? 1f : 1f - FxKit.EaseOut((actAge - fadeIn - actHold) / fadeOut);
                if (actAge >= fadeIn + actHold + fadeOut) { act = FolkAct.Idle; w = 0f; }
                if (w > 0f) p0 = Pose.Lerp(p0, ActPose(act, t), w);
            }

            Apply(p0, t, dt, run01);
        }

        private void Apply(in Pose p, float t, float dt, float run01)
        {
            hips.localPosition = hipsBase + new Vector3(0f, p.HipsY, 0f);
            spine.localRotation = Quaternion.Euler(p.SpineX, p.SpineY, p.SpineZ);
            neck.localRotation = Quaternion.Euler(p.NeckX - p.SpineX * 0.35f, p.NeckY - p.SpineY * 0.4f, 0f);
            shL.localRotation = Quaternion.Euler(p.UaL, 0f, -p.UzL);
            shR.localRotation = Quaternion.Euler(p.UaR, 0f, p.UzR);
            elL.localRotation = Quaternion.Euler(p.ElL, 0f, 0f);
            elR.localRotation = Quaternion.Euler(p.ElR, 0f, 0f);
            hipL.localRotation = Quaternion.Euler(p.ThL, 0f, 0f);
            hipR.localRotation = Quaternion.Euler(p.ThR, 0f, 0f);
            knL.localRotation = Quaternion.Euler(p.KnL, 0f, 0f);
            knR.localRotation = Quaternion.Euler(p.KnR, 0f, 0f);

            float breath = (Style.Rim > 0f ? 0f : 1f) * Mathf.Sin(t * 2.2f);
            chest.localScale = new Vector3(1f + breath * 0.015f, 1f + breath * 0.025f, 1f + breath * 0.02f);
            ApplyFx(p, t, dt, run01);
        }

        /// <summary>Everything that isn't the body pose: wings, tail, cape, blinking, glow pulse, the attack tell, shield and armor.</summary>
        private void ApplyFx(in Pose p, float t, float dt, float run01)
        {
            // Wings: folded at rest, flapping when spread.
            if (wingL != null)
            {
                bool moth = Style.Look == FolkLook.Moth;
                float spread = moth ? 0.5f + 0.5f * p.Wing : p.Wing;
                wingFlap += dt * (moth ? 7f : 14f) * Mathf.Lerp(0.4f, 1f, spread);
                float flap = Mathf.Sin(wingFlap) * (moth ? 22f : 35f) * spread;
                float open = Mathf.Lerp(moth ? 10f : 70f, 0f, spread);   // Folded = swept back against the body.
                wingL.localRotation = Quaternion.Euler(0f, -open, -flap);
                wingR.localRotation = Quaternion.Euler(0f, open, flap);
            }
            if (tail != null) tail.localRotation = Quaternion.Euler(Mathf.Sin(t * 3f) * 6f - run01 * 15f, Mathf.Sin(t * 1.7f) * 8f, 0f);
            for (int i = 0; i < cape.Count; i++)
                cape[i].localRotation = Quaternion.Euler(8f + run01 * (25f + i * 12f) + airSmooth * 30f + Mathf.Sin(t * 3f - i * 0.8f) * (4f + run01 * 8f), 0f, Mathf.Sin(t * 1.3f - i) * 3f);

            // Blink.
            if (Time.time >= blinkAt) { blinkT = 0.12f; blinkAt = Time.time + 2.2f + UnityEngine.Random.value * 3f; }
            blinkT -= dt;
            float lid = blinkT > 0f ? 0.15f : 1f;
            foreach (Transform e in eyes)
            {
                if (e == null) continue;
                Vector3 s = e.localScale;
                float baseY = s.x;   // Eyes are built round (or flat glow bars: keep their thickness).
                if (e.name == "Eye") e.localScale = new Vector3(s.x, baseY * lid, s.z);
            }

            // Glow parts breathe; flare and tell light them up.
            float flare = Flare != null ? Mathf.Clamp01(Flare()) : 0f;
            float tell = ReadTell();
            float pulse = 0.85f + 0.15f * Mathf.Sin(t * 2.6f) + flare * 0.8f + tell * 0.6f;
            foreach (var (r, c) in glows) if (r != null) FxKit.Tint(r, c * pulse);
            if (tellGlow != null)
            {
                bool on = tell > 0.01f;
                if (tellGlow.gameObject.activeSelf != on) tellGlow.gameObject.SetActive(on);
                if (on) tellGlow.transform.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.55f, tell) * (1f + Mathf.Sin(t * 30f) * 0.08f) / Mathf.Max(0.01f, Style.Size);
            }

            if (shieldGo != null && ShieldSource != null && shieldGo.activeSelf != ShieldSource.activeSelf) shieldGo.SetActive(ShieldSource.activeSelf);
            if (armorGo != null && ArmorSource != null && armorGo.activeSelf != ArmorSource.activeSelf) armorGo.SetActive(ArmorSource.activeSelf);
        }

        private float ReadTell()
        {
            if (TellSource == null) return 0f;
            // The tell's own renderer stays hidden: the rig shows it instead (on the weapon / fists).
            var r = TellSource.GetComponent<Renderer>();
            if (r != null && r.enabled) r.enabled = false;
            if (!TellSource.gameObject.activeSelf) return 0f;
            return Mathf.Clamp01(Mathf.InverseLerp(0.15f, 0.8f, TellSource.localScale.x));
        }

        /// <summary>An armor shell around the body (follows ArmorSource: it falls off when the real armor cracks).</summary>
        public void AddArmorShell(Color plate, Color glow)
        {
            armorGo = RigKit.Joint("Armor Shell", chest, Vector3.zero).gameObject;
            Material m = RigKit.Lit(plate, 0.5f, 0.6f);
            float b = Style.Look == FolkLook.Golem || Style.Look == FolkLook.Mudjaw ? 1.6f : Style.Bulk;
            Part("Back Plate", armorGo.transform, S, new Vector3(0f, 0.4f * b * 0.8f, -0.12f * b), new Vector3(0.62f, 0.6f, 0.36f) * b, m, default, true);
            for (int s = -1; s <= 1; s += 2)
                Part("Shoulder Plate", armorGo.transform, S, new Vector3(0.3f * s * b, 0.62f * b * 0.8f, 0f), new Vector3(0.3f, 0.2f, 0.34f) * b, m, default, true);
            Glow("Armor Glow", armorGo.transform, S, new Vector3(0f, 0.42f * b * 0.8f, 0.2f * b), Vector3.one * 0.09f * b, glow);
        }

        // ---------------------------------------------------------------- Old-model detection

        /// <summary>
        /// Reads an old placeholder "Person" (GauntletBuilder) and returns the matching style: which people they are
        /// (from the parts they have), their skin and cloth colors, and what they carry.
        /// </summary>
        public static FolkStyle StyleFromPerson(Transform person, string ownerName)
        {
            var st = new FolkStyle { Size = 1f, Bulk = 1f, Rim = 0.01f, Skin = new Color(0.5f, 0.5f, 0.5f), Cloth = new Color(0.3f, 0.25f, 0.2f), Trim = new Color(0.35f, 0.33f, 0.38f) };
            if (person == null) return st;
            bool Has(string n) => FindDeep(person, n) != null;
            if (Has("Bandana")) st.Look = FolkLook.Toad;
            else if (Has("Horn")) st.Look = FolkLook.Raider;
            else if (Has("Beak")) st.Look = FolkLook.Crow;
            else st.Look = ownerName != null && ownerName.StartsWith("Echo") ? FolkLook.Echo : FolkLook.Knight;

            st.Skin = ColorOf(FindDeep(person, "Head") ?? FindDeep(person, "Helmet"), st.Skin);
            st.Cloth = ColorOf(FindDeep(person, "Body"), st.Cloth);
            st.Trim = Color.Lerp(st.Cloth, new Color(0.5f, 0.5f, 0.55f), 0.5f);
            switch (st.Look)
            {
                case FolkLook.Toad: st.Glow = new Color(1.2f, 2.4f, 0.8f); st.Trim = new Color(0.4f, 0.28f, 0.18f); break;
                case FolkLook.Raider: st.Glow = new Color(3f, 1.2f, 0.25f); st.Trim = new Color(0.3f, 0.22f, 0.2f); break;
                case FolkLook.Crow: st.Glow = new Color(1.8f, 1.1f, 3f); st.Trim = new Color(0.35f, 0.2f, 0.45f); break;
                case FolkLook.Echo: st.Glow = new Color(2f, 1.4f, 3f); st.Trim = new Color(0.55f, 0.48f, 0.85f); st.Skin = new Color(0.6f, 0.5f, 0.95f); break;
                default: st.Glow = new Color(1.3f, 0.7f, 3f); st.Trim = new Color(0.36f, 0.3f, 0.55f); break;
            }
            Vector3 sc = person.localScale;
            st.Size = sc.y;
            if (sc.x > sc.y * 1.12f) st.Bulk = Mathf.Clamp(sc.x / sc.y * 1.1f, 1.2f, 1.7f);
            if (Has("Weapon Pivot")) st.Gear = st.Look == FolkLook.Crow ? FolkGear.Sword : st.Look == FolkLook.Raider ? FolkGear.Sword : FolkGear.Sword;
            if (Has("Launcher")) st.Gear = st.Look == FolkLook.Crow ? FolkGear.Horn : st.Look == FolkLook.Raider ? FolkGear.Launcher : st.Look == FolkLook.Toad ? FolkGear.Launcher : FolkGear.Blaster;
            st.Shield = Has("Shield");
            st.Cape = Has("Cape");
            return st;
        }

        public static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            foreach (Transform c in root)
            {
                if (c.name == name) return c;
                Transform f = FindDeep(c, name);
                if (f != null) return f;
            }
            return null;
        }

        public static Color ColorOf(Transform t, Color fallback)
        {
            if (t == null) return fallback;
            var r = t.GetComponent<Renderer>();
            if (r == null || r.sharedMaterial == null) return fallback;
            Material m = r.sharedMaterial;
            if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
            if (m.HasProperty("_Color")) return m.color;
            return fallback;
        }
    }
}

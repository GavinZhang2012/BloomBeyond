using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloomBeyond.Combat.Rigs
{
    /// <summary>
    /// The planet villagers (frog folk, rock nomads, bird folk, moth folk) as Mixamo-animated toon characters.
    ///
    /// FolkRig.Build uses this instead of its code-built body when the scene is a 3D planet (it has an
    /// ExplorePlayer) and the character assets are present. The FolkRig keeps its public API (State, Play,
    /// Speed / TrackMotion, Head, HandR), so villager scripts don't change: FolkRig just forwards to Tick().
    ///
    /// Each people shares the humanoid body but gets its own proportions, toon colors (from its FolkStyle) and
    /// head: frogs get the Blender-modeled frog head with big eyes, nomads a stone hood with ember eyes,
    /// bird folk a beak and crest, moth folk antennae, fluffy collar and wings.
    /// </summary>
    public class FolkToon
    {
        public Animator Anim;
        public Transform Head, HandR;
        private string shown = "";
        private float actUntil;
        private string actState;

        private static Scene lastScene;
        private static bool planet;

        /// <summary>True when 'style' should be a toon character here (a villager, in a 3D planet scene or the Ending).</summary>
        public static bool Wanted(FolkStyle style)
        {
            FolkLook l = style.Look;
            if (l != FolkLook.Frog && l != FolkLook.Nomad && l != FolkLook.Bird && l != FolkLook.Moth) return false;
            Scene s = SceneManager.GetActiveScene();
            if (s != lastScene)
            {
                lastScene = s;
                planet = Object.FindAnyObjectByType<Explore.ExplorePlayer>(FindObjectsInactive.Include) != null
                         || s.name == Core.Levels.EndingScene;   // The friends on the Ending's hilltop too.
            }
            return planet && ToonCharacter.Available && Resources.Load<RuntimeAnimatorController>("Characters/FolkAnimator") != null;
        }

        /// <param name="custom">A TRELLIS body (ToonCharacter.CustomBody): used as it is, with no code-built head or colors.</param>
        public static FolkToon Build(Transform parent, FolkStyle st, GameObject custom = null)
        {
            float height = 1.75f * Mathf.Max(0.3f, st.Size);
            Animator a = ToonCharacter.Spawn(parent, "Characters/FolkAnimator", height, st.Look + (custom != null ? " (TRELLIS)" : " (toon)"), custom);
            if (a == null) return null;
            var t = new FolkToon { Anim = a };
            if (custom == null) switch (st.Look)
            {
                case FolkLook.Frog: t.Frog(st); break;
                case FolkLook.Nomad: t.Nomad(st); break;
                case FolkLook.Bird: t.Bird(st); break;
                default: t.Moth(st); break;
            }
            t.HandR = a.GetBoneTransform(HumanBodyBones.RightHand);
            if (t.Head == null) t.Head = a.GetBoneTransform(HumanBodyBones.Head);
            // Start each villager at a different point in its idle so a crowd doesn't breathe in sync.
            a.Play("Locomotion", 0, Random.value);
            return t;
        }

        // ------------------------------------------------------------------ Looks

        private static Material Skin(Color c) => ToonCharacter.Toon(c, new Color(0.55f, 0.6f, 0.78f), Color.black, 0.55f, 0.005f);

        private void Frog(FolkStyle st)
        {
            // Short and stout, with the frog head from Blender in place of the human one.
            Anim.transform.localScale = Vector3.Scale(Anim.transform.localScale, new Vector3(1.3f, 0.88f, 1.2f));
            ToonCharacter.Paint(Anim, Skin(st.Skin), Skin(Color.Lerp(st.Trim, Color.white, 0.35f)));
            HideHumanHead();
            Material skin = Skin(st.Skin);
            Material white = Skin(new Color(0.97f, 0.97f, 0.95f));
            Material dark = ToonCharacter.Toon(new Color(0.04f, 0.05f, 0.06f), Color.white, Color.black, 0.2f, 0f);
            Material cheek = Skin(new Color(1f, 0.55f, 0.55f));
            Material cloth = Skin(st.Cloth);
            Transform h = ToonCharacter.Mount(Anim, HumanBodyBones.Neck, new Vector3(0f, 0.12f, 0.02f), "Frog Head");
            Head = h;
            if (h == null) return;
            RigKit.Part("Head", h, RigKit.Model("Frog_Head"), new Vector3(0f, 0f, 0f), new Vector3(0.42f, 0.26f, 0.4f), skin);
            for (int s = -1; s <= 1; s += 2)
            {
                RigKit.Part("Eye", h, PrimitiveType.Sphere, new Vector3(0.095f * s, 0.12f, 0.08f), Vector3.one * 0.12f, white);
                RigKit.Part("Pupil", h, PrimitiveType.Sphere, new Vector3(0.1f * s, 0.13f, 0.133f), new Vector3(0.055f, 0.065f, 0.03f), dark);
                RigKit.GlowPart("Shine", h, PrimitiveType.Sphere, new Vector3(0.11f * s, 0.15f, 0.146f), Vector3.one * 0.016f, new Color(2f, 2f, 2f));
                RigKit.Part("Cheek", h, PrimitiveType.Sphere, new Vector3(0.13f * s, -0.02f, 0.12f), new Vector3(0.06f, 0.035f, 0.02f), cheek);
            }
            RigKit.Part("Smile", h, PrimitiveType.Cube, new Vector3(0f, -0.035f, 0.175f), new Vector3(0.16f, 0.012f, 0.012f), dark);
            Transform chest = ToonCharacter.Mount(Anim, HumanBodyBones.Chest, Vector3.zero, "Frog Vest");
            if (chest != null)
            {
                RigKit.Part("Scarf", chest, PrimitiveType.Sphere, new Vector3(0f, 0.13f, 0.01f), new Vector3(0.3f, 0.08f, 0.26f), cloth);
                RigKit.Part("Scarf Tail", chest, PrimitiveType.Cube, new Vector3(0.06f, 0.04f, 0.13f), new Vector3(0.05f, 0.14f, 0.015f), cloth, new Vector3(0f, 0f, -12f));
            }
        }

        private void Nomad(FolkStyle st)
        {
            // Rock nomads: stone bodies with ember joints, a heavy hood and a poncho.
            Anim.transform.localScale = Vector3.Scale(Anim.transform.localScale, new Vector3(1.1f, 1f, 1.08f));
            ToonCharacter.Paint(Anim, Skin(st.Skin),
                ToonCharacter.Toon(new Color(0.22f, 0.08f, 0.03f), Color.white, st.Glow * 0.35f, 0.3f, 0.004f));
            Material cloth = Skin(st.Cloth);
            Material shadow = ToonCharacter.Toon(new Color(0.03f, 0.025f, 0.03f), Color.white, Color.black, 0f, 0f);
            Transform h = ToonCharacter.Mount(Anim, HumanBodyBones.Head, new Vector3(0f, 0.1f, 0f), "Hood");
            Head = h;
            if (h != null)
            {
                RigKit.Part("Hood", h, PrimitiveType.Sphere, new Vector3(0f, 0.015f, -0.005f), new Vector3(0.23f, 0.32f, 0.3f), cloth);
                RigKit.Part("Hood Peak", h, PrimitiveType.Sphere, new Vector3(0f, 0.12f, -0.07f), new Vector3(0.1f, 0.14f, 0.12f), cloth, new Vector3(-30f, 0f, 0f));
                RigKit.Part("Face Shadow", h, PrimitiveType.Sphere, new Vector3(0f, -0.01f, 0.115f), new Vector3(0.15f, 0.17f, 0.06f), shadow);
                for (int s = -1; s <= 1; s += 2)
                    RigKit.GlowPart("Eye", h, PrimitiveType.Sphere, new Vector3(0.035f * s, 0.005f, 0.143f), new Vector3(0.028f, 0.018f, 0.01f), st.Glow);
            }
            Transform chest = ToonCharacter.Mount(Anim, HumanBodyBones.Chest, Vector3.zero, "Poncho");
            if (chest != null)
            {
                RigKit.Part("Mantle", chest, PrimitiveType.Cylinder, new Vector3(0f, 0.17f, 0.0f), new Vector3(0.46f, 0.07f, 0.34f), cloth);
                RigKit.Part("Mantle Trim", chest, PrimitiveType.Cylinder, new Vector3(0f, 0.105f, 0.0f), new Vector3(0.47f, 0.01f, 0.35f), Skin(st.Trim));
                RigKit.Part("Tabard", chest, PrimitiveType.Cube, new Vector3(0f, -0.08f, 0.13f), new Vector3(0.2f, 0.4f, 0.025f), cloth, new Vector3(-6f, 0f, 0f));
                RigKit.GlowPart("Tabard Rune", chest, PrimitiveType.Cube, new Vector3(0f, -0.05f, 0.145f), new Vector3(0.05f, 0.05f, 0.006f), st.Glow * 0.6f, new Vector3(-6f, 0f, 45f));
            }
        }

        private void Bird(FolkStyle st)
        {
            // Bird folk: slim, with a beak, round eyes, a crest and tail feathers.
            Anim.transform.localScale = Vector3.Scale(Anim.transform.localScale, new Vector3(0.95f, 1f, 1f));
            ToonCharacter.Paint(Anim, Skin(st.Skin), Skin(st.Cloth));
            Material beak = Skin(new Color(1f, 0.72f, 0.25f));
            Material dark = ToonCharacter.Toon(new Color(0.04f, 0.05f, 0.08f), Color.white, Color.black, 0.2f, 0f);
            Material trim = Skin(st.Trim);
            Transform h = ToonCharacter.Mount(Anim, HumanBodyBones.Head, new Vector3(0f, 0.1f, 0f), "Bird Head");
            Head = h;
            if (h != null)
            {
                RigKit.Part("Beak Base", h, PrimitiveType.Sphere, new Vector3(0f, -0.03f, 0.13f), new Vector3(0.1f, 0.07f, 0.09f), beak);
                RigKit.Part("Beak Tip", h, PrimitiveType.Cube, new Vector3(0f, -0.035f, 0.185f), new Vector3(0.065f, 0.045f, 0.065f), beak, new Vector3(0f, 45f, 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    RigKit.Part("Eye White", h, PrimitiveType.Sphere, new Vector3(0.05f * s, 0.035f, 0.1f), new Vector3(0.065f, 0.075f, 0.05f), Skin(new Color(0.97f, 0.97f, 0.97f)));
                    RigKit.Part("Eye", h, PrimitiveType.Sphere, new Vector3(0.056f * s, 0.035f, 0.122f), new Vector3(0.035f, 0.045f, 0.02f), dark);
                    RigKit.GlowPart("Shine", h, PrimitiveType.Sphere, new Vector3(0.062f * s, 0.048f, 0.132f), Vector3.one * 0.011f, new Color(2f, 2f, 2f));
                }
                for (int i = 0; i < 3; i++)
                    RigKit.Part("Crest", h, PrimitiveType.Cube, new Vector3(0f, 0.13f - i * 0.01f, 0.02f - i * 0.05f), new Vector3(0.018f, 0.13f - i * 0.025f, 0.035f), trim, new Vector3(-35f - i * 12f, 0f, 0f));
            }
            Transform hips = ToonCharacter.Mount(Anim, HumanBodyBones.Hips, Vector3.zero, "Tail");
            if (hips != null)
                for (int s = -1; s <= 1; s++)
                    RigKit.Part("Tail Feather", hips, PrimitiveType.Cube, new Vector3(0.04f * s, -0.04f, -0.15f), new Vector3(0.05f, 0.015f, 0.22f), trim, new Vector3(-25f, 14f * s, 0f));
        }

        private void Moth(FolkStyle st)
        {
            // Moth folk: pale and fluffy, big dark eyes, feathery antennae and soft wings.
            ToonCharacter.Paint(Anim, Skin(st.Skin), Skin(st.Cloth));
            Material fluff = Skin(Color.Lerp(st.Skin, Color.white, 0.5f));
            Material dark = ToonCharacter.Toon(new Color(0.05f, 0.05f, 0.1f), Color.white, Color.black, 0.4f, 0f, 0.08f);
            Material wing = ToonCharacter.Toon(st.Cloth, new Color(0.7f, 0.7f, 0.9f), st.Glow * 0.08f, 0.9f, 0.004f);
            Transform h = ToonCharacter.Mount(Anim, HumanBodyBones.Head, new Vector3(0f, 0.1f, 0f), "Moth Head");
            Head = h;
            if (h != null)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    RigKit.Part("Eye", h, PrimitiveType.Sphere, new Vector3(0.058f * s, 0.02f, 0.098f), new Vector3(0.07f, 0.085f, 0.06f), dark);
                    RigKit.Part("Antenna", h, PrimitiveType.Cube, new Vector3(0.045f * s, 0.17f, 0.07f), new Vector3(0.012f, 0.14f, 0.012f), dark, new Vector3(30f, 0f, -18f * s));
                    RigKit.GlowPart("Antenna Tip", h, PrimitiveType.Sphere, new Vector3(0.07f * s, 0.235f, 0.11f), new Vector3(0.04f, 0.025f, 0.04f), st.Glow);
                }
            }
            Transform chest = ToonCharacter.Mount(Anim, HumanBodyBones.Chest, Vector3.zero, "Moth Chest");
            if (chest != null)
            {
                RigKit.Part("Fluff Collar", chest, PrimitiveType.Sphere, new Vector3(0f, 0.15f, 0.01f), new Vector3(0.32f, 0.11f, 0.28f), fluff);
                for (int s = -1; s <= 1; s += 2)
                {
                    RigKit.Part("Wing", chest, PrimitiveType.Sphere, new Vector3(0.19f * s, 0.02f, -0.15f), new Vector3(0.36f, 0.48f, 0.02f), wing, new Vector3(0f, 25f * s, 18f * s));
                    RigKit.Part("Wing Low", chest, PrimitiveType.Sphere, new Vector3(0.13f * s, -0.2f, -0.13f), new Vector3(0.2f, 0.26f, 0.018f), wing, new Vector3(0f, 20f * s, -10f * s));
                }
            }
        }

        /// <summary>Collapses the human head mesh (the people's own head replaces it). Animation never touches scale.</summary>
        private void HideHumanHead()
        {
            Transform head = Anim.GetBoneTransform(HumanBodyBones.Head);
            if (head != null) head.localScale = Vector3.one * 0.001f;
        }

        // ------------------------------------------------------------------ Fighters

        private bool fighter, armed, heavy;
        private float travel;
        private float hurtHeld;

        /// <summary>
        /// True for the story-fight people and rivals (any scene): raiders, toad bandits, crows, knights, echoes,
        /// Mudjaw, the golem, Corvus, Brakka, Zephyra and Kestrel. They get the Mixamo body and FolkRig dresses it
        /// in their own head, wings, cape, armor and weapon (FolkRig.DressToon).
        /// </summary>
        public static bool WantedFighter(FolkStyle style)
        {
            switch (style.Look)
            {
                case FolkLook.Toad: case FolkLook.Raider: case FolkLook.Crow: case FolkLook.Knight: case FolkLook.Echo:
                case FolkLook.Mudjaw: case FolkLook.Golem: case FolkLook.Corvus: case FolkLook.Forge: case FolkLook.Gale: case FolkLook.Android:
                    return ToonCharacter.Available && Resources.Load<RuntimeAnimatorController>("Characters/FighterAnimator") != null;
                default:
                    return false;
            }
        }

        /// <summary>Spawns a fighter body under 'rig' (already scaled to the style's Size), 1.75 rig units tall.</summary>
        public static FolkToon BuildFighter(Transform rig, FolkStyle st, GameObject custom = null)
        {
            Animator a = ToonCharacter.Spawn(rig, "Characters/FighterAnimator", 1.75f, st.Look + (custom != null ? " (TRELLIS)" : " (toon)"), custom);
            if (a == null) return null;
            FolkLook l = st.Look;
            float bulk = Mathf.Max(st.Bulk, l == FolkLook.Mudjaw || l == FolkLook.Golem ? 1.7f : l == FolkLook.Forge ? 1.3f : 1f);
            float wide = custom != null ? 1f : Mathf.Lerp(1f, bulk, 0.55f);   // A TRELLIS body already has its own build.
            if (custom == null)
                a.transform.localScale = Vector3.Scale(a.transform.localScale, new Vector3(wide, l == FolkLook.Mudjaw || l == FolkLook.Golem ? 0.92f : 1f, wide));
            var t = new FolkToon
            {
                Anim = a, fighter = true,
                armed = st.Gear == FolkGear.Sword || st.Gear == FolkGear.Hammer || st.Gear == FolkGear.Staff || st.Shield,
                heavy = st.Gear == FolkGear.Hammer || l == FolkLook.Mudjaw || l == FolkLook.Golem || l == FolkLook.Forge,
            };
            t.HandR = a.GetBoneTransform(HumanBodyBones.RightHand);
            a.Play(t.armed ? "LocoArmed" : "Locomotion", 0, Random.value);
            return t;
        }

        /// <summary>A joint on 'bone' at height 'rigY' (rig units, feet = 0), lined up with the model: for the torso and head.</summary>
        public Transform At(HumanBodyBones bone, float rigY, string name)
        {
            Transform b = Anim.GetBoneTransform(bone);
            if (b == null) return null;
            Transform rig = Anim.transform.parent;
            float boneY = rig.InverseTransformPoint(b.position).y;
            float modelPerRig = 1f / Mathf.Max(1e-4f, Anim.transform.localScale.y);
            return ToonCharacter.Mount(Anim, bone, new Vector3(0f, (rigY - boneY) * modelPerRig, 0f), name);
        }

        /// <summary>
        /// A joint on 'bone' whose -Y runs along the limb (toward 'toward', or along the forearm for a hand) and +Z is
        /// the body's front, like the code rig's joints with the limb hanging down: gear and shields fit it unchanged.
        /// </summary>
        public Transform Along(HumanBodyBones bone, HumanBodyBones toward, string name, bool fromParent = false)
        {
            Transform b = Anim.GetBoneTransform(bone), c = Anim.GetBoneTransform(toward);
            if (b == null || c == null) return null;
            Vector3 dir = fromParent ? b.position - c.position : c.position - b.position;
            Transform t = ToonCharacter.Mount(Anim, bone, Vector3.zero, name);
            Vector3 fwd = Anim.transform.forward;
            if (Mathf.Abs(Vector3.Dot(fwd, dir.normalized)) > 0.95f) fwd = Anim.transform.up;
            t.rotation = Quaternion.LookRotation(fwd, -dir.normalized) ;
            return t;
        }

        /// <summary>Collapses the human head (the people's own head is built over it). Animation never touches scale.</summary>
        public void HideHead()
        {
            Transform head = Anim.GetBoneTransform(HumanBodyBones.Head);
            if (head != null) head.localScale = Vector3.one * 0.001f;
        }

        // ------------------------------------------------------------------ Driving

        /// <summary>Called by FolkRig every frame with what the character is doing.</summary>
        public void Tick(float speed, FolkAct state, FolkAct act, float actAge, float actHold)
        {
            if (Anim == null) return;
            float dt = Time.deltaTime;
            // Legs only walk when the body really travels: knockback nudges and AI drift used to make them shuffle.
            travel = Mathf.Lerp(travel, speed, 1f - Mathf.Exp(-6f * dt));
            float legs = travel < (fighter ? 1.2f : 0.35f) ? 0f : travel;
            Anim.SetFloat("Speed", legs, 0.15f, dt);
            // A fresh gesture (wave, point, bow, hurt, throw) plays through once.
            if (act != FolkAct.Idle && actAge <= dt * 1.5f)
            {
                string g = fighter ? FighterState(act, true) : StateFor(act);
                if (g != null && g != Base)
                {
                    actState = g;
                    actUntil = Time.time + (g == "Hit" ? 0.5f : g == "ThrowRelease" ? 0.45f : Mathf.Max(2.2f, actHold));   // A long hold (a dance) lasts.
                    Go(g, Quick(g), true);
                    return;
                }
            }
            if (actState != null && Time.time < actUntil) return;
            actState = null;
            if (fighter)
            {
                // The AI holds "Hurt" once the fighter is down for good: after a moment that's the KO fall.
                hurtHeld = state == FolkAct.Hurt ? hurtHeld + dt : 0f;
                string s = state == FolkAct.Hurt && hurtHeld > 0.3f ? "Dying" : FighterState(state, false);
                Go(s, Quick(s));
            }
            else Go(StateFor(state) ?? "Locomotion", 0.25f);
        }

        private string Base => fighter && armed ? "LocoArmed" : "Locomotion";

        private string FighterState(FolkAct a, bool gesture)
        {
            switch (a)
            {
                case FolkAct.Windup: return heavy ? "HeavyWindup" : "SwordWindup";
                case FolkAct.Slash: return heavy ? "HeavySwing" : "SwordSwing";
                case FolkAct.Recover: return heavy ? "HeavyRecover" : "SwordRecover";
                case FolkAct.Aim: return "ThrowAim";
                case FolkAct.Throw: return "ThrowRelease";
                case FolkAct.Brace: return "Block";
                case FolkAct.Charge: return "Charge";
                case FolkAct.Stunned: return "Dizzy";
                case FolkAct.Hurt: return "Hit";
                case FolkAct.Cast: return "Cast";
                case FolkAct.Slam: return "Slam";
                case FolkAct.Spin: return "Spin";
                case FolkAct.Talk: return "Talk";
                case FolkAct.Dance: return "Dance";
                case FolkAct.Cheer: return Has("Cheer") ? "Cheer" : "Taunt";   // A power-up flex, not the mocking taunt.
                case FolkAct.Point: case FolkAct.Bow: return "Talk";
                default: return Base;   // Idle, Pant.
            }
        }

        /// <summary>Attacks snap in; everything else blends.</summary>
        private static float Quick(string s) =>
            s == "SwordSwing" || s == "HeavySwing" || s == "ThrowRelease" || s == "Hit" ? 0.05f : s.EndsWith("Windup") || s == "Block" ? 0.1f : 0.22f;

        private static string StateFor(FolkAct a)
        {
            switch (a)
            {
                case FolkAct.Talk: return "Talk";
                case FolkAct.Cheer: return "Cheer";
                case FolkAct.Point: case FolkAct.Bow: return "Wave";
                case FolkAct.Dance: return "Dance";
                case FolkAct.Hurt: case FolkAct.Stunned: return "Hit";
                default: return "Locomotion";
            }
        }

        private bool Has(string state) => Anim.HasState(0, Animator.StringToHash(state));

        private void Go(string state, float blend, bool restart = false)
        {
            if (!Has(state))   // An older controller without this state (e.g. Cheer before the animators rebuild).
            {
                state = Has("Wave") ? "Wave" : Has("Taunt") ? "Taunt" : null;
                if (state == null) return;
            }
            if (state == shown && !restart) return;
            shown = state;
            if (restart && Anim.GetCurrentAnimatorStateInfo(0).IsName(state)) Anim.Play(state, 0, 0f);
            else Anim.CrossFadeInFixedTime(state, blend);
        }
    }
}

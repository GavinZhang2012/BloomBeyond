using System.Collections.Generic;
using BloomBeyond.Core;
using UnityEngine;

namespace BloomBeyond.Combat.Rigs
{
    /// <summary>
    /// The Mixamo-animated, cel-shaded 3D characters (planet hero, Sensei Obsidian...).
    ///
    /// Every character is the same humanoid body (Resources/Characters/XBot.fbx: a surface mesh and a joints
    /// mesh) on one Mixamo skeleton, so every clip fits every character. Each one gets its own toon colors
    /// (BloomBeyond/Toon via Resources/Characters/Toon.mat), its own size, and its own gear mounted on the
    /// bones (helmets, beards, glowing cores), plus its own Animator controller (built by the editor
    /// script CharacterAnimators).
    /// </summary>
    public static class ToonCharacter
    {
        public const float ModelHeight = 1.78f;   // X Bot, standing.
        private static Material toonBase;
        private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        /// <summary>True once the toon material is imported (RigKit then cel-shades every code-built character).</summary>
        public static bool ToonReady => ToonBase != null;

        public static bool Available => Resources.Load<GameObject>("Characters/XBot") != null && ToonBase != null;

        private static Material ToonBase
        {
            get
            {
                if (toonBase == null) toonBase = Resources.Load<Material>("Characters/Toon");
                return toonBase;
            }
        }

        /// <summary>
        /// A custom rigged body made from a TRELLIS model (Resources/Characters/Trellis/&lt;key&gt;, built by the editor's
        /// TrellisCharacters tool from the Mixamo download), or null. It's pre-scaled to X Bot's height, so Spawn
        /// sizes it the same way, and it has the same Mixamo humanoid skeleton, so every clip fits.
        /// </summary>
        public static GameObject CustomBody(string key) => Resources.Load<GameObject>("Characters/Trellis/" + key);

        /// <summary>
        /// Spawns the body under 'parent' (feet at its origin, facing its +Z), sized to 'height' meters.
        /// 'body' = a custom body (CustomBody) instead of X Bot.
        /// </summary>
        public static Animator Spawn(Transform parent, string controller, float height, string name, GameObject body = null)
        {
            var prefab = body != null ? body : Resources.Load<GameObject>("Characters/XBot");
            var ctrl = Resources.Load<RuntimeAnimatorController>(controller);
            if (prefab == null || ctrl == null || ToonBase == null) return null;
            GameObject go = Object.Instantiate(prefab, parent);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * (height / ModelHeight);
            Animator a = go.GetComponent<Animator>();
            if (a == null) a = go.AddComponent<Animator>();
            a.runtimeAnimatorController = ctrl;
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.updateWhenOffscreen = true;   // Cartwheels and flips leave the bind-pose bounds.
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return a;
        }

        /// <summary>A toon material (cached by its settings).</summary>
        public static Material Toon(Color color, Color shade, Color emission, float rim = 0.7f, float outline = 0.005f, float highlight = 0f)
        {
            string key = $"{color}{shade}{emission}{rim}{outline}{highlight}";
            if (cache.TryGetValue(key, out Material m) && m != null) return m;
            m = new Material(ToonBase) { name = "Toon (runtime)" };
            m.SetColor("_BaseColor", color);
            m.SetColor("_ShadeColor", shade);
            m.SetColor("_EmissionColor", emission);
            m.SetFloat("_RimStrength", rim);
            m.SetFloat("_OutlineWidth", outline);
            m.SetFloat("_HighlightSize", highlight);
            cache[key] = m;
            return m;
        }

        /// <summary>Paints the body: 'surface' on the main shell, 'joints' on the joint/under-suit mesh.</summary>
        public static void Paint(Animator a, Material surface, Material joints)
        {
            foreach (SkinnedMeshRenderer r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool isJoints = r.name.ToLowerInvariant().Contains("joint");
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = isJoints ? joints : surface;
                r.sharedMaterials = mats;
            }
        }

        /// <summary>
        /// A mount point on a bone, lined up with the model (so +Z is the character's front, +Y up) and scaled
        /// like the model, at 'offset' meters (model space, at full X Bot size) from the bone. Gear parented to it
        /// follows the bone through every animation.
        /// </summary>
        public static Transform Mount(Animator a, HumanBodyBones bone, Vector3 offset, string name = "Mount")
        {
            Transform b = a.GetBoneTransform(bone);
            if (b == null) return null;
            Transform root = a.transform;
            var t = new GameObject(name).transform;
            t.SetParent(b, false);
            t.position = b.position + root.TransformVector(offset);
            t.rotation = root.rotation;
            Vector3 bl = b.lossyScale, rl = root.lossyScale;
            t.localScale = new Vector3(rl.x / Mathf.Max(1e-4f, bl.x), rl.y / Mathf.Max(1e-4f, bl.y), rl.z / Mathf.Max(1e-4f, bl.z));
            return t;
        }

        /// <summary>A glowing frozen copy of the current pose that fades out (dash / vanish after-images).</summary>
        public static void Ghost(Animator a, Color hdr, float seconds = 0.3f)
        {
            if (a == null || ImpactFx.GlowMaterial == null) return;
            foreach (SkinnedMeshRenderer r in a.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                var mesh = new Mesh();
                r.BakeMesh(mesh, true);
                var go = new GameObject("Ghost");
                go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ImpactFx.GlowMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var g = go.AddComponent<GhostFade>();
                g.Init(mr, mesh, hdr, seconds);
            }
        }
    }

    /// <summary>Fades a baked after-image and cleans up its mesh.</summary>
    public class GhostFade : MonoBehaviour
    {
        private MeshRenderer r;
        private Mesh mesh;
        private Color color;
        private float life, age;

        public void Init(MeshRenderer renderer, Mesh baked, Color hdr, float seconds)
        {
            r = renderer; mesh = baked; color = hdr; life = Mathf.Max(0.05f, seconds);
            FxKit.Tint(r, color);
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            float k = 1f - age / life;
            if (k <= 0f) { Destroy(gameObject); return; }
            FxKit.Tint(r, color * k * k);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }


    /// <summary>
    /// The hero as a Mixamo-animated toon character, on the 3D planets and in the side-view fights.
    /// It reads the same IHeroBody the old code rig did (speed, grounded, vertical speed) and drives its Animator:
    /// idle / walk / run, jump, fall, land, a dive roll after a big drop (planets), the Shift cartwheel and a flinch.
    /// In the fights the idle is a fighting stance (HeroFightAnimator).
    ///
    /// Fight moves (PlayerCombat calls the IHeroMoves methods) reuse the old rig's tuned DBZ poses and timings:
    /// each pose is laid over the animation by aiming the arm, leg and spine bones (so a jab snaps out in 0.035 s
    /// and a hit-stop freezes it at full extension). Powering up and the flash-step dash work the same way.
    /// Gear from the old rig rides on the bones: the helmet visor, the chest core and the energy scarf.
    /// </summary>
    public class HeroAvatar : MonoBehaviour, IHeroMoves
    {
        private const float Height = 1.5f;
        /// <summary>Resources/Characters/Trellis/Hero: the TRELLIS hero body, when installed.</summary>
        public const string CustomKey = "Hero";
        private Animator anim;
        private IHeroBody body;
        private EnergyScarf scarf;
        private MeshRenderer visor, core;
        private bool wasGrounded = true;
        private float lastVy, airTime, fastestFall, takeoffY, stepTimer;

        // Fight-move overlay.
        private HeroRig.Act act;
        private float actAge, actIn, actHold, actOut, actW, powerW, dashW;
        private string moveState;      // The Mixamo clip playing the current move (null = the pose overlay does it).
        private bool powerClip;        // Powering up with the PowerUp clip.
        private Transform hips, spine, chest, neck, uaL, uaR, faL, faR, handL, handR, thL, thR, shinL, shinR, footL, footR;

        public Animator Animator => anim;

        public static HeroAvatar Build(Transform visual, IHeroBody body)
        {
            if (visual == null || body == null || !ToonCharacter.Available) return null;
            string ctrl = body.BodyPlanar ? "Characters/HeroFightAnimator" : "Characters/HeroAnimator";
            if (Resources.Load<RuntimeAnimatorController>(ctrl) == null) return null;
            RigKit.HideOld(visual);
            // A TRELLIS-made hero (textured, with its own helmet and armor) if one is installed, else the X Bot one.
            GameObject custom = ToonCharacter.CustomBody(CustomKey);
            Animator a = ToonCharacter.Spawn(visual, ctrl, Height, custom != null ? "Hero (TRELLIS)" : "Hero (toon)", custom);
            if (a == null) return null;

            // Light armor shell over a dark under-suit whose joints glow faintly cyan (the custom body keeps its texture).
            if (custom == null)
                ToonCharacter.Paint(a,
                    ToonCharacter.Toon(new Color(0.8f, 0.85f, 0.93f), new Color(0.46f, 0.55f, 0.74f), Color.black, 0.75f, 0.0045f, 0.04f),
                    ToonCharacter.Toon(new Color(0.06f, 0.08f, 0.13f), new Color(0.6f, 0.7f, 0.9f), new Color(0f, 0.1f, 0.16f), 0.8f, 0.004f));

            var h = a.gameObject.AddComponent<HeroAvatar>();
            h.anim = a;
            h.body = body;
            h.Bones();
            if (custom == null) h.Gear();
            else h.Scarf();   // The model has its own helmet, visor and core: only the animated scarf is added.
            // The fights flinch on every hit taken (the planet hero calls Hurt() itself).
            if (body.BodyPlanar && body.BodyHealth != null) body.BodyHealth.Damaged += h.OnDamaged;
            return h;
        }

        private void OnDamaged(DamageInfo info) => Hurt();

        private void Bones()
        {
            Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
            hips = B(HumanBodyBones.Hips); spine = B(HumanBodyBones.Spine); chest = B(HumanBodyBones.Chest); neck = B(HumanBodyBones.Neck);
            uaL = B(HumanBodyBones.LeftUpperArm); uaR = B(HumanBodyBones.RightUpperArm);
            faL = B(HumanBodyBones.LeftLowerArm); faR = B(HumanBodyBones.RightLowerArm);
            handL = B(HumanBodyBones.LeftHand); handR = B(HumanBodyBones.RightHand);
            thL = B(HumanBodyBones.LeftUpperLeg); thR = B(HumanBodyBones.RightUpperLeg);
            shinL = B(HumanBodyBones.LeftLowerLeg); shinR = B(HumanBodyBones.RightLowerLeg);
            footL = B(HumanBodyBones.LeftFoot); footR = B(HumanBodyBones.RightFoot);
        }

        private void Gear()
        {
            Material plate = ToonCharacter.Toon(new Color(0.17f, 0.2f, 0.27f), new Color(0.6f, 0.65f, 0.8f), Color.black, 0.8f, 0.003f, 0.05f);
            var B = PrimitiveType.Cube; var S = PrimitiveType.Sphere;

            // Helmet: a visor band with the glowing slit, a crest fin and two ear fins with lights.
            Transform head = ToonCharacter.Mount(anim, HumanBodyBones.Head, new Vector3(0f, 0.1f, 0f), "Helmet Mount");
            if (head != null)
            {
                RigKit.Part("Visor Band", head, B, new Vector3(0f, 0.005f, 0.108f), new Vector3(0.19f, 0.06f, 0.05f), plate, new Vector3(-4f, 0f, 0f));
                visor = RigKit.GlowPart("Visor Slit", head, B, new Vector3(0f, 0.007f, 0.134f), new Vector3(0.16f, 0.024f, 0.012f), RigKit.RimBright, new Vector3(-4f, 0f, 0f));
                RigKit.Part("Crest Fin", head, B, new Vector3(0f, 0.125f, -0.03f), new Vector3(0.022f, 0.06f, 0.2f), plate, new Vector3(14f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2)
                {
                    RigKit.Part("Ear Fin", head, B, new Vector3(0.09f * s, -0.01f, 0f), new Vector3(0.025f, 0.08f, 0.12f), plate, new Vector3(-15f, 0f, 0f));
                    RigKit.GlowPart("Ear Light", head, B, new Vector3(0.104f * s, -0.005f, 0.02f), new Vector3(0.006f, 0.05f, 0.02f), RigKit.RimBright);
                }
            }

            // Chest: the glowing core bar in front, a back unit behind.
            Transform ch = ToonCharacter.Mount(anim, HumanBodyBones.UpperChest, Vector3.zero, "Chest Mount")
                           ?? ToonCharacter.Mount(anim, HumanBodyBones.Chest, Vector3.zero, "Chest Mount");
            if (ch != null)
            {
                core = RigKit.GlowPart("Core", ch, B, new Vector3(0f, 0.02f, 0.135f), new Vector3(0.045f, 0.13f, 0.02f), RigKit.RimBright);
                RigKit.Part("Back Unit", ch, B, new Vector3(0f, 0.02f, -0.14f), new Vector3(0.22f, 0.24f, 0.09f), plate);
                RigKit.GlowPart("Back Core", ch, B, new Vector3(0f, 0.02f, -0.19f), new Vector3(0.04f, 0.17f, 0.015f), RigKit.RimBright);
                RigKit.Part("Back Nozzle", ch, S, new Vector3(0f, -0.11f, -0.17f), new Vector3(0.1f, 0.06f, 0.08f), plate);
            }

            Scarf();
        }

        /// <summary>The energy scarf: hangs off the back of the neck and streams behind (it lives outside the model).</summary>
        private void Scarf()
        {
            Transform nk = ToonCharacter.Mount(anim, HumanBodyBones.Neck, new Vector3(0f, 0.02f, -0.07f), "Scarf Mount");
            if (nk != null) scarf = EnergyScarf.Create(body.BodyRoot, nk, Vector3.zero, ScarfColor());
        }

        private static Color ScarfColor()
        {
            Shop.Item item = Shop.Get(Shop.EquippedBlade);
            if (item != null && item.Id != Shop.BladeClassic) return item.BladeColor;
            return RigKit.RimBright;
        }

        private void Update()
        {
            if (anim == null || body == null) return;
            float dt = Time.deltaTime;
            Vector2 v = body.BodyVelocity;   // x = ground speed (sign ignored), y = vertical.
            bool grounded = body.BodyGrounded;

            float ground = Mathf.Abs(v.x);
            if (ground < 0.4f) ground = 0f;   // Hit nudges and tiny drifts don't start the run cycle.
            anim.SetFloat("Speed", body.BodyDashing ? 6.5f : ground, 0.06f, dt);
            // Footsteps: one per stride on the ground (quicker and louder running than walking).
            if (grounded && ground > 0.4f && !body.BodyDashing && moveState == null)
            {
                stepTimer -= dt;
                if (stepTimer <= 0f)
                {
                    bool run = ground > 4f;
                    Sfx.Play(SfxType.Footstep, run ? 0.28f : 0.18f);
                    stepTimer = run ? 0.28f : 0.44f;
                }
            }
            else stepTimer = 0.06f;   // The first step lands right after you start moving.
            anim.SetBool("Grounded", grounded);
            anim.SetFloat("VSpeed", v.y);

            // A sudden push upward = a jump (or a bounce off a critter).
            if (v.y > 4f && lastVy < 2f && moveState == null) anim.SetTrigger("Jump");   // Not when a move (an uppercut) launches you.

            float y = body.BodyRoot.position.y;
            if (grounded && wasGrounded) takeoffY = y;
            if (!grounded) { airTime += dt; fastestFall = Mathf.Min(fastestFall, v.y); }
            else if (!wasGrounded)
            {
                // Planets: dropping off anything about 1.4 m or higher (or a long, fast fall) ends in a dive roll.
                bool drop = takeoffY - y > 1.4f && fastestFall < -5f;
                if (!body.BodyPlanar && (drop || (airTime > 0.85f && fastestFall < -15f))) anim.SetTrigger("HardLand");
                takeoffY = y;
                airTime = 0f;
                fastestFall = 0f;
            }
            wasGrounded = grounded;
            lastVy = v.y;

            // Visor and core pulse; they flare while powering up or mid-attack.
            float flare = Mathf.Max(powerW, act == HeroRig.Act.None || act == HeroRig.Act.Hurt ? 0f : 0.6f);
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 3f) + flare * 0.6f;
            if (visor != null) FxKit.Tint(visor, RigKit.RimBright * pulse);
            if (core != null) FxKit.Tint(core, RigKit.RimBright * (0.7f + 0.3f * pulse + flare * 0.5f));
        }

        // ------------------------------------------------------------------ Fight-move overlay

        private void LateUpdate()
        {
            if (anim == null || body == null) return;
            float dt = Time.deltaTime;   // Game time: a hit-stop freezes the pose at its peak.
            bool fight = body.BodyPlanar;
            float k = 1f - Mathf.Exp(-14f * dt);
            bool powering = fight && body.BodyPowering;
            powerW = Mathf.Lerp(powerW, powering ? 1f : 0f, k);
            dashW = Mathf.Lerp(dashW, fight && body.BodyDashing ? 1f : 0f, 1f - Mathf.Exp(-30f * dt));
            if (powering != powerClip && Has("PowerUp"))
            {
                powerClip = powering;
                if (act == HeroRig.Act.None) Fade(powering ? "PowerUp" : Rest(), powering ? 0.12f : 0.2f);
            }

            if (act != HeroRig.Act.None)
            {
                actAge += dt;
                if (actAge < actIn) actW = FxKit.EaseOut(actAge / actIn);
                else if (actAge < actIn + actHold) actW = 1f;
                else actW = 1f - FxKit.EaseOut((actAge - actIn - actHold) / actOut);
                if (moveState != null && actAge >= actIn + actHold)
                {
                    // The move's clip has held its strike long enough: blend back to moving.
                    Fade(powerClip ? "PowerUp" : Rest(), actOut);
                    moveState = null;
                    act = HeroRig.Act.None;
                    actW = 0f;
                }
                if (actAge >= actIn + actHold + actOut) { act = HeroRig.Act.None; actW = 0f; }
            }

            if (powerW > 0.01f && !powerClip) Lay(HeroRig.Power, powerW);
            if (dashW > 0.01f) Lay(HeroRig.Dash, dashW);
            if (act != HeroRig.Act.None && actW > 0f && moveState == null) Lay(HeroRig.ActionPose(act), actW);

            scarf?.Tick(body.BodyBack, body.BodyPlanar, body.BodyDashing);
        }

        /// <summary>
        /// Lays an old-rig pose over the current animated pose with weight w. The angles mean what they meant on the
        /// code rig (model faces +Z; X swings a limb forward/back, Z splays it out; arms hang from the chest, legs
        /// from the hips), so each limb is turned to point where that rig's limb would point.
        /// </summary>
        private void Lay(in HeroRig.Pose p, float w)
        {
            Transform root = anim.transform;
            Quaternion R = root.rotation;
            Quaternion Rinv = Quaternion.Inverse(R);

            if (hips != null && root.parent != null) hips.position += root.parent.TransformVector(new Vector3(0f, p.HipsY * w, 0f));

            // Torso: half the bend on each spine bone, then the head counter-turns to stay on target.
            Quaternion half = R * Quaternion.Euler(p.SpineX * 0.5f * w, p.SpineY * 0.5f * w, 0f) * Rinv;
            if (spine != null) spine.rotation = half * spine.rotation;
            if (chest != null) chest.rotation = half * chest.rotation;
            if (neck != null) neck.rotation = R * Quaternion.Euler((p.NeckX - p.SpineX * 0.35f) * w, -p.SpineY * 0.4f * w, 0f) * Rinv * neck.rotation;

            Quaternion torso = R * Quaternion.Euler(p.SpineX, p.SpineY, 0f);
            Limb(uaL, faL, handL, torso * Quaternion.Euler(p.UaL, 0f, -p.UzL), p.ElL, w);
            Limb(uaR, faR, handR, torso * Quaternion.Euler(p.UaR, 0f, -p.UzR), p.ElR, w);
            Limb(thL, shinL, footL, R * Quaternion.Euler(p.ThL, 0f, 0f), p.KnL, w);
            Limb(thR, shinR, footR, R * Quaternion.Euler(p.ThR, 0f, 0f), p.KnR, w);
        }

        /// <summary>Points the upper bone along 'upper' (its rest = hanging down), then the lower bone, bent by 'bend' degrees.</summary>
        private static void Limb(Transform a, Transform b, Transform end, Quaternion upper, float bend, float w)
        {
            Aim(a, b, upper * Vector3.down, w);
            Aim(b, end, upper * Quaternion.Euler(bend, 0f, 0f) * Vector3.down, w);
        }

        private static void Aim(Transform bone, Transform child, Vector3 dir, float w)
        {
            if (bone == null || child == null) return;
            Vector3 cur = child.position - bone.position;
            if (cur.sqrMagnitude < 1e-8f) return;
            Vector3 target = Vector3.Slerp(cur.normalized, dir.normalized, w);
            bone.rotation = Quaternion.FromToRotation(cur, target) * bone.rotation;
        }

        private void Play(HeroRig.Act a, float fadeIn, float hold, float fadeOut)
        {
            act = a; actAge = 0f; actIn = fadeIn; actHold = hold; actOut = fadeOut;
            // A real Mixamo clip for the move when the controller has one (timed to reach its strike in about fadeIn).
            string s = MoveClip(a);
            moveState = s != null && Has(s) ? s : null;
            if (moveState != null) Fade(moveState, 0.03f, true);
        }

        private static string MoveClip(HeroRig.Act a)
        {
            switch (a)
            {
                case HeroRig.Act.PunchL: return "Jab";
                case HeroRig.Act.PunchR: return "Cross";
                case HeroRig.Act.Heavy: return "Heavy";
                case HeroRig.Act.Kick: return "RoundKick";
                case HeroRig.Act.Down: return "AirKick";
                case HeroRig.Act.Ki: case HeroRig.Act.Beam: return "KiPush";
                case HeroRig.Act.Crouch: return "Crouch";
                case HeroRig.Act.Uppercut: return "UppercutRise";
                case HeroRig.Act.Overhead: return "SmashRise";
                case HeroRig.Act.Dive: return "SmashDive";
                case HeroRig.Act.Comet: return "CometPunch";
                default: return null;   // Hurt, Tuck: the pose overlay.
            }
        }

        private bool Has(string state) => anim != null && anim.HasState(0, Animator.StringToHash(state));

        private string Rest() => body.BodyGrounded ? "Locomotion" : "Fall";

        /// <summary>Cross-fades to 'state'; 'restart' replays it from the top when it's already playing (a second jab).</summary>
        private void Fade(string state, float seconds, bool restart = false)
        {
            if (anim == null) return;
            int hash = Animator.StringToHash(state);
            if (restart && anim.GetCurrentAnimatorStateInfo(0).shortNameHash == hash) anim.Play(hash, 0, 0f);
            else anim.CrossFadeInFixedTime(hash, seconds);
        }

        // ------------------------------------------------------------------ IHeroMoves (same timings as the code rig)

        public void Punch(int step) => Play(step % 2 == 1 ? HeroRig.Act.PunchR : HeroRig.Act.PunchL, 0.035f, 0.07f, 0.12f);
        public void Kick() => Play(HeroRig.Act.Kick, 0.04f, 0.12f, 0.16f);
        public void DownStrike() => Play(HeroRig.Act.Down, 0.04f, 0.1f, 0.15f);
        public void Ki(bool beam) => Play(beam ? HeroRig.Act.Beam : HeroRig.Act.Ki, 0.04f, beam ? 0.3f : 0.12f, 0.16f);
        public void HeavyCrouch() => Play(HeroRig.Act.Crouch, 0.05f, 0.25f, 0.1f);
        public void HeavyStrike() => Play(HeroRig.Act.Heavy, 0.03f, 0.13f, 0.2f);
        public void Uppercut(float hold) => Play(HeroRig.Act.Uppercut, 0.04f, hold, 0.18f);
        public void Overhead(float hold) => Play(HeroRig.Act.Overhead, 0.06f, hold, 0.08f);
        public void Dive(float hold) => Play(HeroRig.Act.Dive, 0.04f, hold, 0.2f);
        public void Comet(float hold) => Play(HeroRig.Act.Comet, 0.03f, hold, 0.16f);
        public void Tuck(float hold) => Play(HeroRig.Act.Tuck, 0.03f, hold, 0.2f);
        public void Stagger() => Hurt();

        public void Cartwheel()
        {
            if (anim == null) return;
            anim.SetTrigger("Cartwheel");
            Sfx.Play(SfxType.Swing, 0.3f, 0.85f);
        }

        public void Hurt()
        {
            if (anim == null) return;
            anim.SetTrigger("Hit");
        }

        private void OnDestroy()
        {
            if (body != null && body.BodyPlanar && body.BodyHealth != null) body.BodyHealth.Damaged -= OnDamaged;
            if (scarf != null) Destroy(scarf.gameObject);
        }
    }
}

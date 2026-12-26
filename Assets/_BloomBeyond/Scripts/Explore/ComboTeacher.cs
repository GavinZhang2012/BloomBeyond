using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using BloomBeyond.Combat;
using BloomBeyond.Combat.Rigs;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Explore
{
    /// <summary>
    /// SENSEI OBSIDIAN: an old rock-nomad master meditating in mid-air at the Cinder-4 camp (the second island).
    ///
    /// Talk to him (E) and he gets up and SHOWS you each of the five combo moves (PlayerSkills.Combos) on a
    /// practice boulder: first the move, with its keys on a banner, then he explains it while he keeps
    /// repeating it. At the end the moves unlock.
    ///
    /// The twist: walk away after training and you overhear him reporting to Corvus on a crow-feather radio.
    /// Talk to him again and he admits it: he works for Corvus, who sent him to train you.
    ///
    /// He isn't in the planet scene file: he places himself when Planet_1-2_Cinder4 loads (see Bootstrap), and his
    /// look is built in code, so no scene rebuild is needed. To move him, change SpawnPosition.
    /// </summary>
    public class ComboTeacher : MonoBehaviour, IInteractable
    {
        public const string Speaker = "Sensei Obsidian";
        public const string OverheardFlag = "obsidianOverheard";
        public const string ConfessedFlag = "obsidianConfessed";
        private static readonly Vector3 SpawnPosition = new Vector3(5.5f, 0f, -1.5f);   // Camp, right of the landing spot.
        private static readonly Vector3 LookAt = new Vector3(0f, 0f, -4f);              // Faces where you arrive.
        private static readonly Color TalkColor = new Color(1f, 0.62f, 0.3f);
        private static readonly Color Lava = new Color(2.6f, 0.9f, 0.2f);
        private static readonly Color Ki = new Color(1.6f, 3.2f, 3.6f);

        private static readonly string[] Intro =
        {
            "Hmph. A little sprout who flails its fists... and calls it fighting.",
            "I am Obsidian. I taught the nomads to break boulders with their bare fists. Words are cheap. WATCH.",
        };

        private static readonly string[] MoveNames = { "METEOR SMASH", "RISING DRAGON", "COMET RUSH", "SPIRIT BARRAGE", "PHANTOM STEP" };
        private static readonly string[] MoveKeys = { "W + Shift + J", "W + J  (as you jump)", "Shift + J", "Shift + K", "Shift + L" };
        private static readonly string[] Explain =
        {
            "METEOR SMASH. Hold W and Shift, then strike with J. Leap to the sky... and fall on them like a mountain. The shockwave hits both sides!",
            "RISING DRAGON. Hold W and strike with J as you jump. You rise with your fist... and your enemy rises with it. Then keep hitting in the air.",
            "COMET RUSH. Shift and J together. Become a comet, pass THROUGH them... and let the boom behind you finish the job.",
            "SPIRIT BARRAGE. Shift and K. Plant yourself, even in the air, and let your energy rain on them.",
            "PHANTOM STEP. Shift and L. Vanish... and strike from the side they are not watching. It cracks armor too.",
        };

        private static readonly string[] Outro =
        {
            "Five moves. A lifetime to master them. They only work in a real fight, so go! Practice on the Scorch Raiders.",
        };

        private static readonly string[] Overheard =
        {
            "(into a crow-feather radio, not seeing you) ...Yes, Master Corvus. The sprout has all five moves.",
            "No. It does not know I work for you. ...Hmph. Of course I was gentle.",
        };

        private static readonly string[] Confession =
        {
            "Hmph. You heard. Good ears, sprout.",
            "Yes. I work for Corvus. Long ago he pulled me out of a lava flow, and I have served him ever since.",
            "He could not follow you here, so he sent me to sharpen you. Every move I showed you... he asked for.",
            "Whether that makes him your friend... that is a lesson you must learn on your own.",
        };

        private static readonly string[] Reminder =
        {
            "Forgotten already? Hmph. Watch again, then. Once each.",
        };

        private Transform body, marker, meditate, stance, armL, armR, legL, legR;
        private Transform boulder;
        private MeshRenderer[] cracks, boulderCracks;
        private MeshRenderer headband, ring;
        private Quaternion baseRotation, wantRotation;
        private Vector3 home, boulderHome;
        private bool busy, standing;
        private float bodyY;

        private static bool AllLearned
        {
            get
            {
                foreach (Skill s in PlayerSkills.Combos) if (!PlayerSkills.Has(s)) return false;
                return true;
            }
        }

        // ---------------------------------------------------------------- Placement

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;   // (Domain reload may be off: never subscribe twice.)
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Levels.All.Length < 2 || scene.name != Levels.All[1].PlanetScene) return;   // The second island only.
            if (FindAnyObjectByType<ComboTeacher>() != null) return;
            var go = new GameObject(Speaker);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = SpawnPosition;
            Vector3 to = LookAt - SpawnPosition;
            to.y = 0f;
            go.transform.rotation = Quaternion.LookRotation(to);
            go.AddComponent<ComboTeacher>();
        }

        // ---------------------------------------------------------------- Look

        private void Awake()
        {
            baseRotation = transform.rotation;
            wantRotation = baseRotation;
            home = transform.position;
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1f, 0f);
            col.radius = 0.6f;
            col.height = 2f;
            if (!BuildToon()) Build();
        }

        // ---------------------------------------------------------------- Look (toon, Mixamo-animated)

        private Animator anim;

        /// <summary>
        /// The cel-shaded sensei: a tall stone body whose joints glow like lava, with a white beard, a heavy brow,
        /// ember eyes, a cyan chi headband and an orange sash. Animated by SenseiAnimator (fight stance, talking,
        /// and the real martial-arts clips for each demonstration). False if the character assets are missing.
        /// </summary>
        private bool BuildToon()
        {
            if (ImpactFx.GlowMaterial == null || !ToonCharacter.Available) return false;
            GameObject custom = ToonCharacter.CustomBody("Obsidian");   // His TRELLIS model, once it's rigged.
            anim = ToonCharacter.Spawn(transform, "Characters/SenseiAnimator", 1.95f, custom != null ? "Obsidian (TRELLIS)" : "Obsidian (toon)", custom);
            if (anim == null) return false;
            body = anim.transform;
            if (custom != null) { Extras(); return true; }   // Beard, brow, headband, sash and staff are in the model.
            ToonCharacter.Paint(anim,
                ToonCharacter.Toon(new Color(0.66f, 0.62f, 0.6f), new Color(0.6f, 0.55f, 0.66f), Color.black, 0.5f, 0.006f),
                ToonCharacter.Toon(new Color(0.25f, 0.07f, 0.02f), new Color(1f, 0.8f, 0.7f), new Color(1.3f, 0.36f, 0.07f), 0.3f, 0.004f));
            Material beard = ToonCharacter.Toon(new Color(0.95f, 0.93f, 0.9f), new Color(0.62f, 0.66f, 0.8f), Color.black, 0.5f, 0.004f);
            Material basalt = ToonCharacter.Toon(new Color(0.2f, 0.17f, 0.17f), new Color(0.7f, 0.6f, 0.7f), Color.black, 0.4f, 0.004f);
            Material robe = ToonCharacter.Toon(new Color(0.86f, 0.4f, 0.15f), new Color(0.6f, 0.45f, 0.55f), Color.black, 0.5f, 0.004f);
            var S = PrimitiveType.Sphere; var B = PrimitiveType.Cube; var Y = PrimitiveType.Cylinder;

            Transform head = ToonCharacter.Mount(anim, HumanBodyBones.Head, new Vector3(0f, 0.1f, 0f), "Head Mount");
            if (head != null)
            {
                RigKit.Part("Beard", head, S, new Vector3(0f, -0.17f, 0.105f), new Vector3(0.11f, 0.26f, 0.07f), beard, new Vector3(22f, 0f, 0f));
                RigKit.Part("Beard Tip", head, S, new Vector3(0f, -0.29f, 0.14f), new Vector3(0.06f, 0.1f, 0.05f), beard, new Vector3(30f, 0f, 0f));
                RigKit.Part("Moustache", head, S, new Vector3(0f, -0.06f, 0.128f), new Vector3(0.17f, 0.03f, 0.04f), beard, new Vector3(0f, 0f, 0f));
                RigKit.Part("Brow", head, B, new Vector3(0f, 0.025f, 0.128f), new Vector3(0.17f, 0.03f, 0.035f), basalt, new Vector3(10f, 0f, 0f));
                for (int s = -1; s <= 1; s += 2)
                    RigKit.GlowPart("Eye", head, B, new Vector3(0.038f * s, 0.0f, 0.136f), new Vector3(0.035f, 0.012f, 0.01f), Lava);
                headband = RigKit.GlowPart("Chi Headband", head, Y, new Vector3(0f, 0.055f, 0.01f), new Vector3(0.19f, 0.016f, 0.262f), RigKit.RimDeep);
                RigKit.GlowPart("Headband Tail", head, B, new Vector3(0.03f, 0.0f, -0.14f), new Vector3(0.03f, 0.13f, 0.012f), RigKit.RimDeep, new Vector3(-35f, 0f, 20f));
            }
            Transform hips = ToonCharacter.Mount(anim, HumanBodyBones.Hips, new Vector3(0f, 0.05f, 0f), "Sash Mount");
            if (hips != null)
            {
                RigKit.Part("Sash", hips, B, new Vector3(0f, 0f, 0f), new Vector3(0.34f, 0.07f, 0.24f), robe, new Vector3(0f, 0f, 12f));
                RigKit.Part("Sash Tail", hips, B, new Vector3(0.12f, -0.13f, 0.1f), new Vector3(0.07f, 0.2f, 0.02f), robe, new Vector3(0f, 0f, 8f));
            }
            Transform chest = ToonCharacter.Mount(anim, HumanBodyBones.Chest, Vector3.zero, "Crack Mount");
            if (chest != null)
            {
                cracks = new MeshRenderer[2];
                cracks[0] = RigKit.GlowPart("Lava Crack", chest, B, new Vector3(-0.06f, 0.05f, 0.12f), new Vector3(0.012f, 0.12f, 0.01f), Lava, new Vector3(0f, 0f, 25f));
                cracks[1] = RigKit.GlowPart("Lava Crack", chest, B, new Vector3(0.07f, -0.04f, 0.12f), new Vector3(0.012f, 0.09f, 0.01f), Lava, new Vector3(0f, 0f, -30f));
            }
            Extras();
            return true;
        }

        /// <summary>The meditation ring, the lesson marker and his ember light (every look).</summary>
        private void Extras()
        {
            var B = PrimitiveType.Cube; var S = PrimitiveType.Sphere; var Y = PrimitiveType.Cylinder;
            ring =RigKit.GlowPart("Meditation Ring", transform, Y, new Vector3(0f, 0.03f, 0f), new Vector3(1.5f, 0.01f, 1.5f), Lava * 0.5f);
            marker = RigKit.Joint("Lesson Marker", transform, new Vector3(0f, 2.45f, 0f));
            RigKit.GlowPart("Bar", marker, B, new Vector3(0f, 0.12f, 0f), new Vector3(0.09f, 0.3f, 0.09f), new Color(2.6f, 2f, 0.5f));
            RigKit.GlowPart("Dot", marker, S, new Vector3(0f, -0.13f, 0f), Vector3.one * 0.1f, new Color(2.6f, 2f, 0.5f));
            var lightGo = new GameObject("Ember Glow");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.6f, 1.4f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.25f);
            l.range = 3.5f;
            l.intensity = 0.7f;
            l.shadows = LightShadows.None;
        }

        private void Play(string state) { if (anim != null) anim.CrossFadeInFixedTime(state, 0.1f); }

        private void Ghost(Color c, float seconds)
        {
            if (anim != null) ToonCharacter.Ghost(anim, c, seconds);
            else Afterimage.SpawnGlow(body, transform.position, c, seconds);
        }

        private void Build()
        {
            if (ImpactFx.GlowMaterial == null) return;
            Material basalt = RigKit.Lit(new Color(0.2f, 0.17f, 0.17f), 0.1f, 0.35f);
            Material stone = RigKit.Lit(new Color(0.46f, 0.41f, 0.39f), 0.05f, 0.3f);
            Material robe = RigKit.Lit(new Color(0.78f, 0.36f, 0.14f), 0f, 0.25f);
            Material beard = RigKit.Lit(new Color(0.92f, 0.9f, 0.86f), 0f, 0.2f);
            var S = PrimitiveType.Sphere; var C = PrimitiveType.Capsule; var B = PrimitiveType.Cube; var Y = PrimitiveType.Cylinder;

            ring = RigKit.GlowPart("Meditation Ring", transform, Y, new Vector3(0f, 0.08f, 0f), new Vector3(1.5f, 0.01f, 1.5f), Lava * 0.5f);
            body = RigKit.Joint("Body", transform, Vector3.zero);

            // Sitting: crossed legs and hands together (a meditation pose).
            meditate = RigKit.Joint("Meditate", body, Vector3.zero);
            RigKit.Part("Crossed Legs", meditate, S, new Vector3(0f, 0.62f, 0.05f), new Vector3(1.05f, 0.32f, 0.85f), robe);
            for (int s = -1; s <= 1; s += 2)
            {
                RigKit.Part("Foot", meditate, S, new Vector3(0.28f * s, 0.66f, 0.38f), new Vector3(0.22f, 0.12f, 0.3f), basalt);
                RigKit.Part("Arm", meditate, C, new Vector3(0.36f * s, 1.05f, 0.2f), new Vector3(0.17f, 0.24f, 0.17f), stone, new Vector3(-50f, 0f, -18f * s));
            }
            RigKit.Part("Hands", meditate, S, new Vector3(0f, 0.9f, 0.38f), new Vector3(0.3f, 0.18f, 0.2f), stone);

            // Standing (for the lessons): jointed legs and arms with big stone fists.
            stance = RigKit.Joint("Stance", body, Vector3.zero);
            legL = RigKit.Joint("Leg L", stance, new Vector3(-0.2f, 0.72f, 0f));
            legR = RigKit.Joint("Leg R", stance, new Vector3(0.2f, 0.72f, 0f));
            foreach (Transform leg in new[] { legL, legR })
            {
                RigKit.Part("Leg", leg, C, new Vector3(0f, -0.34f, 0f), new Vector3(0.24f, 0.36f, 0.24f), robe);
                RigKit.Part("Foot", leg, S, new Vector3(0f, -0.68f, 0.08f), new Vector3(0.24f, 0.12f, 0.34f), basalt);
            }
            armL = RigKit.Joint("Arm L", stance, new Vector3(-0.44f, 1.3f, 0f));
            armR = RigKit.Joint("Arm R", stance, new Vector3(0.44f, 1.3f, 0f));
            foreach (Transform arm in new[] { armL, armR })
            {
                RigKit.Part("Arm", arm, C, new Vector3(0f, -0.28f, 0f), new Vector3(0.18f, 0.28f, 0.18f), stone);
                RigKit.Part("Fist", arm, S, new Vector3(0f, -0.6f, 0f), Vector3.one * 0.24f, stone);
                RigKit.GlowPart("Knuckle Glow", arm, B, new Vector3(0f, -0.62f, 0.1f), new Vector3(0.16f, 0.04f, 0.04f), Lava);
            }
            stance.gameObject.SetActive(false);

            RigKit.Part("Torso", body, S, new Vector3(0f, 1.05f, 0f), new Vector3(0.78f, 0.82f, 0.62f), basalt);
            RigKit.Part("Sash", body, B, new Vector3(0f, 1.05f, 0.05f), new Vector3(0.82f, 0.14f, 0.6f), robe, new Vector3(0f, 0f, 32f));
            cracks = new MeshRenderer[3];
            cracks[0] = RigKit.GlowPart("Lava Crack", body, B, new Vector3(-0.16f, 1.2f, 0.3f), new Vector3(0.03f, 0.22f, 0.02f), Lava, new Vector3(0f, 0f, 25f));
            cracks[1] = RigKit.GlowPart("Lava Crack", body, B, new Vector3(0.2f, 0.92f, 0.28f), new Vector3(0.03f, 0.18f, 0.02f), Lava, new Vector3(0f, 0f, -30f));
            cracks[2] = RigKit.GlowPart("Lava Crack", body, B, new Vector3(0f, 1.25f, -0.31f), new Vector3(0.03f, 0.26f, 0.02f), Lava, new Vector3(0f, 0f, 10f));
            for (int s = -1; s <= 1; s += 2)
                RigKit.Part("Shoulder", body, S, new Vector3(0.4f * s, 1.3f, 0f), Vector3.one * 0.3f, stone);

            // Head: brow, glowing eyes, long white beard, and a cyan chi headband.
            RigKit.Part("Head", body, S, new Vector3(0f, 1.62f, 0.02f), new Vector3(0.48f, 0.46f, 0.46f), stone);
            RigKit.Part("Brow", body, B, new Vector3(0f, 1.7f, 0.2f), new Vector3(0.36f, 0.07f, 0.1f), basalt, new Vector3(10f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
                RigKit.GlowPart("Eye", body, B, new Vector3(0.1f * s, 1.64f, 0.235f), new Vector3(0.09f, 0.025f, 0.02f), Lava);
            RigKit.Part("Beard", body, S, new Vector3(0f, 1.36f, 0.2f), new Vector3(0.3f, 0.5f, 0.2f), beard, new Vector3(12f, 0f, 0f));
            RigKit.Part("Moustache", body, S, new Vector3(0f, 1.55f, 0.24f), new Vector3(0.34f, 0.07f, 0.09f), beard);
            headband = RigKit.GlowPart("Chi Headband", body, Y, new Vector3(0f, 1.76f, 0.02f), new Vector3(0.5f, 0.03f, 0.48f), RigKit.RimDeep);
            RigKit.GlowPart("Headband Tail", body, B, new Vector3(0.08f, 1.68f, -0.3f), new Vector3(0.05f, 0.2f, 0.02f), RigKit.RimDeep, new Vector3(-30f, 0f, 20f));

            // "!" while he has moves to teach.
            marker = RigKit.Joint("Lesson Marker", transform, new Vector3(0f, 2.45f, 0f));
            RigKit.GlowPart("Bar", marker, B, new Vector3(0f, 0.12f, 0f), new Vector3(0.09f, 0.3f, 0.09f), new Color(2.6f, 2f, 0.5f));
            RigKit.GlowPart("Dot", marker, S, new Vector3(0f, -0.13f, 0f), Vector3.one * 0.1f, new Color(2.6f, 2f, 0.5f));

            var lightGo = new GameObject("Ember Glow");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.6f, 1.4f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.25f);
            l.range = 3.5f;
            l.intensity = 0.7f;
            l.shadows = LightShadows.None;
        }

        private void BuildBoulder(Vector3 at)
        {
            Material rock = RigKit.Lit(new Color(0.28f, 0.24f, 0.23f), 0.05f, 0.25f);
            var root = new GameObject("Practice Boulder").transform;
            root.SetParent(transform.parent, true);
            root.position = at;
            var S = PrimitiveType.Sphere; var B = PrimitiveType.Cube;
            RigKit.Part("Rock", root, S, new Vector3(0f, 0.75f, 0f), new Vector3(1.4f, 1.5f, 1.3f), rock);
            RigKit.Part("Rock Lump", root, S, new Vector3(0.3f, 1.25f, 0.1f), new Vector3(0.8f, 0.7f, 0.8f), rock);
            RigKit.Part("Rock Base", root, S, new Vector3(-0.2f, 0.25f, 0.2f), new Vector3(1.3f, 0.6f, 1.2f), rock);
            boulderCracks = new MeshRenderer[3];
            boulderCracks[0] = RigKit.GlowPart("Crack", root, B, new Vector3(0f, 0.9f, 0.64f), new Vector3(0.05f, 0.5f, 0.03f), Lava * 0.2f, new Vector3(0f, 0f, 20f));
            boulderCracks[1] = RigKit.GlowPart("Crack", root, B, new Vector3(0.6f, 0.8f, 0f), new Vector3(0.03f, 0.45f, 0.05f), Lava * 0.2f, new Vector3(-15f, 0f, 0f));
            boulderCracks[2] = RigKit.GlowPart("Crack", root, B, new Vector3(-0.62f, 0.7f, 0f), new Vector3(0.03f, 0.4f, 0.05f), Lava * 0.2f, new Vector3(25f, 0f, 0f));
            boulder = root;
            boulderHome = at;
            Fx3D.Burst(at + Vector3.up * 0.8f, Lava, 2.2f, 0.4f);
            Sfx.Play(SfxType.Gate, 0.4f, 0.8f);
        }

        private void Update()
        {
            float t = Time.time;
            if (!busy) transform.rotation = Quaternion.RotateTowards(transform.rotation, wantRotation, 240f * Time.deltaTime);
            if (anim != null) anim.SetBool("Talking", Dialogue.Active && busy);
            else if (body != null)
                body.localPosition = standing ? new Vector3(0f, bodyY, 0f)
                                              : new Vector3(0f, 0.25f + Mathf.Sin(t * 1.4f) * 0.08f, 0f);   // Floating.
            if (marker != null)
            {
                marker.gameObject.SetActive(!AllLearned && !Dialogue.Active && !busy);
                marker.localPosition = new Vector3(0f, 2.45f + Mathf.Sin(t * 3f) * 0.08f, 0f);
                marker.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
            }
            float breath = 0.75f + 0.25f * Mathf.Sin(t * 1.4f);
            if (cracks != null) foreach (MeshRenderer c in cracks) FxKit.Tint(c, Lava * breath);
            FxKit.Tint(headband, RigKit.RimDeep * (0.8f + 0.2f * Mathf.Sin(t * 2.2f)));
            if (ring != null) ring.enabled = !standing;
            FxKit.Tint(ring, Lava * (0.3f + 0.15f * Mathf.Sin(t * 1.4f)));
            if (boulderCracks != null) foreach (MeshRenderer c in boulderCracks) FxKit.Tint(c, Lava * Mathf.Max(0.2f, crackFlash));
            crackFlash = Mathf.MoveTowards(crackFlash, 0f, 2.5f * Time.deltaTime);

            WatchForEavesdrop();
        }

        private float crackFlash;

        // ---------------------------------------------------------------- Talking

        public string GetPrompt(PlayerInteractor player)
        {
            if (busy) return null;
            return AllLearned ? $"[E] Talk to {Speaker}" : $"[E] Train with {Speaker}";
        }

        public void Interact(PlayerInteractor player)
        {
            if (busy) return;
            StartCoroutine(Lesson(player.transform, !AllLearned));
        }

        private IEnumerator Lesson(Transform player, bool firstTime)
        {
            busy = true;
            GameFlow flow = GameFlow.Ensure();
            FaceFlat(player.position);

            if (firstTime) yield return Say(Intro);
            else if (StoryFlags.Has(OverheardFlag) && StoryFlags.Set(ConfessedFlag)) { yield return Say(Confession); yield return Say(Reminder); }
            else yield return Say(Reminder);

            // Pick a spot beside him, side-on to you, so you see the moves from the side.
            Vector3 toPlayer = player.position - transform.position; toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.01f) toPlayer = transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, toPlayer.normalized);
            home = transform.position;
            BuildBoulder(home + side * 3.4f);

            flow.InputLocked = true;
            yield return StandUp();

            for (int i = 0; i < MoveNames.Length; i++)
            {
                flow.InputLocked = true;
                Hud.Banner(MoveNames[i], MoveKeys[i], 2.6f, TalkColor);
                yield return new WaitForSeconds(0.5f);
                yield return Demo(i);
                if (!firstTime) { yield return new WaitForSeconds(0.4f); continue; }
                // Now explain it, and keep showing it until you move on.
                Dialogue.Play(Speaker, TalkColor, new[] { Explain[i] });
                while (Dialogue.Active)
                {
                    for (float w = 0f; w < 0.7f && Dialogue.Active; w += Time.deltaTime) yield return null;
                    if (!Dialogue.Active) break;
                    yield return Demo(i);
                }
            }
            Hud.HideBanner();

            yield return SitDown();
            FaceFlat(player.position);
            if (firstTime)
            {
                yield return Say(Outro);
                int learned = 0;
                foreach (Skill s in PlayerSkills.Combos) if (PlayerSkills.Unlock(s)) learned++;
                if (learned > 0)
                {
                    Hud.Toast($"Learned {learned} combo moves! Try them in the next fight.", Hud.Gold);
                    Sfx.Play(SfxType.Chime, 0.6f);
                }
            }
            flow.InputLocked = false;
            wantRotation = baseRotation;
            busy = false;
        }

        private IEnumerator Say(string[] lines)
        {
            Dialogue.Play(Speaker, TalkColor, lines);
            while (Dialogue.Active) yield return null;
        }

        /// <summary>After training, walk away and you overhear him on a crow-feather radio... to Corvus.</summary>
        private void WatchForEavesdrop()
        {
            if (busy || !AllLearned || Dialogue.Active || StoryFlags.Has(OverheardFlag)) return;
            if (PlanetStage.Instance == null || PlanetStage.Instance.Player == null) return;
            Vector3 d = PlanetStage.Instance.Player.transform.position - transform.position; d.y = 0f;
            if (d.magnitude < 7f || d.magnitude > 16f) return;
            StoryFlags.Set(OverheardFlag);
            StartCoroutine(Eavesdrop());
        }

        private IEnumerator Eavesdrop()
        {
            busy = true;
            wantRotation = Quaternion.LookRotation(-(PlanetStage.Instance.Player.transform.position - transform.position).WithY(0f));
            Sfx.Play(SfxType.Talk, 0.4f, 0.6f);
            yield return Say(Overheard);
            Hud.Pip("Did he just say... MASTER Corvus?! He works for CORVUS?", 4.5f);
            yield return new WaitForSeconds(0.5f);
            wantRotation = baseRotation;
            busy = false;
        }

        // ---------------------------------------------------------------- Demonstrations

        private IEnumerator StandUp()
        {
            Fx3D.Burst(transform.position + Vector3.up * 0.9f, Lava, 1.6f, 0.3f);
            standing = true;
            if (anim != null) { Play("Stance"); yield return new WaitForSeconds(0.2f); yield break; }
            meditate.gameObject.SetActive(false);
            stance.gameObject.SetActive(true);
            yield return Tween(0.3f, k => { bodyY = Mathf.Lerp(0.3f, 0f, k); Pose(10f, 10f, 0f, 0f); });
            Sfx.Play(SfxType.Land, 0.4f, 0.7f);
        }

        private IEnumerator SitDown()
        {
            if (boulder != null)
            {
                Fx3D.Burst(boulder.position + Vector3.up * 0.8f, Lava, 2f, 0.35f);
                Destroy(boulder.gameObject);
                boulder = null;
                boulderCracks = null;
            }
            transform.position = home;
            if (stance != null) stance.gameObject.SetActive(false);
            if (meditate != null) meditate.gameObject.SetActive(true);
            Play("Stance");
            standing = false;
            Fx3D.Burst(transform.position + Vector3.up * 0.9f, Lava, 1.4f, 0.3f);
            yield return new WaitForSeconds(0.2f);
        }

        private IEnumerator Demo(int i)
        {
            if (boulder == null) yield break;
            transform.position = home;
            boulder.position = boulderHome;
            Face(boulderHome);
            if (anim != null)
            {
                yield return ToonDemo(i);
                transform.position = home;
                boulder.position = boulderHome;
                body.gameObject.SetActive(true);
                Play("Stance");
                Face(boulderHome);
                yield break;
            }
            switch (i)
            {
                case 0: yield return MeteorSmash(); break;
                case 1: yield return RisingDragon(); break;
                case 2: yield return CometRush(); break;
                case 3: yield return SpiritBarrage(); break;
                default: yield return PhantomStep(); break;
            }
            transform.position = home;
            boulder.position = boulderHome;
            body.gameObject.SetActive(true);
            bodyY = 0f;
            Pose(10f, 10f, 0f, 0f);
            Face(boulderHome);
        }

        private Vector3 Dir => (boulderHome - home).WithY(0f).normalized;

        // W + Shift + J: leap high, crash down in front of it, a shockwave both ways.
        private IEnumerator MeteorSmash()
        {
            yield return Tween(0.18f, k => { bodyY = -0.25f * k; Pose(40f, 40f, -30f * k, -30f * k); });
            Sfx.Play(SfxType.Jump, 0.5f, 0.8f);
            Vector3 from = home, apex = boulderHome - Dir * 0.9f + Vector3.up * 4.2f;
            yield return Tween(0.42f, k => { transform.position = Vector3.Lerp(from, apex, Ease(k)); bodyY = 0f; Pose(-170f, -170f, -70f, -70f); });
            Fx3D.Burst(transform.position + Vector3.up * 2.2f, Lava, 1.2f, 0.25f);
            yield return new WaitForSeconds(0.12f);
            Vector3 land = boulderHome - Dir * 0.9f;
            yield return Tween(0.12f, k => { transform.position = Vector3.Lerp(apex, land, k * k); Pose(-60f, -60f, 0f, 0f); });
            Fx3D.Ring(land + Vector3.up * 0.05f, Lava, 4.5f, 0.5f);
            Fx3D.Ring(land + Vector3.up * 0.05f, Ki, 3f, 0.35f);
            Fx3D.Burst(land + Vector3.up * 0.4f, Lava, 2.6f, 0.3f);
            Sfx.Play(SfxType.BossHit, 0.7f);
            StartCoroutine(Jolt(Dir, 0.45f));
            yield return Tween(0.2f, k => bodyY = -0.3f * (1f - k));
            yield return Hop(land, home, 0.35f);
        }

        // W + J while jumping: an uppercut that carries it up with you, then hits in the air.
        private IEnumerator RisingDragon()
        {
            Vector3 front = boulderHome - Dir * 1.15f;
            yield return Dash(home, front, 0.16f);
            Sfx.Play(SfxType.Swing, 0.6f, 0.8f);
            Fx3D.Burst(boulderHome + Vector3.up * 1f, Lava, 1.6f, 0.25f);
            crackFlash = 1f;
            yield return Tween(0.34f, k =>
            {
                float e = Ease(k);
                transform.position = front + Vector3.up * 3f * e;
                boulder.position = boulderHome + Vector3.up * 3f * Ease(Mathf.Clamp01(k * 1.2f));
                Pose(10f, -175f, -40f, 10f);
            });
            for (int h = 0; h < 3; h++)
            {
                bool left = h % 2 == 0;
                yield return Tween(0.09f, k => Pose(left ? -90f * k : 10f, left ? 10f : -90f * k, -20f, 10f));
                Fx3D.Burst(boulder.position + Vector3.up * 0.8f - Dir * 0.5f, h == 2 ? Lava : Ki, h == 2 ? 1.8f : 1f, 0.2f);
                Sfx.Play(SfxType.Hit, 0.5f, 1f + h * 0.1f);
                StartCoroutine(Jolt(Dir, 0.2f));
            }
            Vector3 top = transform.position, btop = boulder.position;
            yield return Tween(0.3f, k =>
            {
                transform.position = Vector3.Lerp(top, front, k * k);
                boulder.position = Vector3.Lerp(btop, boulderHome, k * k);
                Pose(30f, 30f, -30f, -30f);
            });
            Fx3D.Ring(boulderHome + Vector3.up * 0.05f, Lava, 2.5f, 0.35f);
            Sfx.Play(SfxType.Land, 0.6f, 0.7f);
            yield return Hop(front, home, 0.3f);
        }

        // Shift + J: a comet straight THROUGH it, then the boom goes off behind you.
        private IEnumerator CometRush()
        {
            yield return Tween(0.15f, k => { bodyY = -0.2f * k; Pose(50f, 50f, -20f, 20f); });
            Vector3 past = boulderHome + Dir * 2.6f;
            Sfx.Play(SfxType.Dash, 0.6f, 0.8f);
            float last = -1f;
            yield return Tween(0.18f, k =>
            {
                transform.position = Vector3.Lerp(home, past, k);
                bodyY = 0.2f;
                Pose(-100f, 60f, -40f, 30f);
                if (k - last > 0.12f) { last = k; Ghost(Lava * 0.6f, 0.35f); }
            });
            Fx3D.Burst(boulderHome + Vector3.up * 0.9f, Lava, 1f, 0.2f);
            yield return Tween(0.12f, k => bodyY = 0.2f * (1f - k));
            Face(home);
            yield return new WaitForSeconds(0.2f);
            Fx3D.Burst(boulderHome + Vector3.up * 0.9f, Lava, 3.2f, 0.4f);
            Fx3D.Ring(boulderHome + Vector3.up * 0.9f, Ki, 3f, 0.4f);
            Sfx.Play(SfxType.BossHit, 0.6f, 1.2f);
            StartCoroutine(Jolt(Dir, 0.5f));
            yield return new WaitForSeconds(0.35f);
            yield return Hop(past, home, 0.4f);
        }

        // Shift + K: plant yourself in the air and rain energy on it.
        private IEnumerator SpiritBarrage()
        {
            Vector3 up = home + Vector3.up * 1.6f;
            yield return Tween(0.22f, k => { transform.position = Vector3.Lerp(home, up, Ease(k)); Pose(-90f, -90f, -30f, 10f); });
            for (int b = 0; b < 10; b++)
            {
                bool left = b % 2 == 0;
                Pose(left ? -95f : -80f, left ? -80f : -95f, -30f, 10f);
                Vector3 from = transform.position + Vector3.up * 1.05f + Dir * 0.7f;
                Vector3 to = boulderHome + Vector3.up * UnityEngine.Random.Range(0.4f, 1.4f)
                           + Vector3.Cross(Vector3.up, Dir) * UnityEngine.Random.Range(-0.5f, 0.5f) - Dir * 0.5f;
                DemoBolt.Fire(from, to, 0.16f, Ki, () => { Fx3D.Burst(to, Ki, 0.7f, 0.15f); crackFlash = 0.7f; });
                Sfx.Play(SfxType.Reflect, 0.25f, 1.2f + (b % 3) * 0.1f);
                yield return new WaitForSeconds(0.07f);
            }
            yield return new WaitForSeconds(0.2f);
            StartCoroutine(Jolt(Dir, 0.3f));
            yield return Tween(0.22f, k => { transform.position = Vector3.Lerp(up, home, k * k); Pose(10f, 10f, 0f, 0f); });
            Sfx.Play(SfxType.Land, 0.4f, 0.8f);
        }

        // Shift + L: vanish, appear behind it, strike the side it isn't watching. Cracks armor.
        private IEnumerator PhantomStep()
        {
            Ghost(Ki, 0.4f);
            Fx3D.Burst(transform.position + Vector3.up * 1f, Ki, 1.3f, 0.25f);
            Sfx.Play(SfxType.Dash, 0.5f, 1.3f);
            body.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.28f);
            Vector3 behind = boulderHome + Dir * 1.2f;
            transform.position = behind;
            Face(boulderHome);
            body.gameObject.SetActive(true);
            Fx3D.Burst(behind + Vector3.up * 1f, Ki, 1.3f, 0.25f);
            yield return Tween(0.1f, k => Pose(40f, 40f, 30f * k, 0f));
            yield return Tween(0.1f, k => Pose(-60f, 20f, -100f * k, 0f));
            Fx3D.Burst(boulderHome + Vector3.up * 0.9f, Lava, 2.4f, 0.35f);
            Fx3D.Ring(boulderHome + Vector3.up * 0.9f, Ki, 2.2f, 0.3f);
            crackFlash = 2.5f;   // "Cracks armor."
            Sfx.Play(SfxType.BossHit, 0.6f, 1.4f);
            StartCoroutine(Jolt(-Dir, 0.45f));
            yield return new WaitForSeconds(0.35f);
            Ghost(Ki, 0.4f);
            body.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.2f);
            transform.position = home;
            body.gameObject.SetActive(true);
            Fx3D.Burst(home + Vector3.up * 1f, Ki, 1.1f, 0.2f);
        }

        // ---------------------------------------------------------------- Demonstrations (toon sensei, real clips)
        // The clips play in place; his script slides him along the ground to match, so the timings below follow
        // the clips (frames at 30 fps): e.g. the Flying Knee Combo pushes off at ~0.5 s and smashes down at ~1.5 s.

        private IEnumerator ToonDemo(int i)
        {
            switch (i)
            {
                case 0: yield return ToonMeteorSmash(); break;
                case 1: yield return ToonRisingDragon(); break;
                case 2: yield return ToonCometRush(); break;
                case 3: yield return ToonSpiritBarrage(); break;
                default: yield return ToonPhantomStep(); break;
            }
        }

        private static IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        // W + Shift + J: leap high, crash down in front of it, a shockwave both ways.
        private IEnumerator ToonMeteorSmash()
        {
            Vector3 land = boulderHome - Dir * 1.0f;
            Play("Smash");
            yield return Wait(0.45f);
            Sfx.Play(SfxType.Jump, 0.5f, 0.8f);
            yield return Tween(1.0f, k => transform.position = Vector3.Lerp(home, land, Ease(k)));
            yield return Wait(0.06f);
            Fx3D.Ring(land + Vector3.up * 0.05f, Lava, 4.5f, 0.5f);
            Fx3D.Ring(land + Vector3.up * 0.05f, Ki, 3f, 0.35f);
            Fx3D.Burst(land + Vector3.up * 0.4f, Lava, 2.6f, 0.3f);
            Sfx.Play(SfxType.BossHit, 0.7f);
            StartCoroutine(Jolt(Dir, 0.45f));
            yield return Wait(0.95f);
            yield return Hop(land, home, 0.35f);
        }

        // W + J while jumping: an uppercut that carries it up with you, then hits in the air.
        private IEnumerator ToonRisingDragon()
        {
            Vector3 front = boulderHome - Dir * 1.05f;
            yield return Dash(home, front, 0.16f);
            Play("Uppercut");
            yield return Wait(0.36f);
            Sfx.Play(SfxType.Swing, 0.6f, 0.8f);
            Fx3D.Burst(boulderHome + Vector3.up * 1f, Lava, 1.6f, 0.25f);
            crackFlash = 1f;
            yield return Tween(0.34f, k =>
            {
                transform.position = front + Vector3.up * 2.2f * Ease(k);
                boulder.position = boulderHome + Vector3.up * 3f * Ease(Mathf.Clamp01(k * 1.2f));
            });
            Play("Punches");
            for (int h = 0; h < 3; h++)
            {
                yield return Wait(0.11f);
                Fx3D.Burst(boulder.position + Vector3.up * 0.8f - Dir * 0.5f, h == 2 ? Lava : Ki, h == 2 ? 1.8f : 1f, 0.2f);
                Sfx.Play(SfxType.Hit, 0.5f, 1f + h * 0.1f);
                StartCoroutine(Jolt(Dir, 0.2f));
            }
            Play("Stance");
            Vector3 top = transform.position, btop = boulder.position;
            yield return Tween(0.3f, k =>
            {
                transform.position = Vector3.Lerp(top, front, k * k);
                boulder.position = Vector3.Lerp(btop, boulderHome, k * k);
            });
            Fx3D.Ring(boulderHome + Vector3.up * 0.05f, Lava, 2.5f, 0.35f);
            Sfx.Play(SfxType.Land, 0.6f, 0.7f);
            yield return Hop(front, home, 0.3f);
        }

        // Shift + J: a comet straight THROUGH it, then the boom goes off behind you.
        private IEnumerator ToonCometRush()
        {
            Vector3 past = boulderHome + Dir * 2.6f;
            Play("Kick");
            yield return Wait(0.15f);
            Sfx.Play(SfxType.Dash, 0.6f, 0.8f);
            float last = -1f;
            yield return Tween(0.4f, k =>
            {
                transform.position = Vector3.Lerp(home, past, Ease(k));
                if (k - last > 0.15f) { last = k; Ghost(Lava * 0.6f, 0.35f); }
            });
            Fx3D.Burst(boulderHome + Vector3.up * 0.9f, Lava, 1f, 0.2f);
            yield return Wait(0.35f);
            Face(home);
            Fx3D.Burst(boulderHome + Vector3.up * 0.9f, Lava, 3.2f, 0.4f);
            Fx3D.Ring(boulderHome + Vector3.up * 0.9f, Ki, 3f, 0.4f);
            Sfx.Play(SfxType.BossHit, 0.6f, 1.2f);
            StartCoroutine(Jolt(Dir, 0.5f));
            yield return Wait(0.4f);
            yield return Hop(past, home, 0.4f);
        }

        // Shift + K: plant yourself in the air and rain energy on it from both fists.
        private IEnumerator ToonSpiritBarrage()
        {
            Vector3 up = home + Vector3.up * 1.4f;
            yield return Tween(0.22f, k => transform.position = Vector3.Lerp(home, up, Ease(k)));
            Play("Punches");
            Transform handL = anim.GetBoneTransform(HumanBodyBones.LeftHand), handR = anim.GetBoneTransform(HumanBodyBones.RightHand);
            for (int b = 0; b < 12; b++)
            {
                Transform hand = b % 2 == 0 ? handR : handL;
                Vector3 from = hand != null ? hand.position : transform.position + Vector3.up * 1.3f;
                Vector3 to = boulderHome + Vector3.up * UnityEngine.Random.Range(0.4f, 1.4f)
                           + Vector3.Cross(Vector3.up, Dir) * UnityEngine.Random.Range(-0.5f, 0.5f) - Dir * 0.5f;
                DemoBolt.Fire(from, to, 0.16f, Ki, () => { Fx3D.Burst(to, Ki, 0.7f, 0.15f); crackFlash = 0.7f; });
                Sfx.Play(SfxType.Reflect, 0.25f, 1.2f + (b % 3) * 0.1f);
                yield return Wait(0.09f);
            }
            yield return Wait(0.15f);
            StartCoroutine(Jolt(Dir, 0.3f));
            Play("Stance");
            yield return Tween(0.22f, k => transform.position = Vector3.Lerp(up, home, k * k));
            Sfx.Play(SfxType.Land, 0.4f, 0.8f);
        }

        // Shift + L: vanish, appear behind it, flip-kick the side it isn't watching. Cracks armor.
        private IEnumerator ToonPhantomStep()
        {
            Ghost(Ki, 0.4f);
            Fx3D.Burst(transform.position + Vector3.up * 1f, Ki, 1.3f, 0.25f);
            Sfx.Play(SfxType.Dash, 0.5f, 1.3f);
            body.gameObject.SetActive(false);
            yield return Wait(0.28f);
            Vector3 behind = boulderHome + Dir * 2.8f, strike = boulderHome + Dir * 1.0f;
            transform.position = behind;
            Face(boulderHome);
            body.gameObject.SetActive(true);
            Play("Flip");
            Fx3D.Burst(behind + Vector3.up * 1f, Ki, 1.3f, 0.25f);
            yield return Tween(0.95f, k => transform.position = Vector3.Lerp(behind, strike, Ease(k)));
            yield return Wait(0.1f);
            Fx3D.Burst(boulderHome + Vector3.up * 0.9f, Lava, 2.4f, 0.35f);
            Fx3D.Ring(boulderHome + Vector3.up * 0.9f, Ki, 2.2f, 0.3f);
            crackFlash = 2.5f;   // "Cracks armor."
            Sfx.Play(SfxType.BossHit, 0.6f, 1.4f);
            StartCoroutine(Jolt(-Dir, 0.45f));
            yield return Wait(0.7f);
            Ghost(Ki, 0.4f);
            body.gameObject.SetActive(false);
            yield return Wait(0.2f);
            transform.position = home;
            body.gameObject.SetActive(true);
            Fx3D.Burst(home + Vector3.up * 1f, Ki, 1.1f, 0.2f);
        }

        // ---------------------------------------------------------------- Motion helpers

        private static IEnumerator Tween(float seconds, Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
        }

        private static float Ease(float k) => 1f - (1f - k) * (1f - k);

        private IEnumerator Hop(Vector3 from, Vector3 to, float seconds)
        {
            Face(to);
            yield return Tween(seconds, k =>
            {
                transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.9f;
                Pose(20f, 20f, -40f * Mathf.Sin(k * Mathf.PI), -40f * Mathf.Sin(k * Mathf.PI));
            });
            Face(boulderHome);
        }

        private IEnumerator Dash(Vector3 from, Vector3 to, float seconds)
        {
            float last = -1f;
            Sfx.Play(SfxType.Dash, 0.4f);
            yield return Tween(seconds, k =>
            {
                transform.position = Vector3.Lerp(from, to, k);
                Pose(50f, 50f, -30f, 30f);
                if (k - last > 0.25f) { last = k; Ghost(Lava * 0.4f, 0.25f); }
            });
        }

        /// <summary>The boulder rocks away from the hit and settles back.</summary>
        private IEnumerator Jolt(Vector3 dir, float amount)
        {
            if (boulder == null) yield break;
            crackFlash = Mathf.Max(crackFlash, 1.2f);
            for (float t = 0f; t < 0.4f && boulder != null; t += Time.deltaTime)
            {
                float k = t / 0.4f;
                float w = Mathf.Sin(k * Mathf.PI * 3f) * (1f - k) * amount;
                boulder.rotation = Quaternion.AngleAxis(w * 25f, Vector3.Cross(Vector3.up, dir));
                yield return null;
            }
            if (boulder != null) boulder.rotation = Quaternion.identity;
        }

        /// <summary>Shoulder and hip swing in degrees (0 = hanging down, -90 = straight forward, -180 = straight up).</summary>
        private void Pose(float armLX, float armRX, float legLX, float legRX)
        {
            if (armL == null) return;
            armL.localRotation = Quaternion.Euler(armLX, 0f, 8f);
            armR.localRotation = Quaternion.Euler(armRX, 0f, -8f);
            legL.localRotation = Quaternion.Euler(legLX, 0f, 3f);
            legR.localRotation = Quaternion.Euler(legRX, 0f, -3f);
        }

        private void Face(Vector3 point)
        {
            Vector3 d = (point - transform.position).WithY(0f);
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        }

        private void FaceFlat(Vector3 point)
        {
            Vector3 d = (point - transform.position).WithY(0f);
            if (d.sqrMagnitude > 0.01f) wantRotation = Quaternion.LookRotation(d);
        }
    }

    /// <summary>A purely visual energy pellet for the sensei's demos (hits nothing).</summary>
    public class DemoBolt : MonoBehaviour
    {
        private Vector3 from, to;
        private float life, age;
        private Action arrive;

        public static void Fire(Vector3 from, Vector3 to, float seconds, Color hdr, Action onArrive)
        {
            if (ImpactFx.CoreMaterial == null) { onArrive?.Invoke(); return; }
            var go = new GameObject("Demo Bolt");
            go.transform.position = from;
            RigKit.GlowPart("Glow", go.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.22f, hdr);
            var b = go.AddComponent<DemoBolt>();
            b.from = from; b.to = to; b.life = seconds; b.arrive = onArrive;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float k = Mathf.Clamp01(age / life);
            transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.3f;
            if (k >= 1f) { arrive?.Invoke(); Destroy(gameObject); }
        }
    }

    internal static class VecExt
    {
        public static Vector3 WithY(this Vector3 v, float y) => new Vector3(v.x, y, v.z);
    }
}

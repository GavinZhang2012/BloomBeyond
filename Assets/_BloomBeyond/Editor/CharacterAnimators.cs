using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BloomBeyond.EditorTools
{
    /// <summary>
    /// Builds the Animator controllers for the Mixamo-animated characters (and the shared toon material)
    /// into Resources/Characters, where the game loads them:
    ///
    ///   HeroAnimator    the planet hero: idle / walk / run blended by Speed, jump → fall → land, a hard-landing
    ///                   dive roll, the Shift cartwheel and a hit flinch.
    ///   SenseiAnimator  Sensei Obsidian: fight stance, talking, and one state per demonstrated move
    ///                   (his script cross-fades into them by name).
    ///
    /// Runs by itself whenever a character FBX is (re)imported; also Bloom Beyond → Rebuild Character Animators.
    /// </summary>
    internal static class CharacterAnimators
    {
        private const string Out = "Assets/_BloomBeyond/Resources/Characters";
        public const string HeroPath = Out + "/HeroAnimator.controller";
        public const string FightPath = Out + "/HeroFightAnimator.controller";
        public const string SenseiPath = Out + "/SenseiAnimator.controller";
        public const string FolkPath = Out + "/FolkAnimator.controller";
        public const string FighterPath = Out + "/FighterAnimator.controller";
        public const string ToonPath = Out + "/Toon.mat";
        private const string ToonShader = "BloomBeyond/Toon";

        private static bool queued;

        /// <summary>Bump when the builder changes: the animators then rebuild by themselves on the next compile.</summary>
        private const int BuildVersion = 3;   // 3: real Cheer and Dance states for villagers and fighters.

        [InitializeOnLoadMethod]
        private static void RebuildIfStale()
        {
            string key = "BloomBeyond.AnimatorsVersion." + Application.dataPath;
            if (Application.isBatchMode || (EditorPrefs.GetInt(key, 0) == BuildVersion && File.Exists(FightPath))) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;   // Try again after the next compile, not mid-play.
                if (Clip("Idle", CharacterImport.ModelPath) == null) return;   // Models not imported yet: the import builds them.
                Build();
                EditorPrefs.SetInt(key, BuildVersion);
            };
        }

        public static void RequestBuild()
        {
            if (queued) return;
            queued = true;
            EditorApplication.delayCall += () => { queued = false; Build(); };
        }

        [MenuItem("Bloom Beyond/Rebuild Character Animators", priority = 60)]
        public static void Build()
        {
            if (Clip("Idle", CharacterImport.ModelPath) == null)
            {
                Debug.LogWarning("[Characters] XBot.fbx isn't imported yet; skipping the animator build.");
                return;
            }
            BuildToon();
            BuildHero(HeroPath, Clip("Idle", CharacterImport.ModelPath));
            BuildHero(FightPath, Still(Clip("Idle", CharacterImport.ModelPath), "IdleStill"));   // Side-view fights: stand perfectly still (no breathing sway).
            BuildSensei();
            BuildFolk();
            BuildFighter();
            AssetDatabase.SaveAssets();
            Debug.Log("[Characters] Built HeroAnimator, HeroFightAnimator, SenseiAnimator, FolkAnimator, FighterAnimator and the toon material.");
        }

        // ------------------------------------------------------------------ Hero

        private static void BuildHero(string path, AnimationClip idle)
        {
            AnimatorController ac = Fresh(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ac.AddParameter("VSpeed", AnimatorControllerParameterType.Float);
            foreach (string t in new[] { "Jump", "Cartwheel", "Hit", "HardLand" }) ac.AddParameter(t, AnimatorControllerParameterType.Trigger);
            ac.parameters = ac.parameters.Select(p => { if (p.name == "Grounded") p.defaultBool = true; return p; }).ToArray();
            AnimatorStateMachine sm = ac.layers[0].stateMachine;

            // Locomotion: the clips are sped up to match the hero's real speeds (walk ~2, run 6.5 m/s) so feet don't slide.
            var tree = new BlendTree { name = "Locomotion", blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ac);
            tree.AddChild(idle, 0f);
            tree.AddChild(ClipOf("Walk"), 2f);
            tree.AddChild(ClipOf("Run"), 6.5f);
            var kids = tree.children;
            kids[1].timeScale = 1.3f;
            kids[2].timeScale = 1.75f;
            tree.children = kids;
            AnimatorState loco = sm.AddState("Locomotion", new Vector3(300, 0));
            loco.motion = tree;
            sm.defaultState = loco;

            AnimatorState jump = State(sm, "JumpUp", ClipOf("JumpUp"), 1.2f, new Vector3(300, 120));
            AnimatorState fall = State(sm, "Fall", ClipOf("Fall"), 1f, new Vector3(550, 120));
            AnimatorState land = State(sm, "Land", ClipOf("Land"), 1.4f, new Vector3(550, 0));
            AnimatorState wheel = State(sm, "Cartwheel", ClipOf("Cartwheel"), 2.1f, new Vector3(50, 120));
            AnimatorState hit = State(sm, "Hit", ClipOf("Hit"), 1.3f, new Vector3(50, -120));
            AnimatorState roll = State(sm, "DiveRoll", ClipOf("DiveRoll"), 1.5f, new Vector3(300, -120));

            Any(sm, jump, "Jump", 0.06f, true);
            Any(sm, wheel, "Cartwheel", 0.06f, false);
            Any(sm, hit, "Hit", 0.05f, false);
            Any(sm, roll, "HardLand", 0.05f, false);

            Exit(jump, fall, 0.9f, 0.15f);
            var jl = jump.AddTransition(land); jl.hasExitTime = false; jl.duration = 0.05f;
            jl.AddCondition(AnimatorConditionMode.If, 0f, "Grounded"); jl.AddCondition(AnimatorConditionMode.Less, 0.5f, "VSpeed");
            var lf = loco.AddTransition(fall); lf.hasExitTime = false; lf.duration = 0.2f;
            lf.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded"); lf.AddCondition(AnimatorConditionMode.Less, -3f, "VSpeed");
            var fl = fall.AddTransition(land); fl.hasExitTime = false; fl.duration = 0.05f;
            fl.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            // Land: if you're already running, blend out early; standing still, let it settle.
            var lm = land.AddTransition(loco); lm.hasExitTime = true; lm.exitTime = 0.3f; lm.duration = 0.15f;
            lm.AddCondition(AnimatorConditionMode.Greater, 1f, "Speed");
            Exit(land, loco, 0.85f, 0.2f);
            var wf = wheel.AddTransition(fall); wf.hasExitTime = true; wf.exitTime = 0.92f; wf.duration = 0.12f;
            wf.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            Exit(wheel, loco, 0.92f, 0.12f);
            Exit(hit, loco, 0.8f, 0.15f);
            Exit(roll, loco, 0.88f, 0.15f);

            if (path == FightPath)
            {
                // Fight moves. No transitions: HeroAvatar cross-fades in on the button press, holds the last frame
                // (the strike) for the move's hold time, then cross-fades back. Timed to reach the strike fast.
                (string state, string clip, float seconds)[] moves =
                {
                    ("Jab", "Jab", 0.07f), ("Cross", "Cross", 0.07f), ("Heavy", "Cross", 0.09f), ("RoundKick", "RoundKick", 0.14f),
                    ("KiPush", "KiPush", 0.08f), ("UppercutRise", "UppercutRise", 0.1f), ("SmashRise", "SmashRise", 0.14f),
                    ("SmashDive", "SmashDive", 0.12f), ("CometPunch", "CometPunch", 0.07f), ("AirKick", "AirKick", 0.09f),
                };
                for (int i = 0; i < moves.Length; i++) Timed(sm, moves[i].state, moves[i].clip, moves[i].seconds, new Vector3(850, -300 + i * 60));
                if (ClipOf("CrouchIdle") != null) State(sm, "Crouch", ClipOf("CrouchIdle"), 1f, new Vector3(1100, -300));
                if (ClipOf("PowerUp") != null) State(sm, "PowerUp", ClipOf("PowerUp"), 1.3f, new Vector3(1100, -240));
            }
            EditorUtility.SetDirty(ac);
        }

        // ------------------------------------------------------------------ Enemy fighters

        /// <summary>
        /// Story-fight people and rivals (raiders, knights, crows, toad bandits, Brakka, Zephyra, Kestrel, Corvus):
        /// an unarmed and an armed stance, each swing in three phases (wind-up / swing / recover) for blades and for
        /// heavy weapons, aim and throw, shield block, charge, slam, spin, cast, stun, flinch, KO and a taunt.
        /// No transitions: FolkToon cross-fades by name from the enemy AI's state, and each held state keeps its
        /// last frame (a wind-up holds the weapon cocked until the swing).
        /// </summary>
        private static void BuildFighter()
        {
            AnimatorController ac = Fresh(FighterPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            // A calm breathing idle: the boxer's bouncing footwork read as enemies fidgeting around.
            AnimatorState loco = Loco(ac, sm, "Locomotion", Still(Clip("Idle", CharacterImport.ModelPath), "IdleStill"), new Vector3(300, 0));
            sm.defaultState = loco;
            Loco(ac, sm, "LocoArmed", Still(Clip("Idle", CharacterImport.ModelPath), "IdleStill"), new Vector3(300, 80));   // Fighters stand perfectly still when not moving.
            (string state, string clip, float seconds)[] timed =
            {
                ("SwordSwing", "SwordSwing", 0.12f), ("HeavySwing", "HeavySwing", 0.16f), ("ThrowRelease", "ThrowRelease", 0.3f),
            };
            for (int i = 0; i < timed.Length; i++) Timed(sm, timed[i].state, timed[i].clip, timed[i].seconds, new Vector3(600, -300 + i * 60));
            (string state, string clip, float speed)[] plain =
            {
                ("SwordWindup", "SwordWindup", 1f), ("SwordRecover", "SwordRecover", 1.2f), ("HeavyWindup", "HeavyWindup", 1f),
                ("HeavyRecover", "HeavyRecover", 1.2f), ("ThrowAim", "ThrowAim", 1.2f), ("Block", "SwordBlock", 1.5f),
                ("Charge", "Run", 1.3f), ("Dizzy", "Dizzy", 1f), ("Hit", "Hit", 1.3f), ("Dying", "Dying", 1.2f),
                ("Cast", "Cast", 1f), ("Slam", "Slam", 1.3f), ("Spin", "Spin", 1.4f), ("Taunt", "Taunt", 1f),
                ("Talk", "Talk", 1f), ("Fall", "Fall", 1f),
            };
            for (int i = 0; i < plain.Length; i++)
                if (ClipOf(plain[i].clip) != null) State(sm, plain[i].state, ClipOf(plain[i].clip), plain[i].speed, new Vector3(850, -300 + i * 50));
            // Celebrations (never the mocking Taunt): a power-up flex for a cheer, and the little dance routine.
            State(sm, "Cheer", ClipOf("PowerUp") ?? ClipOf("Wave"), 1.15f, new Vector3(1100, -80));
            Dance(sm, new Vector3(1100, 0));
            EditorUtility.SetDirty(ac);
        }

        /// <summary>
        /// "Dance": a short looping routine instead of one clip on repeat. A wave to one side, a power-up flex, then a
        /// wave to the other side, and round again, at natural speed. Enter it by name ("Dance").
        /// </summary>
        private static void Dance(AnimatorStateMachine sm, Vector3 pos)
        {
            AnimationClip flex = ClipOf("PowerUp") ?? ClipOf("Wave");
            AnimatorState a = State(sm, "Dance", ClipOf("Wave"), 1.05f, pos);
            a.mirror = true;
            AnimatorState b = State(sm, "Dance Flex", flex, 1.25f, pos + new Vector3(0, 60));
            AnimatorState c = State(sm, "Dance Wave", ClipOf("Wave"), 1.05f, pos + new Vector3(0, 120));
            Exit(a, b, 0.88f, 0.22f);
            Exit(b, c, 0.85f, 0.22f);
            Exit(c, a, 0.88f, 0.22f);
        }

        private static AnimatorState Loco(AnimatorController ac, AnimatorStateMachine sm, string name, AnimationClip idle, Vector3 pos)
        {
            var tree = new BlendTree { name = name, blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ac);
            tree.AddChild(idle, 0f);
            tree.AddChild(ClipOf("Walk"), 2f);
            tree.AddChild(ClipOf("Run"), 6f);
            var kids = tree.children;
            kids[1].timeScale = 1.3f;
            kids[2].timeScale = 1.6f;
            tree.children = kids;
            AnimatorState s = sm.AddState(name, pos);
            s.motion = tree;
            return s;
        }

        // ------------------------------------------------------------------ Sensei

        private static void BuildSensei()
        {
            AnimatorController ac = Fresh(SenseiPath);
            ac.AddParameter("Talking", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            AnimatorState stance = State(sm, "Stance", ClipOf("FightIdle"), 1f, new Vector3(300, 0));
            sm.defaultState = stance;
            AnimatorState talk = State(sm, "Talk", ClipOf("Talk"), 1f, new Vector3(300, 120));
            var st = stance.AddTransition(talk); st.hasExitTime = false; st.duration = 0.25f; st.AddCondition(AnimatorConditionMode.If, 0f, "Talking");
            var ts = talk.AddTransition(stance); ts.hasExitTime = false; ts.duration = 0.25f; ts.AddCondition(AnimatorConditionMode.IfNot, 0f, "Talking");

            // One state per move he demonstrates; his script cross-fades into them and they return to the stance.
            (string state, string clip, float speed)[] moves =
            {
                ("Smash", "FlyingKneeCombo", 1f), ("Uppercut", "Uppercut", 1f), ("Kick", "FlyingKick", 1f),
                ("Punches", "PunchCombo", 1.6f), ("Flip", "FlipKick", 1.5f), ("Wave", "Wave", 1f),
            };
            for (int i = 0; i < moves.Length; i++)
            {
                AnimatorState s = State(sm, moves[i].state, ClipOf(moves[i].clip), moves[i].speed, new Vector3(600, -180 + i * 70));
                if (moves[i].state != "Punches") Exit(s, stance, 0.94f, 0.2f);
            }
            EditorUtility.SetDirty(ac);
        }

        // ------------------------------------------------------------------ Villagers

        /// <summary>Planet villagers: an unhurried walk, talking, waving (also pointing and bowing), a power-up cheer,
        /// a looping dance routine for spectators and a flinch. FolkToon cross-fades into them by name.</summary>
        private static void BuildFolk()
        {
            AnimatorController ac = Fresh(FolkPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            var tree = new BlendTree { name = "Locomotion", blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ac);
            tree.AddChild(Clip("Idle", CharacterImport.ModelPath), 0f);
            tree.AddChild(ClipOf("Walk"), 1f);
            tree.AddChild(ClipOf("Run"), 3.5f);
            var kids = tree.children;
            kids[1].timeScale = 0.8f;
            kids[2].timeScale = 1.1f;
            tree.children = kids;
            AnimatorState loco = sm.AddState("Locomotion", new Vector3(300, 0));
            loco.motion = tree;
            sm.defaultState = loco;
            State(sm, "Talk", ClipOf("Talk"), 1f, new Vector3(300, 120));
            Exit(State(sm, "Wave", ClipOf("Wave"), 1.15f, new Vector3(550, 0)), loco, 0.94f, 0.25f);
            Exit(State(sm, "Cheer", ClipOf("PowerUp") ?? ClipOf("Wave"), 1.15f, new Vector3(550, -80)), loco, 0.92f, 0.25f);
            Dance(sm, new Vector3(800, 0));
            Exit(State(sm, "Hit", ClipOf("Hit"), 1.3f, new Vector3(50, 0)), loco, 0.8f, 0.15f);
            EditorUtility.SetDirty(ac);
        }

        // ------------------------------------------------------------------ Toon material

        private static void BuildToon()
        {
            Shader shader = Shader.Find(ToonShader);
            if (shader == null) { Debug.LogWarning("[Characters] Toon shader not found."); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ToonPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "Toon" };
                AssetDatabase.CreateAsset(mat, ToonPath);
            }
            else mat.shader = shader;
            EditorUtility.SetDirty(mat);
        }

        // ------------------------------------------------------------------ Helpers

        private static AnimatorController Fresh(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        /// <summary>The clip called 'name': from Name.fbx, or cut out of another file (CharacterImport's Cuts).</summary>
        private static AnimationClip ClipOf(string name)
        {
            string fbx = CharacterImport.ClipFolder + "/" + name + ".fbx";
            if (File.Exists(fbx)) return Clip(name, fbx);
            foreach (string f in Directory.GetFiles(CharacterImport.ClipFolder, "*.fbx"))
            {
                AnimationClip c = AssetDatabase.LoadAllAssetsAtPath(f.Replace('\\', '/')).OfType<AnimationClip>().FirstOrDefault(x => x.name == name);
                if (c != null) return c;
            }
            Debug.LogWarning($"[Characters] Missing clip {name}.");
            return null;
        }

        /// <summary>
        /// A frozen pose: the first frame of a clip held forever (saved next to the animators). Used for idles that
        /// should stand dead still: the Mixamo idles all breathe and shift their weight.
        /// </summary>
        private static AnimationClip Still(AnimationClip src, string name)
        {
            if (src == null) return null;
            string path = Out + "/" + name + ".anim";
            var clip = new AnimationClip { name = name, frameRate = 30f };
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(src))
            {
                AnimationCurve c = AnimationUtility.GetEditorCurve(src, b);
                if (c == null || c.length == 0) continue;
                float v = c.Evaluate(0f);
                AnimationUtility.SetEditorCurve(clip, b, new AnimationCurve(new Keyframe(0f, v), new Keyframe(1f, v)));
            }
            AnimationClipSettings s = AnimationUtility.GetAnimationClipSettings(clip);
            s.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, s);
            AnimationClip old = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (old != null) { EditorUtility.CopySerialized(clip, old); EditorUtility.SetDirty(old); return old; }
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static AnimationClip Clip(string name, string fbx)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(x => !x.name.StartsWith("__preview__")).ToList();
            AnimationClip c = all.FirstOrDefault(x => x.name == name) ?? all.FirstOrDefault();
            if (c == null) Debug.LogWarning($"[Characters] Missing clip {name} ({fbx}).");
            return c;
        }

        /// <summary>A state whose clip plays in 'seconds' (fight moves must hit their peak fast), holding its last frame after.</summary>
        private static AnimatorState Timed(AnimatorStateMachine sm, string name, string clip, float seconds, Vector3 pos)
        {
            AnimationClip c = ClipOf(clip);
            if (c == null)
            {
                // No state at all: the game falls back to the pose overlay instead of freezing on an empty state.
                Debug.LogWarning($"[Characters] Clip '{clip}' is missing; '{name}' uses the pose overlay. (Reimport Art/Characters/Mixamo.)");
                return null;
            }
            return State(sm, name, c, Mathf.Max(0.2f, c.length / seconds), pos);
        }

        private static AnimatorState State(AnimatorStateMachine sm, string name, Motion motion, float speed, Vector3 pos)
        {
            AnimatorState s = sm.AddState(name, pos);
            s.motion = motion;
            s.speed = speed;
            s.writeDefaultValues = true;
            return s;
        }

        private static void Any(AnimatorStateMachine sm, AnimatorState to, string trigger, float duration, bool toSelf)
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.canTransitionToSelf = toSelf;
            t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        }

        private static void Exit(AnimatorState from, AnimatorState to, float exitTime, float duration)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = true;
            t.exitTime = exitTime;
            t.duration = duration;
        }
    }
}

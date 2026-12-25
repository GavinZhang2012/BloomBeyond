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
        public const string ToonPath = Out + "/Toon.mat";
        private const string ToonShader = "BloomBeyond/Toon";

        private static bool queued;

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
            BuildHero(FightPath, ClipOf("FightIdle"));   // Side-view fights: a fighting stance for the idle.
            BuildSensei();
            BuildFolk();
            AssetDatabase.SaveAssets();
            Debug.Log("[Characters] Built HeroAnimator, HeroFightAnimator, SenseiAnimator, FolkAnimator and the toon material.");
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
            EditorUtility.SetDirty(ac);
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

        /// <summary>Planet villagers: an unhurried walk, talking, waving (also cheering and bowing), a happy
        /// mirrored wave loop for spectators (Dance) and a flinch. FolkToon cross-fades into them by name.</summary>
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
            AnimatorState dance = State(sm, "Dance", ClipOf("Wave"), 1.5f, new Vector3(550, 120));
            dance.mirror = true;
            Exit(dance, dance, 0.9f, 0.2f);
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

        private static AnimationClip ClipOf(string name) => Clip(name, CharacterImport.ClipFolder + "/" + name + ".fbx");

        private static AnimationClip Clip(string name, string fbx)
        {
            AnimationClip c = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
                .FirstOrDefault(x => !x.name.StartsWith("__preview__"));
            if (c == null) Debug.LogWarning($"[Characters] Missing clip {name} ({fbx}).");
            return c;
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

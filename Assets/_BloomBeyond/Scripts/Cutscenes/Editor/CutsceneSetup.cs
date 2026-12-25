using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Unity.Cinemachine;

namespace BloomBeyond.Cutscenes.EditorTools
{
    /// <summary>
    /// GameObject > Bloom Beyond > Cutscene (Boss Finisher / Corvus Rescue): adds a ready-to-edit cutscene to the open scene.
    ///
    ///   Cutscene: <name>          PlayableDirector + SignalReceiver + CutsceneDirector + CinemachineImpulseSource
    ///     Cutscene Camera          Camera + CinemachineBrain (switched off until the cutscene plays)
    ///     CM Low Angle / CM Close-Up / CM Wide    the three shots (each with an impulse listener for shake)
    ///   Assets/_BloomBeyond/Cutscenes/Timelines/<name>.playable    tracks laid out like the blueprint:
    ///     Cameras (Cinemachine)    the cuts, bound to the brain
    ///     Juice (Signals)          ImpactFrame / HitStop / Shake / Flash / SlowMo at the beats, bound to the director
    ///     Hero, Foe (Animation)    empty: bind your characters and drop Mixamo clips on them
    ///   Assets/_BloomBeyond/Cutscenes/Signals/BB_*.signal         shared juice signals (reused by every cutscene)
    /// </summary>
    internal static class CutsceneSetup
    {
        private const string Root = "Assets/_BloomBeyond/Cutscenes";

        private enum Kind { BossFinisher, CorvusRescue }

        [MenuItem("GameObject/Bloom Beyond/Cutscene (Boss Finisher)", false, 10)]
        private static void MenuFinisher() => Create(Kind.BossFinisher);

        [MenuItem("GameObject/Bloom Beyond/Cutscene (Corvus Rescue)", false, 11)]
        private static void MenuRescue() => Create(Kind.CorvusRescue);

        private struct Signals { public SignalAsset Impact, HitStop, Shake, Cyan, Pink, SlowMo; }

        public static GameObject CreateForTest(bool rescue) => Create(rescue ? Kind.CorvusRescue : Kind.BossFinisher);

        private static GameObject Create(Kind kind)
        {
            string label = kind == Kind.BossFinisher ? "Boss Finisher" : "Corvus Rescue";
            Vector3 focus = FocusPoint();

            // --- The director object.
            var root = new GameObject("Cutscene: " + label);
            Undo.RegisterCreatedObjectUndo(root, "Create cutscene");
            root.transform.position = focus;
            var pd = root.AddComponent<PlayableDirector>();
            pd.playOnAwake = false;
            var receiver = root.AddComponent<SignalReceiver>();
            var impulse = root.AddComponent<CinemachineImpulseSource>();
            var cd = root.AddComponent<CutsceneDirector>();

            // --- Camera rig: a brain camera (off until played) and three shots around the focus point.
            var camGo = new GameObject("Cutscene Camera");
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            Camera main = Camera.main;
            cam.orthographic = false;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = main != null ? Mathf.Max(200f, main.farClipPlane) : 300f;
            cam.depth = main != null ? main.depth + 1 : 1;
            cam.clearFlags = main != null ? main.clearFlags : CameraClearFlags.Skybox;
            cam.backgroundColor = main != null ? main.backgroundColor : Color.black;
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);   // Hard anime cuts.
            camGo.SetActive(false);

            CinemachineCamera low = Shot(root.transform, "CM Low Angle", focus + new Vector3(-2.6f, 0.35f, -4.2f), focus + Vector3.up * 1.6f, 38f);
            CinemachineCamera close = Shot(root.transform, "CM Close-Up", focus + new Vector3(1.3f, 1.45f, -2.2f), focus + Vector3.up * 1.2f, 30f);
            CinemachineCamera wide = Shot(root.transform, "CM Wide", focus + new Vector3(0f, 3f, -13f), focus + Vector3.up * 1.2f, 45f);

            // --- Shared juice signals, wired to the director's methods.
            Signals s = EnsureSignals();
            React(receiver, s.Impact, cd.ImpactFrame, 3);
            React(receiver, s.HitStop, cd.HitStop, 0.12f);
            React(receiver, s.Shake, cd.Shake, 0.7f);
            React(receiver, s.SlowMo, cd.SlowMo, 1.2f);
            React(receiver, s.Cyan, cd.FlashCyan);
            React(receiver, s.Pink, cd.FlashPink);

            // --- The Timeline, laid out like the blueprint.
            Directory.CreateDirectory(Root + "/Timelines");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{Root}/Timelines/{EditorSceneManager.GetActiveScene().name}_{label.Replace(" ", "")}.playable");
            var tl = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(tl, path);
            var camTrack = tl.CreateTrack<CinemachineTrack>(null, "Cameras");
            var juice = tl.CreateTrack<SignalTrack>(null, "Juice");
            tl.CreateTrack<AnimationTrack>(null, "Hero");
            tl.CreateTrack<AnimationTrack>(null, kind == Kind.BossFinisher ? "Boss" : "Corvus");
            pd.playableAsset = tl;
            pd.SetGenericBinding(camTrack, brain);
            pd.SetGenericBinding(juice, root);

            if (kind == Kind.BossFinisher)
            {
                // Wind-up (low angle) > IMPACT (snap close-up) > knockback in slow-mo (wide) > victory pose (low angle).
                Cut(pd, camTrack, low, 0.0, 0.6, "Wind-up");
                Cut(pd, camTrack, close, 0.6, 0.35, "Impact");
                Cut(pd, camTrack, wide, 0.95, 0.85, "Knockback");
                Cut(pd, camTrack, low, 1.8, 1.4, "Victory pose");
                Beat(juice, 0.6, s.Impact, s.HitStop, s.Shake, s.Cyan);
                Beat(juice, 0.95, s.SlowMo);
            }
            else
            {
                // Danger in slow-mo (wide push) > FLASH + cut > Corvus lands and blocks (low angle) > two-shot, then onEnd (dialogue).
                Cut(pd, camTrack, wide, 0.0, 1.2, "Danger (slow-mo)");
                Cut(pd, camTrack, low, 1.2, 1.3, "Corvus lands");
                Cut(pd, camTrack, close, 2.5, 1.0, "Block / two-shot");
                Beat(juice, 0.0, s.SlowMo);
                Beat(juice, 1.2, s.Pink, s.Impact, s.Shake);
            }

            var so = new SerializedObject(cd);
            so.FindProperty("timeline").objectReferenceValue = tl;
            so.FindProperty("cutsceneCamera").objectReferenceValue = cam;
            so.FindProperty("impulse").objectReferenceValue = impulse;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(tl);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log($"[Cutscenes] Added '{root.name}' with timeline {path}. Window > Sequencing > Timeline to edit it.");
            return root;
        }

        private static Vector3 FocusPoint()
        {
            var player = Object.FindAnyObjectByType<BloomBeyond.Combat.PlayerController2D>();
            if (player != null) return player.transform.position;
            if (SceneView.lastActiveSceneView != null) return SceneView.lastActiveSceneView.pivot;
            return Vector3.zero;
        }

        private static CinemachineCamera Shot(Transform parent, string name, Vector3 pos, Vector3 lookAt, float fov)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(lookAt - pos);
            var c = go.AddComponent<CinemachineCamera>();
            c.Lens.FieldOfView = fov;
            go.AddComponent<CinemachineImpulseListener>();
            return c;
        }

        private static void Cut(PlayableDirector pd, CinemachineTrack track, CinemachineCamera cam, double start, double length, string name)
        {
            TimelineClip clip = track.CreateClip<CinemachineShot>();
            clip.start = start;
            clip.duration = length;
            clip.displayName = name;
            var shot = (CinemachineShot)clip.asset;
            shot.VirtualCamera.exposedName = GUID.Generate().ToString();
            pd.SetReferenceValue(shot.VirtualCamera.exposedName, cam);
        }

        private static void Beat(SignalTrack track, double time, params SignalAsset[] signals)
        {
            foreach (SignalAsset a in signals)
            {
                var e = track.CreateMarker<SignalEmitter>(time);
                e.asset = a;
                e.retroactive = false;
                e.emitOnce = false;
            }
        }

        private static Signals EnsureSignals()
        {
            Directory.CreateDirectory(Root + "/Signals");
            return new Signals
            {
                Impact = Signal("BB_ImpactFrame"), HitStop = Signal("BB_HitStop"), Shake = Signal("BB_Shake"),
                Cyan = Signal("BB_FlashCyan"), Pink = Signal("BB_FlashPink"), SlowMo = Signal("BB_SlowMo"),
            };
        }

        private static SignalAsset Signal(string name)
        {
            string p = $"{Root}/Signals/{name}.signal";
            var a = AssetDatabase.LoadAssetAtPath<SignalAsset>(p);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<SignalAsset>();
            AssetDatabase.CreateAsset(a, p);
            return a;
        }

        private static void React(SignalReceiver r, SignalAsset a, UnityAction<float> m, float v) { var e = new UnityEvent(); UnityEventTools.AddFloatPersistentListener(e, m, v); r.AddReaction(a, e); }
        private static void React(SignalReceiver r, SignalAsset a, UnityAction<int> m, int v) { var e = new UnityEvent(); UnityEventTools.AddIntPersistentListener(e, m, v); r.AddReaction(a, e); }
        private static void React(SignalReceiver r, SignalAsset a, UnityAction m) { var e = new UnityEvent(); UnityEventTools.AddVoidPersistentListener(e, m); r.AddReaction(a, e); }
    }
}

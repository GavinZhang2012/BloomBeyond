using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using BloomBeyond.Core;

namespace BloomBeyond.Cutscenes
{
    /// <summary>
    /// Builds and plays the story's One Piece-style cutscenes at runtime, in any scene, from a shot blueprint:
    ///
    ///   1. A rig: a perspective camera with a CinemachineBrain, a CutsceneDirector (input, letterbox, juice),
    ///      and one CinemachineCamera per shot. Shots follow invisible anchors that track the actors, so a boss
    ///      flying off in the knockback stays in frame, and nothing breaks if an actor disappears mid-shot.
    ///   2. A Timeline made on the fly: a Cinemachine track (the cuts, and push-ins where shots overlap),
    ///      an Animation track (a Mixamo pose on the hero, from the CinematicLibrary), and a Signal track
    ///      (impact frame, hit-stop, shake, light flash, speed lines, slow-mo, sound, all on the beat).
    ///   3. When it ends, everything is restored (CutsceneDirector) and the rig and Timeline are destroyed.
    ///
    /// Every camera stays on the viewer's side of the action (negative Z), the same side as the gameplay camera,
    /// so left and right never flip between a cutscene and play (the 180-degree rule).
    /// Gameplay asks for one through BloomBeyond.Core.Cinematics.
    /// </summary>
    public static class CinematicFactory
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => Cinematics.Starter = Begin;

        // ------------------------------------------------------------------ one cutscene being built

        private sealed class Build
        {
            public GameObject Root;
            public TimelineAsset Timeline;
            public PlayableDirector Director;
            public CutsceneDirector Cutscene;
            public SignalReceiver Receiver;
            public CinemachineTrack Cameras;
            public SignalTrack Juice;
            public readonly List<UnityEngine.Object> Owned = new List<UnityEngine.Object>();
            public TimelineClip LastShot;
            public double Length;
            public Renderer[] Scenery;   // For keeping walls, pillars and bosses out of the way of a shot.
        }

        /// <summary>An actor in the shot: an anchor at their feet that follows them, plus aim points.</summary>
        private struct Actor
        {
            public Transform Feet, Aim, Head, Root;
            public float Height;
            public float Scale => Height / 1.8f;   // Shot distances are tuned for a 1.8 m character.
        }

        private static bool Begin(CinematicRequest req, Action done)
        {
            if (CutsceneDirector.Current != null) CutsceneDirector.Current.Skip();   // The newest beat wins.

            var b = new Build();
            b.Root = new GameObject("Cinematic: " + req.Kind);
            b.Root.transform.position = req.Hero.position;
            b.Root.SetActive(false);   // Set everything up before any Awake/OnEnable runs.

            Actor hero = MakeActor(b, "Hero", req.Hero, req.Hero);
            Actor foe = req.Target != null ? MakeActor(b, "Target", req.Target, req.Target) : hero;
            int side = req.Target != null && req.Target.position.x < req.Hero.position.x ? -1 : 1;   // Where the foe is, seen from the hero.

            // Camera + brain (off until the cutscene starts).
            var camGo = new GameObject("Cinematic Camera");
            camGo.transform.SetParent(b.Root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 250f;
            Camera main = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = main != null ? main.backgroundColor : Color.black;
            cam.GetUniversalAdditionalCameraData();
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            brain.IgnoreTimeScale = false;

            var impulse = b.Root.AddComponent<CinemachineImpulseSource>();
            b.Director = b.Root.AddComponent<PlayableDirector>();
            b.Receiver = b.Root.AddComponent<SignalReceiver>();
            b.Cutscene = b.Root.AddComponent<CutsceneDirector>();
            bool lockInput = req.Kind == CinematicKind.ChampionDown;   // Others run where the scene already locks input.
            b.Cutscene.Configure(cam, impulse, lockInput, true, foe.Aim);

            b.Timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            b.Timeline.name = "Cinematic " + req.Kind + " (runtime)";
            b.Owned.Add(b.Timeline);
            b.Cameras = b.Timeline.CreateTrack<CinemachineTrack>(null, "Cameras");
            b.Juice = b.Timeline.CreateTrack<SignalTrack>(null, "Juice");
            b.Director.playOnAwake = false;
            b.Director.playableAsset = b.Timeline;
            b.Director.SetGenericBinding(b.Cameras, brain);
            b.Director.SetGenericBinding(b.Juice, b.Receiver);

            b.Scenery = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            Compose(b, req.Kind, hero, foe, side, req.Hero);

            b.Timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            b.Timeline.fixedDuration = b.Length;

            b.Root.SetActive(true);
            CutsceneDirector cd = b.Cutscene;
            cd.onEnd.AddListener(() =>
            {
                done?.Invoke();
                foreach (UnityEngine.Object o in b.Owned) if (o != null) UnityEngine.Object.Destroy(o);
                if (b.Root != null) UnityEngine.Object.Destroy(b.Root);
            });
            cd.Play(b.Timeline);
            return cd.Playing;
        }

        // ------------------------------------------------------------------ the blueprints

        private static void Compose(Build b, CinematicKind kind, Actor h, Actor t, int s, Transform heroRoot)
        {
            float hs = h.Scale, ts = t.Scale;
            CinematicLibrary lib = CinematicLibrary.Get();
            switch (kind)
            {
                case CinematicKind.BossIntro:
                {
                    Actor mid = MakeMidActor(b, h, t);
                    Shot(b, 0.0, 1.05, "Establishing", mid.Feet, new Vector3(0f, 2.2f, -15f), mid.Aim, 36f);
                    Shot(b, 1.05, 2.05, "Boss Low", t.Feet, new Vector3(-s * 1.5f * ts, 0.25f, -4.4f * ts), t.Head, 42f, 9f * s);
                    Shot(b, 1.55, 2.7, "Boss Close", t.Feet, new Vector3(-s * 0.9f * ts, 0.65f * ts, -2.7f * ts), t.Head, 36f, 12f * s);   // Overlap = push-in.
                    Pose(b, heroRoot, lib != null ? lib.squareUp : null, 0.1, 1.0);
                    Beat(b, 1.05, d => { d.FlashPink(); d.Shake(0.5f); d.SpeedLines(0.55f); Sfx.Play(SfxType.Roar, 0.6f, 0.85f); });
                    break;
                }
                case CinematicKind.BossFinisher:
                    Shot(b, 0.0, 0.22, "Impact", t.Feet, new Vector3(-s * 1.8f * ts, 0.7f * ts, -2.4f * ts), t.Aim, 34f, -8f * s);
                    Shot(b, 0.22, 0.85, "Knockback", t.Feet, new Vector3(-s * 2f, 1.3f, -10.5f), t.Aim, 34f, 0f, 0.35f);
                    Shot(b, 0.85, 1.8, "Hero Low", h.Feet, new Vector3(s * 1.3f * hs, 0.15f, -2.6f * hs), h.Head, 40f, -10f * s);
                    Pose(b, heroRoot, lib != null ? lib.victoryPose : null, 0.85, 1.8);
                    Beat(b, 0.0, d => { d.ImpactFrame(3); d.HitStop(0.12f); d.Shake(1f); d.FlashCyan(); d.SpeedLines(0.35f); Sfx.Play(SfxType.Explosion, 0.75f); });
                    Beat(b, 0.22, d => d.SlowMo(1.3f));
                    Beat(b, 0.85, d => { d.FlashPink(); d.SpeedLines(0.45f); });
                    break;

                case CinematicKind.RivalIntro:
                    Shot(b, 0.0, 0.8, "Over Hero", h.Feet, new Vector3(-s * 1.0f * hs, 1.55f * hs, -1.5f * hs), t.Head, 38f, 0f, 0f, t.Height);
                    Shot(b, 0.8, 1.5, "Over Rival", t.Feet, new Vector3(s * 1.0f * ts, 1.55f * ts, -1.5f * ts), h.Head, 38f, 0f, 0f, h.Height);
                    Shot(b, 1.5, 2.4, "Rival Close", t.Feet, new Vector3(-s * 0.8f * ts, 0.9f * ts, -2.3f * ts), t.Head, 36f, 10f * s);
                    Pose(b, heroRoot, lib != null ? lib.squareUp : null, 0.0, 1.5);
                    Beat(b, 1.5, d => { d.FlashPink(); d.SpeedLines(0.5f); d.Shake(0.4f); Sfx.Play(SfxType.Dash, 0.5f, 0.8f); });
                    break;

                case CinematicKind.RivalDefeat:
                    Shot(b, 0.0, 0.22, "Impact", t.Feet, new Vector3(-s * 1.8f * ts, 0.7f * ts, -2.4f * ts), t.Aim, 34f, -8f * s);
                    Shot(b, 0.22, 0.85, "Knockback", t.Feet, new Vector3(-s * 2f, 1.3f, -10.5f), t.Aim, 34f, 0f, 0.35f);
                    Shot(b, 0.85, 1.45, "Over Hero", h.Feet, new Vector3(-s * 1.0f * hs, 1.6f * hs, -1.5f * hs), t.Aim, 38f, 0f, 0f, t.Height);
                    Shot(b, 1.45, 2.3, "Hero Close", h.Feet, new Vector3(-s * 1.1f * hs, 0.5f * hs, -2.4f * hs), h.Head, 38f, 9f * s);   // From the side away from the beaten rival (big ones fall right beside you).
                    Pose(b, heroRoot, lib != null ? lib.cockyPose : null, 1.3, 2.3);
                    Beat(b, 0.0, d => { d.ImpactFrame(3); d.HitStop(0.12f); d.Shake(1f); d.FlashCyan(); d.SpeedLines(0.35f); Sfx.Play(SfxType.Explosion, 0.7f); });
                    Beat(b, 0.22, d => d.SlowMo(1.2f));
                    Beat(b, 1.45, d => { d.FlashCyan(); d.SpeedLines(0.4f); });
                    break;

                case CinematicKind.ChampionDown:
                    Shot(b, 0.0, 0.2, "Impact", t.Feet, new Vector3(-s * 1.8f * ts, 0.7f * ts, -2.4f * ts), t.Aim, 34f, -8f * s);
                    Shot(b, 0.2, 1.1, "Wide", t.Feet, new Vector3(-s * 1.5f, 1.4f, -10f), t.Aim, 36f, 0f, 0.35f);
                    Beat(b, 0.0, d => { d.ImpactFrame(2); d.HitStop(0.1f); d.Shake(0.8f); d.FlashCyan(); d.SpeedLines(0.3f); });
                    Beat(b, 0.2, d => d.SlowMo(0.9f));
                    break;

                case CinematicKind.RescueArrival:   // Hero = Corvus, Target = Mudjaw.
                    Shot(b, 0.0, 0.85, "Corvus Low", h.Feet, new Vector3(s * 1.3f * hs, 0.1f, -2.4f * hs), h.Head, 42f, 10f * s);
                    Shot(b, 0.45, 1.3, "Corvus Close", h.Feet, new Vector3(s * 0.8f * hs, 0.55f * hs, -1.7f * hs), h.Head, 36f, 6f * s);
                    Beat(b, 0.0, d => { d.ImpactFrame(2); d.FlashPink(); d.Shake(0.6f); d.SpeedLines(0.5f); d.SlowMo(0.5f); });
                    break;

                case CinematicKind.RescueStandoff:
                    Shot(b, 0.0, 0.6, "Over Corvus", h.Feet, new Vector3(-s * 1.1f * hs, 1.5f * hs, -1.4f * hs), t.Head, 36f, 0f, 0f, t.Height);
                    Shot(b, 0.6, 1.25, "Mudjaw Close", t.Feet, new Vector3(-s * 0.9f * ts, 0.7f * ts, -2.1f * ts), t.Head, 36f, -12f * s);
                    Beat(b, 0.6, d => { d.SpeedLines(0.6f); d.Shake(0.3f); });
                    break;

                case CinematicKind.RescueBlow:
                    Shot(b, 0.0, 0.18, "Impact", t.Feet, new Vector3(-s * 1.6f * ts, 0.6f * ts, -2.2f * ts), t.Aim, 34f, -10f * s);
                    Shot(b, 0.18, 1.4, "Launch", t.Feet, new Vector3(-s * 3f, 2f, -14f), t.Aim, 40f, 0f, 0.6f);
                    Beat(b, 0.0, d => { d.ImpactFrame(3); d.FlashCyan(); d.SpeedLines(0.4f); d.Shake(1f); });
                    Beat(b, 0.18, d => d.SpeedLines(0.5f));
                    break;
            }
        }

        // ------------------------------------------------------------------ building blocks

        /// <summary>One camera shot from 'start' to 'end' (Timeline seconds). Overlapping the previous shot blends into it.</summary>
        private static void Shot(Build b, double start, double end, string name, Transform follow, Vector3 offset, Transform look,
                                 float fov, float dutch = 0f, float followDamping = 0f, float fitHeight = 0f)
        {
            if (fitHeight <= 0f) offset = ClearOffset(b, follow, offset, look);   // (Over-the-shoulder shots WANT a shoulder in the way.)
            if (fitHeight > 0f)
            {
                // Over-the-shoulder on someone far away: zoom the lens so they still fill the frame.
                float dist = Vector3.Distance(follow.position + offset, look.position);
                fov = Mathf.Clamp(2f * Mathf.Atan(fitHeight * 1.5f / (2f * Mathf.Max(0.5f, dist))) * Mathf.Rad2Deg, 14f, fov);
            }
            var go = new GameObject("CM " + name);
            go.transform.SetParent(b.Root.transform, false);
            var vcam = go.AddComponent<CinemachineCamera>();
            LensSettings lens = LensSettings.Default;
            lens.FieldOfView = fov;
            lens.Dutch = dutch;
            lens.NearClipPlane = 0.1f;
            lens.FarClipPlane = 250f;
            vcam.Lens = lens;
            var body = go.AddComponent<CinemachineFollow>();
            TrackerSettings tracker = body.TrackerSettings;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = Vector3.one * followDamping;
            body.TrackerSettings = tracker;
            body.FollowOffset = offset;
            var aim = go.AddComponent<CinemachineRotationComposer>();
            aim.Damping = new Vector2(0.15f, 0.15f);
            go.AddComponent<CinemachineImpulseListener>();
            vcam.Follow = follow;
            vcam.LookAt = look;
            go.transform.position = follow.position + offset;   // Right on the first frame, before any damping.
            go.transform.rotation = Quaternion.LookRotation(look.position - go.transform.position);

            TimelineClip clip = b.Cameras.CreateClip<CinemachineShot>();
            clip.displayName = name;
            clip.start = start;
            clip.duration = end - start;
            var shot = (CinemachineShot)clip.asset;
            var id = new PropertyName(Guid.NewGuid().ToString());
            shot.VirtualCamera = new ExposedReference<CinemachineVirtualCameraBase> { exposedName = id };
            b.Director.SetReferenceValue(id, vcam);
            if (b.LastShot != null && start < b.LastShot.end)
            {
                double overlap = b.LastShot.end - start;   // A push-in: the two shots blend over the overlap.
                clip.blendInDuration = overlap;
                b.LastShot.blendOutDuration = overlap;
            }
            b.LastShot = clip;
            b.Length = Math.Max(b.Length, end);
        }


        /// <summary>
        /// Picks the camera spot with the clearest view of 'look': the blueprint's own, its mirror image (the other
        /// side of the actor, still on the viewer's side of the action), or a step up and back. Anything with a mesh
        /// (pillars, crystals, the boss itself) counts as in the way; the subject's own body and huge flat things
        /// (the ground, water) don't.
        /// </summary>
        private static Vector3 ClearOffset(Build b, Transform follow, Vector3 offset, Transform look)
        {
            Vector3[] options =
            {
                offset,
                new Vector3(-offset.x, offset.y, offset.z),
                new Vector3(offset.x * 0.6f, offset.y + 0.9f, offset.z * 1.35f),
                new Vector3(-offset.x * 0.6f, offset.y + 0.9f, offset.z * 1.35f),
            };
            Transform subject = look.parent != null ? look.parent : look;   // The anchor; its actor is what we're filming.
            Transform subjectRoot = subject.GetComponent<CinematicAnchor>() is CinematicAnchor ca ? ca.A : null;
            Vector3 best = offset;
            int bestHits = int.MaxValue;
            foreach (Vector3 o in options)
            {
                int hits = Occluders(b, follow.position + o, look.position, subjectRoot);
                if (hits < bestHits) { bestHits = hits; best = o; }
                if (hits == 0) break;
            }
            return best;
        }

        private static int Occluders(Build b, Vector3 from, Vector3 to, Transform ignore)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.01f) return 0;
            var ray = new Ray(from, d / len);
            int hits = 0;
            foreach (Renderer r in b.Scenery)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (ignore != null && r.transform.IsChildOf(ignore)) continue;
                if (r.transform.IsChildOf(b.Root.transform)) continue;
                Bounds bb = r.bounds;
                if (bb.size.x > 40f || bb.size.z > 40f) continue;   // Ground, water, sky planes.
                if (bb.size.sqrMagnitude < 0.04f) continue;          // Specks.
                bb.Expand(-0.1f);                                    // Just grazing an edge is fine.
                if (bb.Contains(from)) { hits += 2; continue; }      // The camera would be inside it.
                if (bb.IntersectRay(ray, out float at) && at < len - 0.4f) hits++;
            }
            return hits;
        }

        /// <summary>A juice beat at time 't' (Signal track → SignalReceiver → CutsceneDirector).</summary>
        private static void Beat(Build b, double t, Action<CutsceneDirector> action)
        {
            var signal = ScriptableObject.CreateInstance<SignalAsset>();
            signal.name = "Beat " + t.ToString("0.00");
            b.Owned.Add(signal);
            var reaction = new UnityEvent();
            CutsceneDirector d = b.Cutscene;
            reaction.AddListener(() => { if (d != null) action(d); });
            b.Receiver.AddReaction(signal, reaction);
            var emitter = b.Juice.CreateMarker<SignalEmitter>(Math.Max(0.0, t));
            emitter.asset = signal;
            emitter.retroactive = true;   // Even a beat at 0, or one skipped past in a big frame, still fires.
            emitter.emitOnce = true;
        }

        /// <summary>A Mixamo pose on the hero's humanoid Animator (Timeline animation track, in place, eased in and out).</summary>
        private static void Pose(Build b, Transform heroRoot, AnimationClip clip, double start, double end)
        {
            if (clip == null || heroRoot == null) return;
            Animator anim = null;
            foreach (Animator a in heroRoot.GetComponentsInChildren<Animator>())
                if (a.isActiveAndEnabled && a.isHuman) { anim = a; break; }
            if (anim == null) return;
            var track = b.Timeline.CreateTrack<AnimationTrack>(null, "Hero Pose");
            track.trackOffset = TrackOffset.ApplySceneOffsets;   // Wherever the hero is standing; never snaps to the origin.
            TimelineClip c = track.CreateClip(clip);
            c.start = start;
            c.duration = Math.Min(end - start, clip.length > 0.05f ? clip.length : end - start);
            c.easeInDuration = Math.Min(0.2, c.duration / 3);
            c.easeOutDuration = Math.Min(0.25, c.duration / 3);
            var asset = (AnimationPlayableAsset)c.asset;
            asset.removeStartOffset = true;
            b.Director.SetGenericBinding(track, anim);
        }

        private static Actor MakeActor(Build b, string name, Transform source, Transform measure)
        {
            float height = Height(measure);
            var feet = new GameObject(name + " Anchor");
            feet.transform.SetParent(b.Root.transform, false);
            var anchor = feet.AddComponent<CinematicAnchor>();
            anchor.A = source;
            anchor.Snap();
            return new Actor { Root = source, Feet = feet.transform, Height = height, Aim = Child(feet.transform, "Aim", height * 0.6f), Head = Child(feet.transform, "Head", height * 0.85f) };
        }

        /// <summary>A point halfway between the hero and the foe (for wide shots of both).</summary>
        private static Actor MakeMidActor(Build b, Actor h, Actor t)
        {
            var mid = new GameObject("Mid Anchor");
            mid.transform.SetParent(b.Root.transform, false);
            var anchor = mid.AddComponent<CinematicAnchor>();
            anchor.A = h.Feet;
            anchor.B = t.Feet;
            anchor.Snap();
            float height = Mathf.Max(h.Height, t.Height);
            return new Actor { Feet = mid.transform, Height = height, Aim = Child(mid.transform, "Aim", height * 0.5f), Head = Child(mid.transform, "Head", height * 0.8f) };
        }

        private static Transform Child(Transform parent, string name, float up)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, up, 0f);
            return go.transform;
        }

        /// <summary>How tall an actor looks (from their visible meshes), clamped to something sane.</summary>
        private static float Height(Transform t)
        {
            bool any = false;
            Bounds bounds = default;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
            }
            if (!any) return 1.8f;
            float top = bounds.max.y - t.position.y;
            return Mathf.Clamp(top, 0.8f, 6f);
        }
    }

    /// <summary>Keeps a cutscene anchor on an actor's feet (or between two actors); stays put if they vanish.</summary>
    [DefaultExecutionOrder(-200)]
    public class CinematicAnchor : MonoBehaviour
    {
        public Transform A, B;

        /// <summary>Jump to the actor now (even one already switched off: it stays where they were).</summary>
        public void Snap()
        {
            if (A != null && B != null) transform.position = (A.position + B.position) * 0.5f;
            else if (A != null) transform.position = A.position;
            else if (B != null) transform.position = B.position;
            LateUpdate();
        }

        private void LateUpdate()
        {
            bool a = A != null && A.gameObject.activeInHierarchy, b = B != null && B.gameObject.activeInHierarchy;
            if (a && b) transform.position = (A.position + B.position) * 0.5f;
            else if (a) transform.position = A.position;
            else if (b) transform.position = B.position;
        }
    }
}

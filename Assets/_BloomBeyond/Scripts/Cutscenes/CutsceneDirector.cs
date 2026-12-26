using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;
using BloomBeyond.Core;
using BloomBeyond.Combat;
using BloomBeyond.UI;

namespace BloomBeyond.Cutscenes
{
    /// <summary>
    /// Plays any Timeline as an in-game cutscene (boss finishers, story beats like Corvus's rescue).
    ///
    ///   While it plays: player input is locked, the HUD goes cinematic (letterbox), and the shot comes from
    ///   'cutsceneCamera' (a camera with a CinemachineBrain that is switched off the rest of the time), so the
    ///   gameplay camera, ArenaCamera and the Global Volume are never touched. When it ends (or is skipped with
    ///   E / Enter) everything goes back exactly as it was, and onEnd fires.
    ///
    ///   Anime juice: put a Signal Track on the Timeline, bind it to this object's SignalReceiver, and point the
    ///   reactions at the public methods below (HitStop, SlowMo, ImpactFrame, Shake, FlashCyan/FlashPink, SpawnFx).
    ///
    /// The Timeline runs on game time, so a hit-stop or slow-mo slows the whole shot, and the pause menu pauses it.
    /// Speed changes go through TimeControl (the game's one owner of Time.timeScale), so nothing is left slowed.
    /// </summary>
    [RequireComponent(typeof(PlayableDirector))]
    public class CutsceneDirector : MonoBehaviour
    {
        [Header("What to play")]
        [Tooltip("The Timeline. Leave empty to use the PlayableDirector's own asset.")]
        [SerializeField] private PlayableAsset timeline;
        [SerializeField] private bool playOnStart;

        [Header("Camera")]
        [Tooltip("The cutscene's own camera (with a CinemachineBrain). Keep its GameObject switched off; it's turned on while the cutscene plays.")]
        [SerializeField] private Camera cutsceneCamera;
        [Tooltip("Optional: Shake() uses this Cinemachine impulse during the cutscene (falls back to ArenaCamera's shake).")]
        [SerializeField] private CinemachineImpulseSource impulse;

        [Header("Gameplay")]
        [SerializeField] private bool lockInput = true;
        [SerializeField] private bool cinematicHud = true;
        [Tooltip("E / Enter jumps to the end (onEnd still fires).")]
        [SerializeField] private bool skippable = true;

        [Header("Juice")]
        [Tooltip("Game speed during SlowMo().")]
        [SerializeField, Range(0.05f, 1f)] private float slowMoScale = 0.3f;
        [Tooltip("Where SpawnFx() and the light flashes happen (defaults to in front of the cutscene camera).")]
        [SerializeField] private Transform fxAnchor;
        [SerializeField, ColorUsage(false, true)] private Color cyan = new Color(0.35f, 1f, 1f);
        [SerializeField, ColorUsage(false, true)] private Color pink = new Color(1f, 0.45f, 0.85f);
        [SerializeField] private float flashIntensity = 25f;
        [SerializeField] private float flashRange = 14f;

        [Header("Events")]
        public UnityEvent onStart = new UnityEvent();
        public UnityEvent onEnd = new UnityEvent();

        /// <summary>The cutscene playing right now (null if none).</summary>
        public static CutsceneDirector Current { get; private set; }
        public bool Playing { get; private set; }

        private PlayableDirector director;
        private Camera gameCamera;
        private bool gameCameraWasEnabled, lockedBefore;
        private float scaleBeforeSlowMo, startedAt;
        private bool slowMoActive;
        private Coroutine slowMo, impactRoutine, flashRoutine;
        private Volume impactVolume;
        private Light flashLight;
        private float lastImpactAt = -10f;

        /// <summary>Set up from code (the runtime cutscenes in CinematicFactory build their whole rig on the fly).</summary>
        public void Configure(Camera camera, CinemachineImpulseSource impulseSource, bool lockPlayerInput, bool canSkip, Transform fx)
        {
            cutsceneCamera = camera;
            impulse = impulseSource;
            lockInput = lockPlayerInput;
            skippable = canSkip;
            fxAnchor = fx;
            if (director == null) director = GetComponent<PlayableDirector>();
            director.playOnAwake = false;
            if (cutsceneCamera != null) cutsceneCamera.gameObject.SetActive(false);
        }

        private void Awake()
        {
            director = GetComponent<PlayableDirector>();
            director.playOnAwake = false;
            if (cutsceneCamera != null) cutsceneCamera.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (playOnStart) Play();
        }

        /// <summary>Plays the Timeline set in the Inspector.</summary>
        public void Play() => Play(timeline != null ? timeline : director.playableAsset);

        /// <summary>Plays any Timeline (its track bindings must be set on this PlayableDirector).</summary>
        public void Play(PlayableAsset asset)
        {
            if (Playing || asset == null) return;
            if (Current != null && Current != this) Current.Skip();
            Playing = true;
            Current = this;
            startedAt = Time.unscaledTime;

            GameFlow flow = GameFlow.Ensure();
            lockedBefore = flow.InputLockFlag;
            if (lockInput) flow.InputLocked = true;
            if (cinematicHud) Hud.Cinematic = true;
            SwapCameras(true);

            director.playableAsset = asset;
            director.timeUpdateMode = DirectorUpdateMode.GameTime;
            director.extrapolationMode = DirectorWrapMode.None;
            director.stopped -= OnStopped;
            director.stopped += OnStopped;
            onStart?.Invoke();
            director.time = 0;
            director.Play();
            // Put the first shot on screen this very frame (no flash of whatever the camera pointed at before).
            director.Evaluate();
            var brain = cutsceneCamera != null ? cutsceneCamera.GetComponent<CinemachineBrain>() : null;
            if (brain != null && brain.UpdateMethod == CinemachineBrain.UpdateMethods.ManualUpdate) brain.ManualUpdate();
        }

        /// <summary>Jumps to the last frame and ends (onEnd fires).</summary>
        public void Skip()
        {
            if (!Playing) return;
            director.time = director.duration;
            director.Evaluate();
            director.Stop();   // Fires OnStopped.
        }

        private void Update()
        {
            if (!Playing) return;
            if (skippable && Time.unscaledTime - startedAt > 0.4f && !Hud.MenuOpen && !Dialogue.Active
                && GameFlow.Instance != null && !GameFlow.Instance.Paused && InputHelper.ConfirmPressed)
                Skip();
        }

        private void OnStopped(PlayableDirector d)
        {
            if (!Playing) return;
            Restore();
            onEnd?.Invoke();
        }

        /// <summary>Puts everything back (input, HUD, cameras, game speed, effects).</summary>
        private void Restore()
        {
            Playing = false;
            if (Current == this) Current = null;
            director.stopped -= OnStopped;
            StopJuice();   // (Undoes our own slow-mo only: anything else that changed the game speed meanwhile is left alone.)
            SwapCameras(false);
            if (cinematicHud) Hud.Cinematic = false;
            if (lockInput && GameFlow.Instance != null) GameFlow.Instance.InputLocked = lockedBefore;
        }

        private void OnDisable()
        {
            // Scene change or the object switched off mid-cutscene: never leave the game locked or slowed.
            if (Playing) { director.Stop(); if (Playing) Restore(); }
        }

        private void SwapCameras(bool cutscene)
        {
            if (cutsceneCamera == null) return;
            if (cutscene)
            {
                gameCamera = Camera.main != cutsceneCamera ? Camera.main : null;
                if (gameCamera != null)
                {
                    // The cutscene camera renders the same post FX (Global Volume) as the game camera.
                    var from = gameCamera.GetUniversalAdditionalCameraData();
                    var to = cutsceneCamera.GetUniversalAdditionalCameraData();
                    to.renderPostProcessing = from.renderPostProcessing;
                    to.volumeLayerMask = from.volumeLayerMask;
                    to.antialiasing = from.antialiasing;
                    gameCameraWasEnabled = gameCamera.enabled;
                    gameCamera.enabled = false;   // Only the Camera component: its scripts (and AudioListener) keep running.
                }
                cutsceneCamera.gameObject.SetActive(true);
            }
            else
            {
                cutsceneCamera.gameObject.SetActive(false);
                if (gameCamera != null) gameCamera.enabled = gameCameraWasEnabled;
                gameCamera = null;
            }
        }

        // ------------------------------------------------------------------ Juice (Signal Receiver targets)

        /// <summary>A short freeze on impact (seconds, e.g. 0.12). Runs on real time.</summary>
        public void HitStop(float seconds) => TimeControl.HitStop(Mathf.Clamp(seconds, 0f, 0.3f));

        /// <summary>Slow motion for this many real seconds (speed = slowMoScale), then back to normal.</summary>
        public void SlowMo(float seconds)
        {
            if (slowMo != null) StopCoroutine(slowMo);
            if (!slowMoActive) { scaleBeforeSlowMo = TimeControl.BaseScale; slowMoActive = true; }
            slowMo = StartCoroutine(SlowMoRoutine(seconds));
        }

        private IEnumerator SlowMoRoutine(float seconds)
        {
            TimeControl.BaseScale = slowMoScale;
            float left = seconds;
            while (left > 0f)   // Real time, but the clock stops while the game is paused (tabbing out pauses it too).
            {
                if (!TimeControl.Paused) left -= Time.unscaledDeltaTime;
                yield return null;
            }
            EndSlowMo();
            slowMo = null;
        }

        /// <summary>
        /// An impact frame: a few rendered frames of hard black-and-white (a private high-priority Volume, so the
        /// scene's Global Volume is untouched). At most 3 a second (photosensitivity).
        /// </summary>
        public void ImpactFrame(int frames)
        {
            if (GameSettings.ReduceFlashing) return;
            if (Time.unscaledTime - lastImpactAt < 0.34f) return;
            lastImpactAt = Time.unscaledTime;
            EnsureImpactVolume();
            if (impactRoutine != null) StopCoroutine(impactRoutine);
            impactRoutine = StartCoroutine(ImpactRoutine(Mathf.Clamp(frames, 1, 4)));
        }

        private IEnumerator ImpactRoutine(int frames)
        {
            impactVolume.weight = 1f;
            for (int i = 0; i < frames; i++) yield return null;   // Frames, not seconds: works through a hit-stop.
            impactVolume.weight = 0f;
            impactRoutine = null;
        }

        private void EnsureImpactVolume()
        {
            if (impactVolume != null) return;
            var go = new GameObject("Impact Frame Volume");
            go.transform.SetParent(transform, false);
            // Same layer as the scene's own global volume, so whichever camera sees that one sees this one.
            foreach (Volume v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v.isGlobal && v != impactVolume) { go.layer = v.gameObject.layer; break; }
            impactVolume = go.AddComponent<Volume>();
            impactVolume.isGlobal = true;
            impactVolume.priority = 1000f;
            impactVolume.weight = 0f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Impact Frame (runtime)";
            ColorAdjustments ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.Override(-100f);
            ca.contrast.Override(100f);
            ca.postExposure.Override(0.5f);
            impactVolume.sharedProfile = profile;
        }

        /// <summary>Camera shake (strength ~0.2 light .. 1 huge).</summary>
        public void Shake(float strength)
        {
            if (impulse != null && Playing) impulse.GenerateImpulseWithForce(strength);
            else ArenaCamera.Shake(strength * 0.35f, 0.25f);
        }

        public void FlashCyan() => Flash(cyan);
        public void FlashPink() => Flash(pink);

        /// <summary>A bright point-light pop that fades in ~0.2 s (blooms nicely under ACES).</summary>
        public void Flash(Color color)
        {
            if (GameSettings.ReduceFlashing) return;
            if (flashLight == null)
            {
                var go = new GameObject("Flash Light");
                go.transform.SetParent(transform, false);
                flashLight = go.AddComponent<Light>();
                flashLight.type = LightType.Point;
                flashLight.shadows = LightShadows.None;   // Cheap: no shadow map for a 0.2 s flash.
                flashLight.enabled = false;
            }
            flashLight.transform.position = FxPoint();
            flashLight.color = color;
            flashLight.range = flashRange;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            flashLight.enabled = true;
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / 0.2f;
                flashLight.intensity = flashIntensity * k * k;   // Ease out: a pop, then a quick fall.
                yield return null;
            }
            flashLight.enabled = false;
            flashRoutine = null;
        }

        /// <summary>Spawns an effect (speed lines, a burst...) at the FX anchor; cleaned up after 4 s.</summary>
        public void SpawnFx(GameObject prefab)
        {
            if (prefab == null) return;
            Transform a = fxAnchor;
            GameObject fx = Instantiate(prefab, FxPoint(), a != null ? a.rotation : Quaternion.identity);
            fx.SetActive(true);
            Destroy(fx, 4f);
        }

        private Vector3 FxPoint()
        {
            if (fxAnchor != null) return fxAnchor.position;
            Camera c = cutsceneCamera != null && cutsceneCamera.isActiveAndEnabled ? cutsceneCamera : Camera.main;
            return c != null ? c.transform.position + c.transform.forward * 4f : transform.position;
        }


        // ------------------------------------------------------------------ Speed lines (anime focus lines)

        private float speedLinesUntil;
        private float speedLinesStart;
        private static Texture2D lineTex;
        private readonly System.Random lineRng = new System.Random(7);
        private float[] lineAngles, lineInner, lineWidth;
        private int lineFrame = -1;

        /// <summary>Radial focus lines rushing toward the middle of the screen for this many real seconds.</summary>
        public void SpeedLines(float seconds)
        {
            if (GameSettings.ReduceFlashing) return;
            speedLinesStart = Time.unscaledTime;
            speedLinesUntil = Time.unscaledTime + seconds;
        }

        private void OnGUI()
        {
            if (!Playing || Time.unscaledTime >= speedLinesUntil || Event.current.type != EventType.Repaint) return;
            if (lineTex == null)
            {
                // A soft-ended streak: thick and bright at the screen edge, tapering to nothing toward the middle.
                lineTex = new Texture2D(64, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int x = 0; x < 64; x++)
                    for (int y = 0; y < 4; y++)
                    {
                        float a = Mathf.Pow(x / 63f, 1.6f) * (y == 0 || y == 3 ? 0.5f : 1f);
                        lineTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                lineTex.Apply();
            }
            // New random lines every other frame: the flicker is what sells it.
            if (lineAngles == null || Time.frameCount / 2 != lineFrame)
            {
                lineFrame = Time.frameCount / 2;
                const int n = 56;
                lineAngles = new float[n]; lineInner = new float[n]; lineWidth = new float[n];
                for (int i = 0; i < n; i++)
                {
                    lineAngles[i] = (i + (float)lineRng.NextDouble() * 0.8f) * 360f / n;
                    lineInner[i] = 0.32f + (float)lineRng.NextDouble() * 0.22f;
                    lineWidth[i] = 2f + (float)lineRng.NextDouble() * 5f;
                }
            }
            float left = speedLinesUntil - Time.unscaledTime;
            float fade = Mathf.Clamp01(left / 0.15f) * Mathf.Clamp01((Time.unscaledTime - speedLinesStart) / 0.05f);
            Vector2 c = new Vector2(Screen.width / 2f, Screen.height / 2f);
            float reach = Mathf.Sqrt(c.x * c.x + c.y * c.y) * 1.05f;
            Matrix4x4 m = GUI.matrix;
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.55f * fade);
            for (int i = 0; i < lineAngles.Length; i++)
            {
                float inner = reach * lineInner[i];
                GUI.matrix = m;
                GUIUtility.RotateAroundPivot(lineAngles[i], c);
                GUI.DrawTexture(new Rect(c.x + inner, c.y - lineWidth[i] / 2f, reach - inner, lineWidth[i]), lineTex);
            }
            GUI.matrix = m;
            GUI.color = old;
        }
        private void EndSlowMo()
        {
            if (!slowMoActive) return;
            slowMoActive = false;
            TimeControl.BaseScale = scaleBeforeSlowMo;
        }

        private void StopJuice()
        {
            if (slowMo != null) { StopCoroutine(slowMo); slowMo = null; }
            EndSlowMo();
            if (impactRoutine != null) { StopCoroutine(impactRoutine); impactRoutine = null; }
            if (flashRoutine != null) { StopCoroutine(flashRoutine); flashRoutine = null; }
            if (impactVolume != null) impactVolume.weight = 0f;
            if (flashLight != null) flashLight.enabled = false;
            speedLinesUntil = 0f;
        }

        private void OnDestroy()
        {
            if (impactVolume != null && impactVolume.sharedProfile != null) Destroy(impactVolume.sharedProfile);
        }
    }
}

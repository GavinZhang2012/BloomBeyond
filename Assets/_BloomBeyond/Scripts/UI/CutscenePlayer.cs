using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;
using BloomBeyond.Core;

namespace BloomBeyond.UI
{
    /// <summary>
    /// Plays a pre-rendered cutscene from Assets/StreamingAssets/Cutscenes/ full-screen, on top of everything,
    /// with a Skip button (also Esc / Space / Enter / E). The game is paused and input locked while it plays;
    /// when it ends or is skipped, everything is put back at once and onDone runs.
    ///
    ///     CutscenePlayer.Play("intro.mp4", () => SceneLoader.Load(Levels.GalaxyScene));
    ///
    /// A missing or broken file never blocks the game: onDone just runs straight away.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        public static bool Playing => current != null;
        private static CutscenePlayer current;

        private VideoPlayer video;
        private AudioSource score;
        private RenderTexture target;
        private Action onDone;
        private float savedTimeScale = 1f;
        private bool savedLock, started, finished;
        private float age;
        private GUIStyle skipStyle;

        public static void Play(string file, Action onDone = null)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Cutscenes", file);
            if (current != null) current.Finish();
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[Cutscene] {path} not found; skipping.");
                onDone?.Invoke();
                return;
            }
            var go = new GameObject("Cutscene: " + file);
            DontDestroyOnLoad(go);
            var cs = go.AddComponent<CutscenePlayer>();
            current = cs;
            cs.Begin(path, onDone);
        }

        private void Begin(string path, Action done)
        {
            onDone = done;
            GameFlow flow = GameFlow.Ensure();
            savedLock = flow.InputLocked;
            flow.InputLocked = true;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Music.Stop(0.4f);

            // The score (Resources/Audio/Cutscenes/<name>.ogg) plays beside the video, through the game's audio pause.
            AudioClip clip = Resources.Load<AudioClip>("Audio/Cutscenes/" + Path.GetFileNameWithoutExtension(path));
            if (clip != null)
            {
                score = gameObject.AddComponent<AudioSource>();
                score.clip = clip;
                score.playOnAwake = false;
                score.ignoreListenerPause = true;
                score.spatialBlend = 0f;
                score.volume = 0.9f * GameSettings.MusicLevel;
            }

            target = new RenderTexture(1280, 720, 0);
            video = gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.source = VideoSource.Url;
            video.url = path;
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = target;
            video.audioOutputMode = VideoAudioOutputMode.None;
            video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;   // Plays while the game is paused.
            video.isLooping = false;
            video.skipOnDrop = true;
            video.loopPointReached += _ => Finish();
            video.errorReceived += (_, msg) => { Debug.LogWarning("[Cutscene] " + msg); Finish(); };
            video.prepareCompleted += v => { started = true; v.Play(); if (score != null) score.Play(); };
            video.Prepare();
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age > 0.25f && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space) ||
                                Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E) ||
                                (TouchControls.Enabled && Input.GetMouseButtonDown(0))))   // A tap skips on phones.
                Finish();
            if (!started && age > 6f) Finish();   // Never hang on a video that won't prepare.
        }

        private void OnGUI()
        {
            GUI.depth = -1000;   // Above the HUD.
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            GUI.color = Color.black;
            GUI.DrawTexture(screen, Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (started) GUI.DrawTexture(screen, target, ScaleMode.ScaleToFit, false);

            if (skipStyle == null)
            {
                skipStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 42), alignment = TextAnchor.MiddleCenter };
                skipStyle.font = Resources.Load<Font>("Fonts/ChakraPetch-Bold");
            }
            // A dark glass pill with an icy-cyan rim, like the rest of the HUD.
            float w = Screen.height * 0.19f, h = Screen.height * 0.06f, pad = Screen.height * 0.035f;
            var r = new Rect(Screen.width - w - pad, Screen.height - h - pad, w, h);
            bool hover = r.Contains(Event.current.mousePosition);
            float a = Mathf.Clamp01(age * 2f);
            var cyan = new Color(0.49f, 0.91f, 1f);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.02f, 0.05f, 0.08f, (hover ? 0.9f : 0.7f) * a), 0f, h * 0.5f);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(cyan.r, cyan.g, cyan.b, (hover ? 0.95f : 0.5f) * a), Mathf.Max(1f, h * 0.035f), h * 0.5f);
            GUI.color = new Color(hover ? 1f : cyan.r, hover ? 1f : cyan.g, 1f, a);
            GUI.Label(r, "SKIP  ▶▶", skipStyle);
            GUI.color = Color.white;
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && hover && age > 0.25f) { Event.current.Use(); Finish(); }
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;
            if (current == this) current = null;
            if (video != null) video.Stop();
            if (score != null) score.Stop();
            Time.timeScale = savedTimeScale;
            AudioListener.pause = false;
            if (GameFlow.Instance != null) GameFlow.Instance.InputLocked = savedLock;
            Action done = onDone;
            onDone = null;
            Destroy(gameObject);
            done?.Invoke();
        }

        private void OnDestroy()
        {
            if (target != null) { target.Release(); Destroy(target); }
            if (current == this) current = null;
        }
    }
}

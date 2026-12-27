using System;
using System.Collections;
using BloomBeyond.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BloomBeyond.Story
{
    /// <summary>
    /// The illustrated opening story: a few painted slides, each slowly panning and zooming (Ken Burns), with
    /// optional parallax layers, fades between slides and typewriter subtitles. Then it goes straight into gameplay.
    ///
    /// Controls: tap or click anywhere (or E / Enter / Space) finishes the current line, then moves to the next.
    /// The SKIP button (or Esc) ends the whole intro. Everything runs on unscaled time.
    ///
    /// It draws with IMGUI like the rest of the HUD (no Canvas or TextMeshPro needed), and it fits the phone's
    /// safe area. If a slide has no picture yet, a soft colour wash stands in, so the story plays before the art exists.
    /// It is a separate system from the Timeline cutscenes (Scripts/Cutscenes).
    /// </summary>
    public class StoryIntroDirector : MonoBehaviour
    {
        [Serializable]
        public class Layer
        {
            [Tooltip("A transparent PNG drawn over the slide (mist, foreground leaves, a character cut-out).")]
            public Texture2D image;
            [Tooltip("How much more than the background it moves: 0 = with the background, 1 = twice as far (closer).")]
            [Range(0f, 2f)] public float depth = 0.5f;
        }

        [Serializable]
        public class Slide
        {
            public Texture2D image;
            public Layer[] layers = new Layer[0];
            [Tooltip("Shown instead of a picture while the slide has no art yet.")]
            public Color placeholderTop = new Color(0.1f, 0.12f, 0.3f), placeholderBottom = new Color(0.02f, 0.03f, 0.08f);
            [TextArea(2, 4)] public string[] lines = new string[0];
            [Tooltip("Zoom at the start and end (1 = the whole picture fills the screen).")]
            public float zoomFrom = 1.0f, zoomTo = 1.12f;
            [Tooltip("Where the view is centred, from -1 (left/bottom) to 1 (right/top).")]
            public Vector2 panFrom = new Vector2(-0.3f, 0f), panTo = new Vector2(0.3f, 0.1f);
            [Tooltip("Minimum seconds on screen. The slide also stays until all its lines have been read.")]
            public float minSeconds = 6f;
            [Tooltip("Character panels that slam in (anime-intro style) during this slide.")]
            public Panel[] panels = new Panel[0];
            [Tooltip("Big title stamped over the slide (e.g. the game's name). Empty = none.")]
            public string stamp = "", stampSub = "";
            [Tooltip("The stamp slams in when this subtitle line starts.")]
            public int stampLine;
        }

        /// <summary>
        /// A character close-up framed like a manga panel: it slams in tilted, with speed lines, an impact flash and a
        /// bold name card ("CORVUS / The Wanderer..."), when its subtitle line comes up.
        /// </summary>
        [Serializable]
        public class Panel
        {
            public Texture2D image;
            public string name = "", title = "";
            [Tooltip("Appears when this subtitle line (0 = the first) starts.")]
            public int line;
            [Tooltip("Centre of the panel on screen, 0..1 from the top-left.")]
            public Vector2 at = new Vector2(0.72f, 0.42f);
            [Tooltip("Panel height as a share of the screen height.")]
            public float height = 0.62f;
            [Tooltip("Tilt in degrees.")]
            public float tilt = -4f;
            public Color accent = new Color(1f, 0.82f, 0.2f);
        }

        [Header("Story")]
        [SerializeField] private Slide[] slides = new Slide[0];
        [Tooltip("Scene to load when the story ends or is skipped. Leave empty to only raise Finished.")]
        [SerializeField] private string nextScene = "GalaxyMap";

        [Header("Timing")]
        [SerializeField] private float fadeSeconds = 1.2f;
        [SerializeField] private float charsPerSecond = 32f;
        [Tooltip("Seconds a fully typed line stays before the next one starts by itself.")]
        [SerializeField] private float lineHoldSeconds = 2.6f;
        [Tooltip("Lets the player skip. Turn off for a first-ever viewing if you want.")]
        [SerializeField] private bool allowSkip = true;

        /// <summary>Raised once when the intro ends (played through or skipped), before the next scene loads.</summary>
        public event Action Finished;
        public bool IsFinished { get; private set; }
        public int SlideIndex { get; private set; }

        private float slideAge, blackout = 1f, typed;
        private int lineIndex;
        private bool advance, done;
        private GUIStyle subStyle, skipStyle, nameStyle, titleStyle, stampStyle, stampSubStyle;
        private Texture2D white, speedLines;
        private float[] panelAt = new float[0];   // When each panel of the current slide slammed in (unscaled time), or -1.
        private float impactAt = -10f;             // The last slam: drives the flash, speed lines and shake.
        private float stampAt = -1f;
        private readonly Texture2D[] washes = new Texture2D[2];

        // Chapter mode: a short story played in the middle of the game (StoryChapters). The game is paused underneath,
        // and when it ends the picture fades back to gameplay instead of loading a scene.
        private bool chapterMode, revealing, restored = true, wasPaused;
        private Action chapterDone;

        /// <summary>Plays the default story over whatever is on screen, then loads nextScene (e.g. right after the intro video).</summary>
        public static StoryIntroDirector Play(string nextScene)
        {
            var d = new GameObject("Story Intro").AddComponent<StoryIntroDirector>();
            d.nextScene = nextScene;
            return d;
        }

        /// <summary>Plays a mid-game story chapter over the paused game, then fades back to it and calls done.</summary>
        public static StoryIntroDirector PlayChapter(Slide[] slides, Action done)
        {
            var d = new GameObject("Story Chapter").AddComponent<StoryIntroDirector>();
            d.slides = slides;
            d.nextScene = "";
            d.chapterMode = true;
            d.chapterDone = done;
            GameFlow flow = GameFlow.Instance;
            if (flow != null) { d.wasPaused = flow.Paused; flow.Paused = true; d.restored = false; }
            return d;
        }

        private void Reset() => slides = DefaultStory();

        private void Awake()
        {
            if (slides == null || slides.Length == 0) slides = DefaultStory();
            white = Texture2D.whiteTexture;
        }

        private void Start() => StartCoroutine(Play());

        private void Update()
        {
            if (IsFinished) return;
            if (allowSkip && InputHelper.EscapePressed) { Finish(); return; }
            if (InputHelper.MenuConfirmPressed) advance = true;
        }

        // ================= The story loop =================

        private IEnumerator Play()
        {
            for (SlideIndex = 0; SlideIndex < slides.Length; SlideIndex++)
            {
                Slide s = slides[SlideIndex];
                slideAge = 0f; lineIndex = 0; typed = 0f; advance = false;
                panelAt = new float[s.panels != null ? s.panels.Length : 0];
                for (int p = 0; p < panelAt.Length; p++) panelAt[p] = -1f;
                stampAt = -1f;
                BuildWash(s);
                yield return Fade(1f, 0f);
                advance = false;   // A tap during the fade-in shouldn't skip the first line.

                float lineDone = -1f;
                while (true)
                {
                    float dt = Time.unscaledDeltaTime;
                    slideAge += dt;
                    Slams(s);
                    string line = lineIndex < s.lines.Length ? TouchControls.Reword(s.lines[lineIndex]) : null;   // (Phones: key names become button names.)
                    if (line != null)
                    {
                        if (typed < line.Length)
                        {
                            typed += dt * charsPerSecond;
                            if (advance) { typed = line.Length; advance = false; }   // First tap: show the whole line.
                            if (typed >= line.Length) lineDone = slideAge;
                        }
                        else if (advance || slideAge - lineDone >= lineHoldSeconds)   // Next tap (or a wait): next line.
                        {
                            advance = false; lineIndex++; typed = 0f;
                        }
                    }
                    else if (slideAge >= s.minSeconds || advance) break;
                    yield return null;
                }
                yield return Fade(0f, 1f);
            }
            Finish();
        }

        /// <summary>Slams in the title stamp and any panel whose subtitle line has come up (a beat after the fade-in).</summary>
        private void Slams(Slide s)
        {
            if (slideAge < fadeSeconds + 0.25f) return;
            float now = Time.unscaledTime;
            if (!string.IsNullOrEmpty(s.stamp) && stampAt < 0f && lineIndex >= s.stampLine) { stampAt = now; Impact(now, 0.6f); }
            for (int p = 0; p < panelAt.Length; p++)
            {
                if (panelAt[p] >= 0f || s.panels[p] == null || lineIndex < s.panels[p].line) continue;
                if (now - impactAt < 0.35f) break;   // One slam at a time.
                panelAt[p] = now;
                Impact(now, 0.5f);
            }
        }

        private void Impact(float now, float volume)
        {
            impactAt = now;
            Sfx.Play(SfxType.BossHit, volume, 1.1f);
            Sfx.Play(SfxType.Whoosh, volume * 0.6f);
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                blackout = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / fadeSeconds));
                slideAge += Time.unscaledDeltaTime;   // The camera keeps drifting through the fade.
                yield return null;
            }
            blackout = to;
        }

        private void Finish()
        {
            if (IsFinished) return;
            IsFinished = true;
            StopAllCoroutines();
            Finished?.Invoke();
            if (chapterMode) { StartCoroutine(ReturnToGame()); return; }
            if (!string.IsNullOrEmpty(nextScene)) StartCoroutine(FadeOutAndLoad());
        }

        private IEnumerator ReturnToGame()
        {
            float start = blackout;
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { blackout = Mathf.Lerp(start, 1f, t / 0.3f); yield return null; }
            blackout = 1f;
            revealing = true;
            yield return null;   // Unpause a frame later, so the Esc that skipped can't also open the pause menu.
            RestoreGame();
            Action done = chapterDone; chapterDone = null;
            done?.Invoke();
            for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime) { blackout = 1f - t / 0.45f; yield return null; }
            Destroy(gameObject);
        }

        private void RestoreGame()
        {
            if (restored) return;
            restored = true;
            GameFlow flow = GameFlow.Instance;
            if (flow == null) return;
            flow.Paused = wasPaused;
            flow.BlockInputThisFrame();
        }

        private IEnumerator FadeOutAndLoad()
        {
            float start = blackout;
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { blackout = Mathf.Lerp(start, 1f, t / 0.5f); yield return null; }
            blackout = 1f;
            if (GameFlow.Instance != null) SceneLoader.Load(nextScene);   // The game's loader (music, HUD, input reset).
            else SceneManager.LoadScene(nextScene);
        }

        // ================= Drawing =================

        /// <summary>
        /// The part of a picture to show (in UV space) for a zoom and a pan, cropped to fill a screen of the given
        /// aspect without stretching. Public so tests can check it.
        /// </summary>
        public static Rect ViewRect(float imageAspect, float screenAspect, float zoom, Vector2 pan)
        {
            float w = 1f, h = 1f;
            if (imageAspect > screenAspect) w = screenAspect / imageAspect; else h = imageAspect / screenAspect;
            zoom = Mathf.Max(1f, zoom);
            w /= zoom; h /= zoom;
            float cx = 0.5f + Mathf.Clamp(pan.x, -1f, 1f) * (1f - w) * 0.5f;
            float cy = 0.5f + Mathf.Clamp(pan.y, -1f, 1f) * (1f - h) * 0.5f;
            return new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h);
        }

        private void OnGUI()
        {
            if (slides.Length == 0) return;
            GUI.depth = -1000;   // Above the HUD and menus.
            Rect screen = new Rect(0, 0, Screen.width, Screen.height);
            if (revealing)   // Chapter over: just the black, fading away to show the game again.
            {
                GUI.color = new Color(0f, 0f, 0f, blackout);
                GUI.DrawTexture(screen, white);
                GUI.color = Color.white;
                return;
            }
            int i = Mathf.Clamp(SlideIndex, 0, slides.Length - 1);
            Slide s = slides[i];
            float total = Mathf.Max(s.minSeconds, s.lines.Length * (lineHoldSeconds + 3f)) + fadeSeconds * 2f;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(slideAge / total));
            float zoom = Mathf.Lerp(s.zoomFrom, s.zoomTo, k);
            Vector2 pan = Vector2.Lerp(s.panFrom, s.panTo, k);
            float aspect = screen.width / Mathf.Max(1f, screen.height);
            float now = Time.unscaledTime, hit = now - impactAt;

            // Impact shake: a short jolt of the whole picture after every slam.
            Matrix4x4 baseMatrix = GUI.matrix;
            if (hit < 0.28f)
            {
                float m = (1f - hit / 0.28f) * 16f * screen.height / 720f;
                GUI.matrix = Matrix4x4.Translate(new Vector3(Mathf.Sin(now * 97f) * m, Mathf.Cos(now * 71f) * m, 0f)) * baseMatrix;
            }
            Matrix4x4 shaken = GUI.matrix;

            GUI.color = Color.white;
            if (s.image != null) GUI.DrawTextureWithTexCoords(screen, s.image, ViewRect((float)s.image.width / s.image.height, aspect, zoom, pan));
            else if (washes[0] != null) GUI.DrawTextureWithTexCoords(screen, washes[0], ViewRect(aspect, aspect, zoom, pan));
            foreach (Layer l in s.layers)
            {
                if (l == null || l.image == null) continue;
                // Closer layers zoom and drift further than the background: that's the parallax.
                GUI.DrawTextureWithTexCoords(screen, l.image, ViewRect((float)l.image.width / l.image.height, aspect,
                    1f + (zoom - 1f) * (1f + l.depth) + 0.05f * l.depth, pan * (1f + l.depth)));
            }

            Rect safe = SafeArea();
            float u = Mathf.Min(safe.width, safe.height * 1.78f) / 1280f;   // UI scale from a 1280-wide reference.
            EnsureStyles(u);

            // Speed lines burst out from the centre on every slam, then fade.
            if (hit < 0.7f)
            {
                if (speedLines == null) speedLines = BuildSpeedLines();
                float side = Mathf.Max(screen.width, screen.height) * 1.5f;
                GUIUtility.RotateAroundPivot(now * 20f, screen.center);
                GUI.color = new Color(1f, 1f, 1f, 0.75f * (1f - hit / 0.7f));
                GUI.DrawTexture(new Rect(screen.center.x - side / 2f, screen.center.y - side / 2f, side, side), speedLines);
                GUI.matrix = shaken;
            }

            for (int p = 0; p < panelAt.Length && p < s.panels.Length; p++)
                if (panelAt[p] >= 0f)
                {
                    // A title stamp that slams in later takes over: the name cards step aside.
                    float cardAlpha = stampAt >= 0f && stampAt > panelAt[p] ? 1f - Mathf.Clamp01((now - stampAt) / 0.2f) : 1f;
                    DrawPanel(s.panels[p], now - panelAt[p], screen, u, shaken, cardAlpha);
                }

            if (stampAt >= 0f) DrawStamp(s, now - stampAt, screen, u, shaken);

            // Impact flash.
            if (hit < 0.12f)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.55f * (1f - hit / 0.12f));
                GUI.DrawTexture(screen, white);
            }

            // Cinematic letterbox bars.
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(-40f, -40f, screen.width + 80f, safe.y + 40f + 34f * u), white);
            GUI.DrawTexture(new Rect(-40f, safe.yMax - 34f * u, screen.width + 80f, screen.height - safe.yMax + 80f + 34f * u), white);
            GUI.matrix = baseMatrix;

            // Subtitles: a soft dark band at the bottom with the line typing in.
            if (!IsFinished && lineIndex < s.lines.Length)
            {
                string line = TouchControls.Reword(s.lines[lineIndex]);
                string shown = line.Substring(0, Mathf.Clamp(Mathf.FloorToInt(typed), 0, line.Length));
                Rect band = new Rect(0, safe.yMax - 190f * u, screen.width, 190f * u);
                GUI.color = new Color(0f, 0f, 0f, 0.55f * (1f - blackout));
                GUI.DrawTexture(band, white);
                GUI.color = new Color(1f, 1f, 1f, 1f - blackout);
                GUI.Label(new Rect(safe.x + 90f * u, band.y + 28f * u, safe.width - 180f * u, band.height - 40f * u), shown, subStyle);
            }

            // Black fade over everything but the skip button.
            GUI.color = new Color(0f, 0f, 0f, blackout);
            GUI.DrawTexture(screen, white);
            GUI.color = Color.white;

            if (!IsFinished && allowSkip)
            {
                Rect skip = new Rect(safe.xMax - 190f * u, safe.y + 24f * u, 166f * u, 64f * u);   // Big enough for a thumb.
                if (GUI.Button(skip, "SKIP  ▶▶", skipStyle)) { Finish(); return; }
            }

            // Tap or click anywhere else: finish the line, or go on.
            Event e = Event.current;
            if (!IsFinished && e.type == EventType.MouseDown) { advance = true; e.Use(); }
        }

        private static float EaseOutBack(float t)
        {
            const float c = 1.9f;
            t -= 1f;
            return 1f + (c + 1f) * t * t * t + c * t * t;
        }

        /// <summary>A manga panel: thick ink border, slams in from big to its size, then the name card slides in beside it.</summary>
        private void DrawPanel(Panel p, float age, Rect screen, float u, Matrix4x4 shaken, float cardAlpha = 1f)
        {
            if (p == null || p.image == null) return;
            float t = Mathf.Clamp01(age / 0.24f);
            float scale = Mathf.LerpUnclamped(1.6f, 1f, EaseOutBack(t));
            float alpha = Mathf.Clamp01(age / 0.07f);
            float h = p.height * screen.height * scale;
            float w = h * p.image.width / p.image.height;
            Vector2 c = new Vector2(p.at.x * screen.width, p.at.y * screen.height);
            Rect img = new Rect(c.x - w / 2f, c.y - h / 2f, w, h);

            GUIUtility.RotateAroundPivot(p.tilt + (1f - t) * 8f * Mathf.Sign(p.tilt), c);
            float ink = 9f * u, paper = 7f * u;
            GUI.color = new Color(0f, 0f, 0f, alpha * 0.45f);   // Drop shadow.
            GUI.DrawTexture(new Rect(img.x - paper - ink + 14f * u, img.y - paper - ink + 16f * u, img.width + (paper + ink) * 2f, img.height + (paper + ink) * 2f), white);
            GUI.color = new Color(0.05f, 0.04f, 0.06f, alpha);
            GUI.DrawTexture(new Rect(img.x - paper - ink, img.y - paper - ink, img.width + (paper + ink) * 2f, img.height + (paper + ink) * 2f), white);
            GUI.color = new Color(1f, 0.98f, 0.93f, alpha);
            GUI.DrawTexture(new Rect(img.x - paper, img.y - paper, img.width + paper * 2f, img.height + paper * 2f), white);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(img, p.image, ScaleMode.ScaleAndCrop);
            GUI.color = new Color(p.accent.r, p.accent.g, p.accent.b, alpha);   // Accent corner tab.
            GUI.DrawTexture(new Rect(img.x - paper, img.y - paper, 70f * u, 12f * u), white);
            GUI.matrix = shaken;
            GUI.color = Color.white;

            // Name card: slides in from the side facing the middle of the screen, slightly tilted.
            float ca = age - 0.28f;
            if (ca <= 0f || cardAlpha <= 0f || string.IsNullOrEmpty(p.name)) return;
            float slide = 1f - EaseOutBack(Mathf.Clamp01(ca / 0.22f));
            bool right = p.at.x > 0.5f;
            float cw = 560f * u, ch = 118f * u;
            float cx = right ? img.x - cw * 0.72f : img.xMax - cw * 0.28f;
            float cy = right ? img.y + img.height * 0.06f : img.y + img.height * 0.64f;   // Right-hand cards sit high, left-hand low: two never overlap.
            cx += (right ? -1f : 1f) * slide * 260f * u;
            Rect card = new Rect(cx, cy, cw, ch);
            GUIUtility.RotateAroundPivot(-3f, card.center);
            float fade = Mathf.Clamp01(ca / 0.1f) * cardAlpha;
            GUI.color = new Color(0f, 0f, 0f, 0.88f * fade);
            GUI.DrawTexture(card, white);
            GUI.color = new Color(p.accent.r, p.accent.g, p.accent.b, fade);
            GUI.DrawTexture(new Rect(card.x, card.y, 14f * u, card.height), white);
            GUI.DrawTexture(new Rect(card.x, card.yMax - 6f * u, card.width, 6f * u), white);
            GUI.color = new Color(1f, 1f, 1f, fade);
            Outlined(new Rect(card.x + 30f * u, card.y + 6f * u, card.width - 40f * u, 66f * u), p.name, nameStyle, Color.white, 3f * u);
            titleStyle.normal.textColor = new Color(p.accent.r, p.accent.g, p.accent.b, fade);
            GUI.Label(new Rect(card.x + 32f * u, card.y + 70f * u, card.width - 40f * u, 40f * u), p.title, titleStyle);
            GUI.matrix = shaken;
        }

        /// <summary>The big title stamp: slams down from huge, ink-outlined.</summary>
        private void DrawStamp(Slide s, float age, Rect screen, float u, Matrix4x4 shaken)
        {
            float t = Mathf.Clamp01(age / 0.28f);
            GUI.color = Color.white;
            float scale = Mathf.LerpUnclamped(2.4f, 1f, EaseOutBack(t));
            // Centred, unless a character picture is on screen: then the title sits on the other side of it.
            float cx = 0.5f;
            if (s.panels != null)
                foreach (Panel p in s.panels) if (p != null) { cx = p.at.x < 0.5f ? 0.64f : 0.36f; break; }
            Vector2 c = new Vector2(screen.width * cx, screen.height * 0.36f);
            GUIUtility.ScaleAroundPivot(Vector2.one * scale, c);
            GUIUtility.RotateAroundPivot(-4f, c);
            Rect r = new Rect(c.x - 700f * u, c.y - 80f * u, 1400f * u, 160f * u);
            Outlined(r, s.stamp, stampStyle, new Color(1f, 0.86f, 0.3f, Mathf.Clamp01(age / 0.06f)), 6f * u);
            if (!string.IsNullOrEmpty(s.stampSub) && age > 0.35f)
            {
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((age - 0.35f) / 0.3f));
                Outlined(new Rect(r.x, r.yMax - 6f * u, r.width, 50f * u), s.stampSub, stampSubStyle, Color.white, 3f * u);
            }
            GUI.matrix = shaken;
        }

        /// <summary>Text with a thick dark outline (drawn 8 times offset, then once on top).</summary>
        private static void Outlined(Rect r, string text, GUIStyle style, Color color, float width)
        {
            Color keep = style.normal.textColor, g = GUI.color;
            style.normal.textColor = new Color(0.04f, 0.03f, 0.06f, color.a * g.a);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                GUI.Label(new Rect(r.x + Mathf.Cos(a) * width, r.y + Mathf.Sin(a) * width, r.width, r.height), text, style);
            }
            style.normal.textColor = new Color(color.r, color.g, color.b, color.a * g.a);
            GUI.Label(r, text, style);
            style.normal.textColor = keep;
        }

        /// <summary>Radial anime speed lines: white streaks, clear in the middle, on a transparent texture.</summary>
        private static Texture2D BuildSpeedLines()
        {
            const int N = 512;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var rng = new System.Random(7);
            var bins = new float[720];
            for (int b = 0; b < bins.Length; b++) bins[b] = rng.NextDouble() < 0.32 ? (float)(0.4 + rng.NextDouble() * 0.6) : 0f;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x - N / 2f) / (N / 2f), dy = (y - N / 2f) / (N / 2f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = (Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 0.5f) * bins.Length;
                    float v = bins[Mathf.Clamp((int)ang, 0, bins.Length - 1)];
                    float a = v * Mathf.SmoothStep(0.28f, 0.75f, r) * (r > 1.0f ? Mathf.Clamp01((1.42f - r) / 0.42f) : 1f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            return tex;
        }

        private static Rect SafeArea()
        {
            Rect r = Screen.safeArea;   // In pixels from the bottom-left. IMGUI measures from the top-left.
            return new Rect(r.x, Screen.height - r.yMax, r.width, r.height);
        }

        private void EnsureStyles(float u)
        {
            int size = Mathf.Max(14, Mathf.RoundToInt(34f * u));
            if (subStyle == null)
            {
                Font body = Resources.Load<Font>("Fonts/ChakraPetch-Medium");
                Font head = Resources.Load<Font>("Fonts/ChakraPetch-Bold");
                subStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true, richText = true };
                if (body != null) subStyle.font = body;
                subStyle.normal.textColor = new Color(1f, 0.97f, 0.88f);
                skipStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter };
                if (head != null) skipStyle.font = head;
                skipStyle.normal.textColor = skipStyle.hover.textColor = Color.white;
                nameStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow };
                titleStyle = new GUIStyle(nameStyle);
                stampStyle = new GUIStyle(nameStyle) { alignment = TextAnchor.MiddleCenter };
                stampSubStyle = new GUIStyle(stampStyle);
                if (head != null) nameStyle.font = stampStyle.font = stampSubStyle.font = head;
                if (body != null) titleStyle.font = body;
            }
            subStyle.fontSize = size;
            skipStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(24f * u));
            nameStyle.fontSize = Mathf.Max(16, Mathf.RoundToInt(50f * u));
            titleStyle.fontSize = Mathf.Max(11, Mathf.RoundToInt(24f * u));
            stampStyle.fontSize = Mathf.Max(28, Mathf.RoundToInt(118f * u));
            stampSubStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(30f * u));
        }

        /// <summary>A vertical colour wash with a few soft glows, standing in for a slide's painting.</summary>
        private void BuildWash(Slide s)
        {
            if (s.image != null) return;
            if (washes[0] != null) Destroy(washes[0]);
            const int W = 192, H = 108;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var rng = new System.Random(SlideIndex * 977 + 13);
            var glows = new Vector3[6];
            for (int g = 0; g < glows.Length; g++) glows[g] = new Vector3((float)rng.NextDouble() * W, (float)rng.NextDouble() * H * 0.8f + H * 0.2f, 4f + (float)rng.NextDouble() * 10f);
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c = Color.Lerp(s.placeholderBottom, s.placeholderTop, (float)y / (H - 1));
                    foreach (Vector3 g in glows)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), g);
                        c += new Color(1f, 0.9f, 0.6f) * (0.35f * Mathf.Exp(-d * d / (g.z * g.z)));
                    }
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            tex.SetPixels(px); tex.Apply();
            washes[0] = tex;
        }

        private void OnDestroy()
        {
            if (washes[0] != null) Destroy(washes[0]);
            RestoreGame();   // Never leave the game paused (e.g. a scene change cut the chapter short).
        }

        // ================= The default story =================

        /// <summary>A picture from Resources/Story (rendered from the game itself), or null.</summary>
        private static Texture2D Art(string name) => Resources.Load<Texture2D>("Story/" + name);

        /// <summary>The opening story (used unless slides are set in the Inspector): pictures, character panels and lines.</summary>
        public static Slide[] DefaultStory() => new[]
        {
            new Slide
            {
                image = Art("slide1_galaxy"), stamp = "BLOOM BEYOND", stampSub = "THE TALE OF THE STAR-HEART",
                placeholderTop = new Color(0.25f, 0.2f, 0.45f), placeholderBottom = new Color(0.04f, 0.03f, 0.1f),
                zoomFrom = 1.15f, zoomTo = 1.0f, panFrom = new Vector2(0f, 0.4f), panTo = new Vector2(0f, -0.1f),
                lines = new[]
                {
                    "Long ago, at the centre of the galaxy, there burned a Star-Heart.",
                    "It sent out three Power Cores, one to each world, and wherever their light fell, the worlds bloomed.",
                },
            },
            new Slide
            {
                image = Art("slide2_hollow"),
                panels = new[] { new Panel { image = Art("warden"), name = "THE HOLLOW WARDEN", title = "Keeper of the Star-Heart", line = 0, at = new Vector2(0.73f, 0.42f), tilt = -4f, accent = new Color(0.75f, 0.5f, 1f) } },
                placeholderTop = new Color(0.12f, 0.06f, 0.22f), placeholderBottom = new Color(0.01f, 0.0f, 0.03f),
                zoomFrom = 1.0f, zoomTo = 1.2f, panFrom = new Vector2(-0.4f, 0f), panTo = new Vector2(0.3f, 0.05f),
                lines = new[]
                {
                    "Then the Hollow went dark. Its guardian, the Warden, locked the Heart away, so tightly that not even the light could reach it.",
                    "The Cores were stolen. One by one, the worlds began to wilt.",
                },
            },
            new Slide
            {
                image = Art("slide3_cinder"), stamp = "", 
                panels = new[]
                {
                    new Panel { image = Art("corvus"), name = "CORVUS", title = "The Wanderer Who Came Back Alone", line = 0, at = new Vector2(0.25f, 0.42f), tilt = 4f, accent = new Color(1f, 0.78f, 0.25f) },
                    new Panel { image = Art("obsidian"), name = "SENSEI OBSIDIAN", title = "Master of Cinder-4", line = 1, at = new Vector2(0.75f, 0.42f), tilt = -4f, accent = new Color(1f, 0.5f, 0.2f) },
                },
                placeholderTop = new Color(0.55f, 0.3f, 0.2f), placeholderBottom = new Color(0.12f, 0.04f, 0.03f),
                zoomFrom = 1.35f, zoomTo = 1.45f, panFrom = new Vector2(1f, 0.1f), panTo = new Vector2(1f, 0.3f),   // Keeps the bright wall at the left out of frame.
                lines = new[]
                {
                    "One wanderer stood against the dark. CORVUS, a warrior who once flew into the Hollow to face the Warden...",
                    "...and came back alone. On the burning world of Cinder-4, the old master SENSEI OBSIDIAN still keeps the fighting ways alive.",
                },
            },
            new Slide
            {
                image = Art("slide4_marsh"),
                panels = new[] { new Panel { image = Art("lumen"), name = "LUMEN THE MOTH", title = "Follower of Every Light", line = 1, at = new Vector2(0.73f, 0.42f), tilt = -4f, accent = new Color(0.8f, 0.7f, 1f) } },
                placeholderTop = new Color(0.1f, 0.35f, 0.3f), placeholderBottom = new Color(0.02f, 0.07f, 0.06f),
                zoomFrom = 1.0f, zoomTo = 1.15f, panFrom = new Vector2(-0.2f, -0.3f), panTo = new Vector2(0.2f, 0.2f),
                lines = new[]
                {
                    "On the swamp world of Glimmermarsh, bandits crept in by night and stole the village's lanterns.",
                    "Without them, the fen falls dark. LUMEN THE MOTH, who follows every light, flutters lost through the reeds.",
                },
            },
            new Slide
            {
                image = Art("slide5_title"), stamp = "BLOOM BEYOND", stampSub = "LET THE ADVENTURE BEGIN!", stampLine = 1,
                panels = new[] { new Panel { image = Art("botanist"), name = "THE BOTANIST", title = "A Seed of Hope", line = 0, at = new Vector2(0.26f, 0.42f), tilt = 4f, accent = new Color(0.4f, 1f, 0.75f) } },
                placeholderTop = new Color(0.35f, 0.6f, 0.4f), placeholderBottom = new Color(0.05f, 0.12f, 0.08f),
                zoomFrom = 1.2f, zoomTo = 1.0f, panFrom = new Vector2(0f, -0.2f), panTo = new Vector2(0f, 0.15f),
                lines = new[]
                {
                    "And far away, a small ship sets out. Aboard is a young BOTANIST with seeds in their pockets and a stubborn heart.",
                    "Find the lanterns. Win back the Cores. Make the worlds bloom again.",
                },
            },
        };
    }
}

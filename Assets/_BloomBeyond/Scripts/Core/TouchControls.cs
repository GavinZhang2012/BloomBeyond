using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.UI;

namespace BloomBeyond.Core
{
    /// <summary>The on-screen buttons (each stands in for a keyboard key; see InputHelper).</summary>
    public enum TouchButton { Jump, Attack, Ki, Heavy, Dash, Aura, Ultimate, Nectar, Interact, Sprint, Pause, Retry, Continue, Count }

    /// <summary>
    /// Mobile controls, drawn over the game (IMGUI, like the HUD). InputHelper ORs these into the keyboard keys, so
    /// every system that reads input works on a phone with no changes.
    ///
    ///   Left side     a floating joystick: put a thumb down anywhere there and drag (= WASD / arrows)
    ///   Right side    the buttons for whatever you're doing:
    ///                   side-view fights   J (big), Jump, K, L, Dash, Charge (I), Supernova (;), Nectar (H)
    ///                   3D planets         Jump, Sprint, and drag the empty right side to look around
    ///                   galaxy map         (just the joystick)
    ///                 E appears whenever there's something to use (the HUD prompt), R / E / Menu on the
    ///                 knocked-out and victory banners. Locked moves stay hidden. (Story scenes have their own SKIP.)
    ///   Top right     pause (= Esc)
    ///   Anywhere else a tap = Confirm (advances dialogue and story pages). Menus are tapped directly (shop: tap to
    ///                 look, tap again to buy), and any menu Esc would close gets a BACK button.
    ///
    /// On by itself on phones and tablets. Elsewhere: start the game with -touch (the mouse then acts as one finger,
    /// for testing on a PC), or set BB_TOUCH=1. Tests can drive it with Inject().
    /// </summary>
    [DefaultExecutionOrder(-10000)]   // Reads the touches before anything reads InputHelper this frame.
    public class TouchControls : MonoBehaviour
    {
        public static bool Enabled { get; private set; }
        public static TouchControls Instance { get; private set; }

        /// <summary>The joystick, -1..1 on each axis (0 when no thumb is on it).</summary>
        public static Vector2 Stick { get; private set; }
        /// <summary>Camera look this frame from dragging the empty right side (3D planets), in mouse-axis units.</summary>
        public static Vector2 Look { get; private set; }

        public static bool Held(TouchButton b) => Enabled && held[(int)b];
        public static bool Down(TouchButton b) => Enabled && downFrame[(int)b] == Time.frameCount;
        /// <summary>A tap that wasn't on a control (advances dialogue and story pages).</summary>
        public static bool Tapped => Enabled && tapFrame == Time.frameCount;

        private enum Mode { None, Fight, Explore, Ship }
        private struct Finger { public int Id; public Vector2 Pos; public TouchPhase Phase; }

        private static readonly bool[] held = new bool[(int)TouchButton.Count];
        private static readonly int[] downFrame = new int[(int)TouchButton.Count];
        private static int tapFrame = -1;
        private static readonly List<Finger> injected = new List<Finger>();

        private readonly Dictionary<int, TouchButton> fingerButton = new Dictionary<int, TouchButton>();
        private int stickFinger = -1, lookFinger = -1;
        private Vector2 stickOrigin, stickPos, lookLast;
        private readonly Dictionary<TouchButton, (Vector2 c, float r, string label)> layout = new Dictionary<TouchButton, (Vector2, float, string)>();
        private Mode mode;
        private float s = 1f;
        private Texture2D disc, ring;
        private Object modeOwner;   // The player we found (re-checked when it goes away).
        private float modeCheck;

        /// <summary>Called once at startup by GameFlow: switches the touch controls on where they belong.</summary>
        public static void Init(GameObject host)
        {
            if (Instance != null) return;
            bool want = Application.isMobilePlatform || System.Environment.GetEnvironmentVariable("BB_TOUCH") == "1";
            foreach (string a in System.Environment.GetCommandLineArgs()) if (a == "-touch") want = true;
            Enabled = want;
            for (int i = 0; i < downFrame.Length; i++) downFrame[i] = -1;
            if (!want) return;
            Input.multiTouchEnabled = true;
            host.AddComponent<TouchControls>();
        }

        private static readonly (System.Text.RegularExpressions.Regex find, string put)[] rewords =
        {
            (new System.Text.RegularExpressions.Regex(@"\(WASD\)"), "(joystick)"),
            (new System.Text.RegularExpressions.Regex(@"\bWASD\b"), "the joystick"),
            (new System.Text.RegularExpressions.Regex(@"\bPress\b"), "Tap"),
            (new System.Text.RegularExpressions.Regex(@"\bpress\b"), "tap"),
            (new System.Text.RegularExpressions.Regex(@"\bW\s*\+\s*"), "Up+"),
            (new System.Text.RegularExpressions.Regex(@"\bShift\b"), "DASH"),
            (new System.Text.RegularExpressions.Regex(@"\bSpace\b"), "JUMP"),
            (new System.Text.RegularExpressions.Regex(@"\bEsc\b"), "II"),
        };

        /// <summary>
        /// Phones: story and tutorial text names keys ("Fly close (WASD) and press E", "Shift+J"); this swaps them for
        /// the on-screen buttons ("Fly close (joystick) and tap E", "DASH+J"). Unchanged when touch is off.
        /// </summary>
        public static string Reword(string text)
        {
            if (!Enabled || string.IsNullOrEmpty(text)) return text;
            foreach (var (find, put) in rewords) text = find.Replace(text, put);
            return text;
        }

        /// <summary>Tests: a finger at a screen point (pixels, bottom-left origin, like Input.touches) this frame.</summary>
        public static void Inject(int id, Vector2 screenPos, TouchPhase phase) =>
            injected.Add(new Finger { Id = 1000 + id, Pos = screenPos, Phase = phase });

        /// <summary>Tests: switch the controls on without a phone.</summary>
        public static void ForceEnable(GameObject host)
        {
            Enabled = true;
            if (Instance == null) host.AddComponent<TouchControls>();
        }

        /// <summary>Where a button is drawn right now (center in IMGUI pixels, top-left origin), for tests.</summary>
        public static bool TryGetButton(TouchButton b, out Vector2 center)
        {
            center = default;
            if (Instance == null || !Instance.layout.TryGetValue(b, out var l)) return false;
            center = l.c;
            return true;
        }

        private void Awake()
        {
            Instance = this;
            disc = MakeCircle(false);
            ring = MakeCircle(true);
        }

        private void OnDestroy()
        {
            if (Instance == this) { Instance = null; Enabled = false; }
        }

        private void Update()
        {
            s = Mathf.Max(0.6f, Screen.height / 1080f);
            UpdateMode();
            BuildLayout();
            Look = Vector2.zero;

            var fingers = new List<Finger>();
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                fingers.Add(new Finger { Id = t.fingerId, Pos = t.position, Phase = t.phase });
            }
            if (Input.touchCount == 0 && !Application.isMobilePlatform && Input.mousePresent)   // PC testing: the mouse is a finger.
            {
                if (Input.GetMouseButtonDown(0)) fingers.Add(new Finger { Id = -1, Pos = Input.mousePosition, Phase = TouchPhase.Began });
                else if (Input.GetMouseButton(0)) fingers.Add(new Finger { Id = -1, Pos = Input.mousePosition, Phase = TouchPhase.Moved });
                else if (Input.GetMouseButtonUp(0)) fingers.Add(new Finger { Id = -1, Pos = Input.mousePosition, Phase = TouchPhase.Ended });
            }
            fingers.AddRange(injected);
            injected.Clear();

            foreach (Finger f in fingers) Handle(f);

            for (int i = 0; i < held.Length; i++) held[i] = false;
            foreach (TouchButton b in fingerButton.Values) held[(int)b] = true;

            Vector2 drag = stickPos - stickOrigin;   // IMGUI y points down; the game wants up = +y.
            Stick = stickFinger != -1 ? Vector2.ClampMagnitude(new Vector2(drag.x, -drag.y) / (StickRadius * 0.8f), 1f) : Vector2.zero;
            if (Stick.magnitude < 0.18f) Stick = Vector2.zero;   // A small dead zone: resting a thumb doesn't walk.
        }

        private float StickRadius => 120f * s;

        private void Handle(Finger f)
        {
            Vector2 gui = new Vector2(f.Pos.x, Screen.height - f.Pos.y);   // IMGUI coordinates (y down).
            switch (f.Phase)
            {
                case TouchPhase.Began:
                    if (HitButton(gui, out TouchButton b))
                    {
                        fingerButton[f.Id] = b;
                        downFrame[(int)b] = Time.frameCount;
                    }
                    else if (Blocked) { }   // A menu is open: IMGUI takes the tap (menu items are buttons; BACK was handled above).
                    else if (mode != Mode.None && !Story && !Hud.BannerWaiting && gui.x < Screen.width * 0.45f && gui.y > Screen.height * 0.2f)
                    {
                        stickFinger = f.Id;
                        stickOrigin = stickPos = gui;
                    }
                    else if (mode == Mode.Explore && !Story && gui.x >= Screen.width * 0.45f)   // (During story a tap is a tap.)
                    {
                        lookFinger = f.Id;
                        lookLast = gui;
                    }
                    else tapFrame = Time.frameCount;
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (f.Id == stickFinger)
                    {
                        stickPos = gui;
                        Vector2 d = stickPos - stickOrigin;
                        if (d.magnitude > StickRadius) stickOrigin = stickPos - d.normalized * StickRadius;   // Floating: the base follows the thumb.
                    }
                    else if (f.Id == lookFinger)
                    {
                        Vector2 d = gui - lookLast;
                        lookLast = gui;
                        Look += new Vector2(d.x, -d.y) * (0.12f / s);   // About what the mouse axes give for the same move.
                    }
                    break;

                default:   // Ended / Canceled
                    fingerButton.Remove(f.Id);
                    if (f.Id == stickFinger) stickFinger = -1;
                    if (f.Id == lookFinger) lookFinger = -1;
                    break;
            }
        }

        private bool HitButton(Vector2 gui, out TouchButton hit)
        {
            hit = TouchButton.Count;
            float best = float.MaxValue;
            foreach (var kv in layout)
            {
                float d = Vector2.Distance(gui, kv.Value.c);
                if (d <= kv.Value.r * 1.15f && d < best) { best = d; hit = kv.Key; }   // A little bigger than drawn: easy to hit.
            }
            return hit != TouchButton.Count;
        }

        // ---------------- What's on screen ----------------

        private void UpdateMode()
        {
            if (modeOwner != null && Time.unscaledTime < modeCheck) return;
            modeCheck = Time.unscaledTime + 0.5f;
            Object p;
            if ((p = FindAnyObjectByType<Combat.PlayerController2D>()) != null) mode = Mode.Fight;
            else if ((p = FindAnyObjectByType<Explore.ExplorePlayer>()) != null) mode = Mode.Explore;
            else if ((p = FindAnyObjectByType<Galaxy.ShipController>()) != null) mode = Mode.Ship;
            else mode = Mode.None;
            modeOwner = p;
        }

        private bool Blocked => Hud.MenuOpen;
        /// <summary>A full-screen story moment (cutscene, chapter card, intro video): no controls, SKIP is its own button.</summary>
        private static bool StoryScene => Hud.Cinematic || BloomBeyond.Story.StoryChapters.Playing || CutscenePlayer.Playing;
        private static bool Story => StoryScene || Dialogue.Active;

        private void BuildLayout()
        {
            layout.Clear();
            float W = Screen.width, H = Screen.height;
            void Add(TouchButton b, float x, float y, float r, string label) => layout[b] = (new Vector2(W - x * s, y < 0 ? H + y * s : y * s), r * s, label);
            if (Blocked)   // Menu items are tapped directly; a menu that Esc closes (pause, shop, settings) gets a BACK button.
            {
                if (Hud.MenuCancellable) Add(TouchButton.Pause, 100f, 64f, 50f, "BACK");
                return;
            }

            Add(TouchButton.Pause, 70f, 70f, 46f, "II");

            string sub = Hud.BannerSubtitle;
            if (!string.IsNullOrEmpty(sub) && Hud.BannerWaiting)   // "Press R to try again · Esc for the menu" and friends.
            {
                if (sub.Contains("R to")) layout[TouchButton.Retry] = (new Vector2(W / 2f - 170f * s, H - 150f * s), 80f * s, "R");
                if (sub.Contains("E to")) layout[TouchButton.Continue] = (new Vector2(W / 2f + 170f * s, H - 150f * s), 80f * s, "E");
                return;
            }
            if (StoryScene) { layout.Clear(); return; }   // Story scenes draw their own SKIP button (tappable); a tap elsewhere = Confirm.
            if (Story) return;

            if (Hud.PromptShowing) Add(TouchButton.Interact, mode == Mode.Fight ? 620f : 330f, -150f, 72f, "E");

            switch (mode)
            {
                case Mode.Fight:
                    if (PlayerSkills.NoMovesYet) { Add(TouchButton.Jump, 150f, -170f, 95f, "JUMP"); break; }
                    Add(TouchButton.Attack, 300f, -200f, 104f, "J");
                    Add(TouchButton.Jump, 120f, -140f, 84f, "JUMP");
                    if (PlayerSkills.Has(Skill.KiBlast)) Add(TouchButton.Ki, 480f, -120f, 68f, "K");
                    if (PlayerSkills.Has(Skill.Heavy)) Add(TouchButton.Heavy, 450f, -330f, 68f, "L");
                    if (PlayerSkills.Has(Skill.Dash)) Add(TouchButton.Dash, 270f, -410f, 66f, "DASH");
                    if (PlayerSkills.CanCharge) Add(TouchButton.Aura, 105f, -330f, 60f, "I");
                    if (PlayerSkills.Has(Skill.Ultimate)) Add(TouchButton.Ultimate, 110f, -500f, 60f, ";");
                    if (GameFlow.Instance != null && GameFlow.Instance.Data.nectars > 0 && FindAnyObjectByType<Combat.ShopPerks>() != null)
                        Add(TouchButton.Nectar, 640f, -320f, 54f, "H");
                    break;
                case Mode.Explore:
                    Add(TouchButton.Jump, 150f, -170f, 95f, "JUMP");
                    Add(TouchButton.Sprint, 150f, -390f, 70f, "RUN");
                    break;
            }
        }

        // ---------------- Drawing ----------------

        private void OnGUI()
        {
            GUI.depth = -500;   // Over the HUD, under the intro video.
            if (Event.current.type != EventType.Repaint) return;

            if (stickFinger != -1)
            {
                Circle(stickOrigin, StickRadius, new Color(1f, 1f, 1f, 0.16f), ring);
                Circle(stickOrigin + (stickPos - stickOrigin).normalized * Mathf.Min((stickPos - stickOrigin).magnitude, StickRadius), 52f * s, new Color(1f, 1f, 1f, 0.4f), disc);
            }
            else if (mode != Mode.None && !Blocked && !Story && !Hud.BannerWaiting)   // A hint of where the stick lives.
                Circle(new Vector2(230f * s, Screen.height - 230f * s), StickRadius, new Color(1f, 1f, 1f, 0.07f), ring);

            var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            foreach (var kv in layout)
            {
                var (c, r, text) = kv.Value;
                bool on = held[(int)kv.Key];
                Circle(c, r, on ? new Color(1f, 0.85f, 0.45f, 0.5f) : new Color(0.08f, 0.1f, 0.18f, 0.42f), disc);
                Circle(c, r, on ? new Color(1f, 0.9f, 0.6f, 0.9f) : new Color(1f, 1f, 1f, 0.45f), ring);

                float cd = Cooldown(kv.Key);   // Skills on cooldown fill dark from the top, like the HUD icons.
                if (cd > 0f)
                {
                    GUI.color = new Color(0f, 0f, 0f, 0.45f);
                    GUI.DrawTexture(new Rect(c.x - r * 0.7f, c.y - r * 0.7f, r * 1.4f, r * 1.4f * cd), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }

                label.fontSize = Mathf.RoundToInt((text.Length > 2 ? 0.32f : 0.55f) * r);
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.Label(new Rect(c.x - r + 2f, c.y - r + 2f, r * 2f, r * 2f), text, label);
                GUI.color = Color.white;
                GUI.Label(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), text, label);
            }
            GUI.color = Color.white;
        }

        private static float Cooldown(TouchButton b)
        {
            Skill? sk = b == TouchButton.Ki ? Skill.KiBlast : b == TouchButton.Heavy ? Skill.Heavy : b == TouchButton.Ultimate ? Skill.Ultimate : (Skill?)null;
            if (sk == null) return 0f;
            float len = PlayerSkills.CooldownLength(sk.Value);
            return len > 0f ? Mathf.Clamp01(PlayerSkills.CooldownLeft(sk.Value) / len) : 0f;
        }

        private static void Circle(Vector2 c, float r, Color col, Texture2D tex)
        {
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), tex);
            GUI.color = Color.white;
        }

        private static Texture2D MakeCircle(bool outline)
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = outline ? Mathf.Clamp01(1f - Mathf.Abs(d - 0.94f) / 0.05f) : Mathf.Clamp01((1f - d) * 40f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }
}

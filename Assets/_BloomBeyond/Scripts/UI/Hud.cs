using System;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Combat;
using BloomBeyond.Core;

namespace BloomBeyond.UI
{
    /// <summary>
    /// DEV HUD drawn with IMGUI (OnGUI): code-only UI that needs no setup, used until the real UI
    /// (UI Toolkit, with art) is designed. Lives on the persistent GameFlow object.
    ///
    /// Shows: player hearts, boss health bar, title banners, toasts, an interaction prompt,
    /// floating world labels, a controls hint, the objective + coin / star-shard counters,
    /// the dialogue box, an info panel, menus (title, pause, shop) and the scene-change fade.
    /// Any script can call the static methods, e.g. Hud.Toast("Hello!").
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
        public static readonly Color Mint = new Color(0.55f, 1f, 0.8f);
        public static readonly Color Coral = new Color(1f, 0.5f, 0.45f);
        public static readonly Color Lavender = new Color(0.82f, 0.75f, 1f);
        public static readonly Color Sky = new Color(0.6f, 0.82f, 1f);
        private static readonly Color Panel = new Color(0.025f, 0.05f, 0.085f, 0.84f);   // Deep teal-navy glass.
        private static readonly Color Edge = new Color(0.49f, 0.91f, 1f, 0.38f);    // Icy cyan (#7CE8FF) rim on every panel.
        private static readonly Color Ink = new Color(0.02f, 0.03f, 0.07f);         // Text outline color.

        // Fonts: Bahnschrift (clean, a little sci-fi) for titles, labels and keys; Segoe UI for reading text.
        // Both ship with Windows 10/11; each list falls back to the next font (and finally Arial) if one is missing.
        private static Font headFont, uiFont, bodyFont;
        private static float outline = 1.4f;

        public static Hud Instance { get; private set; }

        // Read by the touch controls (which buttons to show).
        public static string BannerSubtitle => Instance != null && Instance.bannerTitle != null ? Instance.bannerSub : null;
        /// <summary>A banner that stays up until the player picks (knocked out, victory): bannerEnd 0.</summary>
        public static bool BannerWaiting => Instance != null && Instance.bannerTitle != null && Instance.bannerEnd <= 0f;
        public static bool PromptShowing => Instance != null && !string.IsNullOrEmpty(Instance.prompt) && Time.unscaledTime <= Instance.promptUntil && Instance.dialogueLine == null && Instance.menu == null;

        private struct Toasty { public string Text; public Color Color; public float Start; }
        private readonly List<Toasty> toasts = new List<Toasty>();

        private Health player, boss;
        private BloomGauge gauge;
        private bool skillsRow;
        private string bossName;
        private float bossTrail = 1f;

        private string bannerTitle, bannerSub;
        private Color bannerColor = Color.white;
        private float bannerStart, bannerEnd;   // bannerEnd <= 0: stays until hidden.

        private string prompt;
        private float promptUntil;
        private string controls;
        private float controlsUntil;

        private string objective;
        private string pipLine;
        private float pipStart, pipUntil;
        private bool counters;
        private string info;

        private string dialogueSpeaker, dialogueLine;
        private Color dialogueColor = Color.white;
        private float dialogueStart;

        private float fadeAlpha = 1f, fadeTarget, fadeSpeed = 2f;

        private WorldLabel[] labels = new WorldLabel[0];
        private float labelRefresh;

        private GUIStyle text, big, small, center, smallCenter, wrap, title;
        private Texture2D rounded, heart, pixel;
        private float s = 1f;   // UI scale (1 at 1080p).

        // ---- Menu state ----
        private class MenuSpec
        {
            public string Title, Subtitle;
            public string[] Items;
            public bool[] Disabled;
            public Action<int> OnPick;
            public Action OnCancel;
            public int Selected;
            public int OpenedFrame;
            public bool BigTitle;
            // Shop layout (Wide): a price on the right of each row, dim rows, section headers, a details panel.
            public bool Wide;
            public string[] Prices, Details, Headers;
            public bool[] Dim;
        }
        private MenuSpec menu;
        private int pendingClick = -1;

        // ================= Public API =================

        /// <summary>Parts of the HUD a tutorial can point at.</summary>
        public enum Part { Hearts, Gauge, Skills }

        private bool pointing, pointAtSkill;
        private Part pointPart;
        private Skill pointSkill;
        private string pointCaption;
        private Rect heartsRect, gaugeRect, skillsRect;
        private readonly Dictionary<Skill, Rect> skillRects = new Dictionary<Skill, Rect>();

        /// <summary>A bouncing arrow (and a glowing outline) pointing at part of the HUD, until ClearPointer().</summary>
        public static void PointAt(Part part, string caption)
        {
            if (Instance == null) return;
            Instance.pointing = true;
            Instance.pointAtSkill = false;
            Instance.pointPart = part;
            Instance.pointCaption = caption;
        }

        /// <summary>Points at one move's box on the skill bar.</summary>
        public static void PointAtSkill(Skill skill, string caption)
        {
            if (Instance == null) return;
            Instance.pointing = true;
            Instance.pointAtSkill = true;
            Instance.pointSkill = skill;
            Instance.pointCaption = caption;
        }

        public static void ClearPointer()
        {
            if (Instance != null) Instance.pointing = false;
        }

        /// <summary>What the arrow points at right now (null = nothing), for the automated test.</summary>
        public static string PointerCaption => Instance != null && Instance.pointing ? Instance.pointCaption : null;

        public static void Toast(string message) => Toast(message, Color.white);

        public static void Toast(string message, Color color)
        {
            if (Instance == null) { Debug.Log(message); return; }
            Instance.toasts.Add(new Toasty { Text = message, Color = color, Start = Time.unscaledTime });
            if (Instance.toasts.Count > 5) Instance.toasts.RemoveAt(0);
        }

        /// <summary>Big centered title. seconds &lt;= 0 keeps it up until HideBanner().</summary>
        public static void Banner(string title, string subtitle, float seconds, Color color)
        {
            if (Instance == null) return;
            Instance.bannerTitle = title;
            Instance.bannerSub = TouchControls.Enabled && subtitle != null ? subtitle.Replace("Press ", "Tap ") : subtitle;   // Phones: the keys become on-screen buttons.
            Instance.bannerColor = color;
            Instance.bannerStart = Time.unscaledTime;
            Instance.bannerEnd = seconds > 0f ? Time.unscaledTime + seconds : 0f;
        }

        public static void HideBanner()
        {
            if (Instance != null) Instance.bannerTitle = null;
        }

        /// <summary>Hides the banner only if it's one that stays until hidden (timed banners are left alone).</summary>
        public static void HideStickyBanner()
        {
            if (Instance != null && Instance.bannerEnd <= 0f) Instance.bannerTitle = null;
        }

        /// <summary>Call every frame while it should show (it disappears on its own).</summary>
        public static void SetPrompt(string message)
        {
            if (Instance == null) return;
            Instance.prompt = message;
            Instance.promptUntil = Time.unscaledTime + 0.15f;
        }

        public static void ShowControls(string message, float seconds = 14f)
        {
            if (Instance == null) return;
            Instance.controls = message;
            Instance.controlsUntil = Time.unscaledTime + seconds;
        }

        /// <summary>The current goal, shown top-left (null hides it).</summary>
        public static void SetObjective(string message)
        {
            if (Instance != null) Instance.objective = message;
        }

        public static string CurrentObjective => Instance != null ? Instance.objective : null;

        /// <summary>A one-line comment from PIP (the ship AI) at the bottom-left. Doesn't stop the game.</summary>
        public static void Pip(string line, float seconds = 4f)
        {
            if (Instance == null) { Debug.Log("PIP: " + line); return; }
            Instance.pipLine = line;
            Instance.pipStart = Time.unscaledTime;
            Instance.pipUntil = Time.unscaledTime + seconds;
        }

        /// <summary>Shows the coin and star-shard counters (top-left, under the objective).</summary>
        public static void ShowCounters(bool show)
        {
            if (Instance != null) Instance.counters = show;
        }

        /// <summary>A multi-line info panel at the bottom-left (null hides it).</summary>
        public static void SetInfo(string message)
        {
            if (Instance != null) Instance.info = message;
        }

        public static void ShowDialogue(string speaker, string line, Color color)
        {
            if (Instance == null) return;
            Instance.dialogueSpeaker = speaker;
            Instance.dialogueLine = line;
            Instance.dialogueColor = color;
            Instance.dialogueStart = Time.unscaledTime;
        }

        public static void HideDialogue()
        {
            if (Instance != null) Instance.dialogueLine = null;
        }

        /// <summary>True while the dialogue line is still "typing" out.</summary>
        public static bool DialogueTyping => Instance != null && Instance.dialogueLine != null &&
                                             Instance.VisibleChars(Instance.dialogueLine) < Instance.dialogueLine.Length;

        /// <summary>Shows the whole current line at once (pressing E while it types).</summary>
        public static void FinishTyping()
        {
            if (Instance != null) Instance.dialogueStart = -100f;
        }

        public static bool MenuOpen => Instance != null && Instance.menu != null;
        /// <summary>The open menu can be backed out of (Esc): phones show a BACK button for it.</summary>
        /// <summary>A menu closed this frame (its key press is used up: Esc that backed out mustn't reopen the pause menu).</summary>
        public static bool MenuJustClosed => Instance != null && Instance.menuClosedFrame == Time.frameCount;
        private int menuClosedFrame = -1;
        public static bool MenuCancellable => Instance != null && Instance.menu != null && Instance.menu.OnCancel != null;

        /// <summary>Phones: keyboard hints in menu text ("W/S choose · E / Enter pick · Esc resume") become touch ones.</summary>
        private static string TouchText(string text)
        {
            if (!TouchControls.Enabled || string.IsNullOrEmpty(text)) return text;
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                if (lines[i].Contains("W/S") || lines[i].Contains("W / S")) lines[i] = "Tap to choose   ·   BACK to leave";
            return string.Join("\n", lines);
        }

        /// <summary>
        /// Opens a menu. W/S or arrows (or the mouse) choose, E / Enter / Space / click picks, Esc cancels.
        /// onPick gets the index of the chosen item. The menu closes itself before calling onPick.
        /// onCancel = null means Esc does nothing.
        /// </summary>
        public static void ShowMenu(string title, string subtitle, string[] items, Action<int> onPick, Action onCancel = null,
                                    int selected = 0, bool[] disabled = null, bool bigTitle = false)
        {
            if (Instance == null) return;
            Instance.menu = new MenuSpec
            {
                Title = title, Subtitle = TouchText(subtitle), Items = items, Disabled = disabled, OnPick = onPick, OnCancel = onCancel,
                Selected = Mathf.Clamp(selected, 0, items.Length - 1), OpenedFrame = Time.frameCount, BigTitle = bigTitle,
            };
            Instance.SkipDisabled(1);
            Instance.pendingClick = -1;
        }

        /// <summary>
        /// A shop-style menu: two columns. On the left, rows with a price on the right (dim = can't buy it right now,
        /// but you can still select it to read about it) and section headers (headers[i] shows above row i).
        /// On the right, a panel with the selected row's name and details[i].
        /// </summary>
        public static void ShowShopMenu(string title, string subtitle, string[] items, string[] prices, string[] details, string[] headers,
                                        bool[] dim, Action<int> onPick, Action onCancel, int selected = 0)
        {
            if (Instance == null) return;
            Instance.menu = new MenuSpec
            {
                Title = title, Subtitle = TouchText(subtitle), Items = items, OnPick = onPick, OnCancel = onCancel,
                Selected = Mathf.Clamp(selected, 0, items.Length - 1), OpenedFrame = Time.frameCount,
                Wide = true, Prices = prices, Details = details, Headers = headers, Dim = dim,
            };
            Instance.pendingClick = -1;
        }

        public static void CloseMenu()
        {
            if (Instance != null) Instance.menu = null;
        }

        public static void TrackPlayer(Health health)
        {
            if (Instance != null) Instance.player = health;
        }

        /// <summary>Shows the Bloom Gauge bar under the hearts (null hides it).</summary>
        public static void TrackGauge(BloomGauge bloomGauge)
        {
            if (Instance != null) Instance.gauge = bloomGauge;
        }

        /// <summary>Shows the J / K / L / Shift / I skill icons (locked ones dimmed) under the hearts.</summary>
        public static void ShowSkills(bool show)
        {
            if (Instance != null) Instance.skillsRow = show;
        }

        public static void TrackBoss(Health health, string displayName)
        {
            if (Instance == null) return;
            Instance.boss = health;
            Instance.bossName = displayName;
            Instance.bossTrail = 1f;
        }

        /// <summary>Fades the screen to black (1) or back (0) over 'seconds'.</summary>
        public static void FadeTo(float alpha, float seconds)
        {
            if (Instance == null) return;
            Instance.fadeTarget = alpha;
            Instance.fadeSpeed = 1f / Mathf.Max(0.05f, seconds);
        }

        /// <summary>Forget everything scene-specific (called on scene change).</summary>
        public static void ClearScene()
        {
            if (Instance == null) return;
            Instance.player = null;
            Instance.boss = null;
            Instance.gauge = null;
            Instance.skillsRow = false;
            Instance.bannerTitle = null;
            Instance.toasts.Clear();
            Instance.controls = null;
            Instance.objective = null;
            Instance.pipLine = null;
            Instance.counters = false;
            Instance.info = null;
            Instance.dialogueLine = null;
            Instance.menu = null;
            Instance.labels = new WorldLabel[0];
            Instance.pointing = false;
        }

        // ================= Lifecycle =================

        private void Awake()
        {
            Instance = this;
            FadeTo(0f, 0.8f);   // Start black and fade in.
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            fadeAlpha = Mathf.MoveTowards(fadeAlpha, fadeTarget, fadeSpeed * dt);
            if (boss != null) bossTrail = Mathf.MoveTowards(bossTrail, boss.Fraction, (bossTrail > boss.Fraction ? 0.35f : 5f) * dt);
            toasts.RemoveAll(t => Time.unscaledTime - t.Start > 4f);
            if (bannerTitle != null && bannerEnd > 0f && Time.unscaledTime > bannerEnd + 0.4f) bannerTitle = null;

            labelRefresh -= dt;
            if (labelRefresh <= 0f)
            {
                labelRefresh = 1f;
                labels = FindObjectsByType<WorldLabel>();
            }

            UpdateMenu();
        }

        private void UpdateMenu()
        {
            if (menu == null) return;
            if (menu.OpenedFrame == Time.frameCount) { pendingClick = -1; return; }   // Don't react to the key that opened it.

            if (InputHelper.UpPressed) { menu.Selected = (menu.Selected - 1 + menu.Items.Length) % menu.Items.Length; SkipDisabled(-1); Sfx.Play(SfxType.Select, 0.25f); }
            if (InputHelper.DownPressed) { menu.Selected = (menu.Selected + 1) % menu.Items.Length; SkipDisabled(1); Sfx.Play(SfxType.Select, 0.25f); }

            int pick = -1;
            if (pendingClick >= 0) { pick = pendingClick; pendingClick = -1; }
            else if (InputHelper.MenuConfirmPressed) pick = menu.Selected;

            if (pick >= 0)
            {
                if (menu.Disabled != null && pick < menu.Disabled.Length && menu.Disabled[pick]) { Sfx.Play(SfxType.Error, 0.4f); return; }
                MenuSpec m = menu;
                menu = null;
                menuClosedFrame = Time.frameCount;
                Sfx.Play(SfxType.Confirm, 0.4f);
                if (GameFlow.Instance != null) GameFlow.Instance.BlockInputThisFrame();
                m.OnPick?.Invoke(pick);
                return;
            }
            if (InputHelper.EscapePressed && menu.OnCancel != null)
            {
                MenuSpec m = menu;
                menu = null;
                menuClosedFrame = Time.frameCount;
                if (GameFlow.Instance != null) GameFlow.Instance.BlockInputThisFrame();
                m.OnCancel();
            }
        }

        private void SkipDisabled(int dir)
        {
            if (menu?.Disabled == null) return;
            for (int i = 0; i < menu.Items.Length; i++)
            {
                if (menu.Selected >= menu.Disabled.Length || !menu.Disabled[menu.Selected]) return;
                menu.Selected = (menu.Selected + dir + menu.Items.Length) % menu.Items.Length;
            }
        }

        // OnGUI can run several times per frame. Mostly drawing; clicks are queued for Update.
        private void OnGUI()
        {
            Setup();
            GUI.depth = 0;

            if (!Cinematic)
            {
                letterbox = 0f;
                DrawLabels();
                DrawHearts();
                DrawObjective();
                DrawBossBar();
                DrawToasts();
                DrawPrompt();
                DrawControls();
                DrawInfo();
                DrawPip();
            }
            else DrawLetterbox();
            DrawDialogue();
            DrawBanner();
            DrawMenu();
            DrawPointer();

            if (fadeAlpha > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, fadeAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), pixel);
                GUI.color = Color.white;
            }
        }

        // ================= Drawing =================

        /// <summary>
        /// A cutscene is playing (CutsceneDirector): gameplay widgets hide and black bars frame the shot.
        /// Dialogue, menus and fades still draw.
        /// </summary>
        public static bool Cinematic;
        private float letterbox;

        private void DrawLetterbox()
        {
            letterbox = Mathf.MoveTowards(letterbox, 1f, Time.unscaledDeltaTime * 4f);
            float h = Screen.height * 0.1f * letterbox;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, h), pixel);
            GUI.DrawTexture(new Rect(0, Screen.height - h, Screen.width, h), pixel);
            GUI.color = Color.white;
        }

        private float heartsBottom, controlsBottom;

        private void DrawHearts()
        {
            heartsBottom = 22f * s;
            if (player == null) return;
            // Chapter 2's Verdant Seeds add hearts: past 8 the row shrinks so it stays a tidy single row.
            float size = (player.Max > 8 ? 32f : 40f) * s, gap = (player.Max > 8 ? 6f : 8f) * s, pad = 14f * s;
            var panel = new Rect(24f * s, 22f * s, pad * 2 + player.Max * size + (player.Max - 1) * gap, size + pad * 2);
            heartsRect = panel;
            gaugeRect = skillsRect = Rect.zero;
            Frame(panel, Panel, Edge);
            for (int i = 0; i < player.Max; i++)
            {
                var r = new Rect(panel.x + pad + i * (size + gap), panel.y + pad, size, size);
                bool full = i < player.Current;
                if (full && i == player.Current - 1 && player.Current <= 1)   // Last heart pulses.
                {
                    float p = 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.08f;
                    r = Scale(r, p);
                }
                GUI.color = full ? Coral : new Color(1f, 1f, 1f, 0.15f);
                GUI.DrawTexture(r, heart);
            }
            GUI.color = Color.white;
            heartsBottom = panel.yMax + 10f * s;

            float width = Mathf.Max(panel.width, 360f * s);
            if (gauge != null) DrawGauge(new Rect(panel.x, heartsBottom - 4f * s, width, 34f * s));
            if (skillsRow) DrawSkills(panel.x);
        }

        /// <summary>The Bloom Gauge: a bar under the hearts. Dim below 25 (not enough for a K beam), pink above, gold and pulsing when full (I bursts).</summary>
        private void DrawGauge(Rect r)
        {
            gaugeRect = r;
            Box(r, Panel);
            var bar = new Rect(r.x + 12f * s, r.y + 9f * s, r.width - 24f * s, r.height - 18f * s);
            Box(bar, new Color(1f, 1f, 1f, 0.08f));
            float k = gauge.Fraction;
            Color fill = gauge.Ready ? Color.Lerp(Gold, Color.white, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f))
                       : gauge.CanFire ? new Color(1f, 0.55f, 0.85f) : new Color(0.6f, 0.5f, 0.75f, 0.8f);
            if (k > 0f) Box(new Rect(bar.x, bar.y, bar.width * k, bar.height), fill);
            if (BloomGauge.Capacity > BloomGauge.Max)   // Golden Seed Core: a thin reserve bar along the bottom (a second burst).
            {
                var reserve = new Rect(bar.x, bar.yMax - 4f * s, bar.width, 4f * s);
                Box(reserve, new Color(0f, 0f, 0f, 0.45f));
                float rk = gauge.ReserveFraction;
                if (rk > 0f) Box(new Rect(reserve.x, reserve.y, reserve.width * rk, reserve.height), rk >= 1f ? Color.Lerp(Gold, Color.white, 0.4f) : new Color(1f, 0.85f, 0.35f));
            }
            // A tick at 25: the least V needs.
            float tick = bar.x + bar.width * (BloomGauge.MinToFire / BloomGauge.Max);
            Box(new Rect(tick - 1f * s, bar.y - 3f * s, 2f * s, bar.height + 6f * s), new Color(1f, 1f, 1f, 0.5f));
            heartsBottom = r.yMax + 8f * s;
        }

        private readonly System.Collections.Generic.Dictionary<Skill, float> readyFlashUntil = new System.Collections.Generic.Dictionary<Skill, float>();
        private readonly System.Collections.Generic.Dictionary<Skill, bool> wasCooling = new System.Collections.Generic.Dictionary<Skill, bool>();

        /// <summary>
        /// One small box per move: its key, bright if unlocked, faded and crossed out if locked.
        /// Skills (K, L, ;) also show their cooldown: a dark curtain that shrinks as it recharges, the seconds
        /// left, and a quick flash when it's ready again. The ultimate (;) is gold and pulses while ready.
        /// </summary>
        private void DrawSkills(float x)
        {
            float y = heartsBottom;
            float h = 46f * s, gap = 6f * s;
            float now = Time.unscaledTime;
            for (int i = 0; i < PlayerSkills.All.Length; i++)
            {
                Skill skill = PlayerSkills.All[i];
                bool on = skill == Skill.Burst ? PlayerSkills.CanCharge : PlayerSkills.Has(skill);   // I lights up once you can charge.
                bool ult = skill == Skill.Ultimate;
                string key = PlayerSkills.Key(skill);
                float w = Mathf.Max((ult ? 64f : 56f) * s, smallCenter.CalcSize(new GUIContent(key)).x + 24f * s);
                var r = new Rect(x, y, w, h);
                x += w + gap;
                skillRects[skill] = r;
                skillsRect = i == 0 ? r : Rect.MinMaxRect(skillsRect.xMin, skillsRect.yMin, r.xMax, r.yMax);

                float left = on ? PlayerSkills.CooldownLeft(skill) : 0f;
                float length = PlayerSkills.CooldownLength(skill);
                bool cooling = left > 0.01f && length > 0f;
                wasCooling.TryGetValue(skill, out bool before);
                if (before && !cooling) readyFlashUntil[skill] = now + 0.35f;   // Just came off cooldown.
                wasCooling[skill] = cooling;

                Color bg = Panel;
                if (PlayerSkills.Has(Skill.Burst) && skill == Skill.Burst && gauge != null && gauge.Ready)   // I is ready to burst.
                    bg = Color.Lerp(new Color(0.45f, 0.15f, 0.35f, 0.85f), new Color(0.6f, 0.45f, 0.1f, 0.9f), 0.5f + 0.5f * Mathf.Sin(now * 8f));
                if (on && ult && !cooling)   // The ultimate is ready: a slow golden pulse.
                    bg = Color.Lerp(new Color(0.35f, 0.25f, 0.05f, 0.85f), new Color(0.65f, 0.48f, 0.1f, 0.92f), 0.5f + 0.5f * Mathf.Sin(now * 4f));
                if (!on) bg.a *= 0.45f;
                Box(r, bg);

                Color c = !on ? new Color(1f, 1f, 1f, 0.25f) : ult ? Gold : Mint;
                if (cooling)
                {
                    // The curtain covers the part still recharging (full when just used, gone when ready).
                    float k = Mathf.Clamp01(left / length);
                    Box(new Rect(r.x, r.y, r.width, r.height * k), new Color(0f, 0f, 0f, 0.6f));
                    c.a *= 0.35f;
                }
                if (cooling)
                {
                    // Key on top (faded), seconds left underneath.
                    string secs = left >= 10f ? Mathf.CeilToInt(left).ToString() : left.ToString("0.0");
                    Shadowed(new Rect(r.x, r.y - r.height * 0.18f, r.width, r.height * 0.7f), key, smallCenter, c);
                    Shadowed(new Rect(r.x, r.y + r.height * 0.42f, r.width, r.height * 0.58f), secs, smallCenter, Color.white);
                }
                else Shadowed(r, key, smallCenter, c);
                if (readyFlashUntil.TryGetValue(skill, out float flash) && now < flash)
                    Box(Grow(r, 3f * s * (flash - now) / 0.35f), new Color(1f, 1f, 1f, 0.5f * (flash - now) / 0.35f));
                if (!on) Box(new Rect(r.x + 10f * s, r.center.y - 1f * s, r.width - 20f * s, 2f * s), new Color(1f, 1f, 1f, 0.35f));   // Crossed out = locked.
            }
            heartsBottom = y + h + 10f * s;
        }

        /// <summary>The tutorial arrow: a glowing outline around the target and an arrow bobbing beside it, with a caption.</summary>
        private void DrawPointer()
        {
            if (!pointing || menu != null) return;
            Rect target;
            if (pointAtSkill) { if (!skillRects.TryGetValue(pointSkill, out target)) return; }
            else target = pointPart == Part.Hearts ? heartsRect : pointPart == Part.Gauge ? gaugeRect : skillsRect;
            if (target.width <= 0f || player == null) return;

            float now = Time.unscaledTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 6f);
            Color glow = new Color(Gold.r, Gold.g, Gold.b, 0.55f + 0.45f * pulse);
            Rect o = Grow(target, 5f * s);
            float t = 3f * s;
            GUI.color = glow;
            GUI.DrawTexture(new Rect(o.x, o.y, o.width, t), pixel);
            GUI.DrawTexture(new Rect(o.x, o.yMax - t, o.width, t), pixel);
            GUI.DrawTexture(new Rect(o.x, o.y, t, o.height), pixel);
            GUI.DrawTexture(new Rect(o.xMax - t, o.y, t, o.height), pixel);

            // The arrow sits to the right of the target and points left at it.
            float tipX = o.xMax + 10f * s + 10f * s * (0.5f + 0.5f * Mathf.Sin(now * 5f));
            float cy = target.center.y, thick = 9f * s, shaft = 56f * s, head = 26f * s;
            GUI.color = Gold;
            GUI.DrawTexture(new Rect(tipX + 6f * s, cy - thick / 2f, shaft, thick), pixel);
            Matrix4x4 m = GUI.matrix;
            GUIUtility.RotateAroundPivot(-40f, new Vector2(tipX, cy));
            GUI.DrawTexture(new Rect(tipX, cy - thick / 2f, head, thick), pixel);
            GUI.matrix = m;
            GUIUtility.RotateAroundPivot(40f, new Vector2(tipX, cy));
            GUI.DrawTexture(new Rect(tipX, cy - thick / 2f, head, thick), pixel);
            GUI.matrix = m;
            GUI.color = Color.white;

            if (string.IsNullOrEmpty(pointCaption)) return;
            Vector2 size = small.CalcSize(new GUIContent(pointCaption));
            var cap = new Rect(tipX + shaft + 16f * s, cy - 20f * s, size.x + 32f * s, 40f * s);
            Box(cap, new Color(0.1f, 0.08f, 0.02f, 0.92f));
            Shadowed(new Rect(cap.x + 16f * s, cap.y, cap.width, cap.height), pointCaption, small, Gold);
        }

        private void DrawObjective()
        {
            float y = heartsBottom;
            if (!string.IsNullOrEmpty(objective))
            {
                float w = Mathf.Max(small.CalcSize(new GUIContent(objective)).x, 200f * s) + 40f * s;
                var r = new Rect(24f * s, y, w, 44f * s);
                Frame(r, Panel, new Color(Gold.r, Gold.g, Gold.b, 0.3f));
                Box(new Rect(r.x + 8f * s, r.y + 10f * s, 4f * s, r.height - 20f * s), Gold);
                Shadowed(new Rect(r.x + 22f * s, r.y, r.width, r.height), objective, small, Gold);
                y = r.yMax + 8f * s;
            }
            if (counters && GameFlow.Instance != null)
            {
                SaveData d = GameFlow.Instance.Data;
                string line = $"Coins {d.coins}      Star-shards {d.starShards}/{Levels.TotalShards}";
                if (skillsRow)   // In fights: the supplies you're carrying from the Bloom Station.
                {
                    string supplies = Shop.SuppliesLine();
                    if (supplies.Length > 0) line += "      " + supplies;
                }
                float w = small.CalcSize(new GUIContent(line)).x + 40f * s;
                var r = new Rect(24f * s, y, w, 40f * s);
                Frame(r, Panel, Edge);
                Shadowed(new Rect(r.x + 20f * s, r.y, r.width, r.height), line, small, Color.white);
            }
        }

        private void DrawInfo()
        {
            if (string.IsNullOrEmpty(info) || dialogueLine != null) return;   // The dialogue box covers that corner.
            float w = 520f * s;
            float h = wrap.CalcHeight(new GUIContent(info), w - 40f * s) + 30f * s;
            var r = new Rect(24f * s, Screen.height - h - 24f * s, w, h);
            Frame(r, Panel, Edge);
            Shadowed(new Rect(r.x + 20f * s, r.y + 15f * s, w - 40f * s, h - 30f * s), info, wrap, Color.white);
        }

        /// <summary>PIP's one-liner: a small sky-blue box at the bottom-left that slides in and fades out.</summary>
        private void DrawPip()
        {
            if (string.IsNullOrEmpty(pipLine) || Time.unscaledTime > pipUntil || dialogueLine != null) return;
            float a = Mathf.Clamp01((Time.unscaledTime - pipStart) / 0.2f) * Mathf.Clamp01((pipUntil - Time.unscaledTime) / 0.5f);
            string text = "PIP:  " + pipLine;
            float w = Mathf.Min(small.CalcSize(new GUIContent(text)).x + 40f * s, Screen.width - 48f * s);
            float bottom = boss != null ? 110f * s : 28f * s;   // Above the boss bar when there is one.
            var r = new Rect(24f * s - (1f - a) * 30f * s, Screen.height - bottom - 48f * s, w, 48f * s);
            Frame(r, new Color(Panel.r, Panel.g, Panel.b, Panel.a * a), new Color(Sky.r, Sky.g, Sky.b, 0.4f * a));
            Shadowed(new Rect(r.x + 20f * s, r.y, r.width - 30f * s, r.height), text, small, new Color(Sky.r, Sky.g, Sky.b, a));
        }

        private void DrawBossBar()
        {
            if (boss == null || (boss.IsDead && bossTrail <= 0.001f)) return;
            float w = Mathf.Min(Screen.width * 0.6f, 900f * s), h = 18f * s;
            var bar = new Rect((Screen.width - w) / 2f, Screen.height - 64f * s, w, h);

            Shadowed(new Rect(bar.x, bar.y - 38f * s, w, 32f * s), bossName.ToUpperInvariant(), nameStyle, Color.white);
            Frame(Grow(bar, 6f * s), Panel, new Color(Coral.r, Coral.g, Coral.b, 0.35f));
            Box(bar, new Color(1f, 1f, 1f, 0.08f));
            if (bossTrail > 0f) Box(new Rect(bar.x, bar.y, w * bossTrail, h), new Color(1f, 0.95f, 0.85f, 0.85f));
            if (boss.Fraction > 0f) Box(new Rect(bar.x, bar.y, w * boss.Fraction, h), Color.Lerp(Coral, Gold, boss.Fraction));
        }

        private void DrawBanner()
        {
            if (string.IsNullOrEmpty(bannerTitle)) return;
            float age = Time.unscaledTime - bannerStart;
            float a = Mathf.Clamp01(age / 0.3f);
            if (bannerEnd > 0f) a *= Mathf.Clamp01((bannerEnd + 0.4f - Time.unscaledTime) / 0.4f);
            if (a <= 0f) return;

            // The strip grows to fit the subtitle (win banners can have 3+ lines: unlock, new move, buttons).
            float textWidth = Screen.width - 80f * s;
            float titleH = Mathf.Max(70f * s, big.CalcHeight(new GUIContent(bannerTitle), textWidth));
            float subH = string.IsNullOrEmpty(bannerSub) ? 0f : center.CalcHeight(new GUIContent(bannerSub), textWidth) + 8f * s;
            float h = Mathf.Max(170f * s, 22f * s + titleH + 4f * s + subH + 22f * s);
            float y = Mathf.Max(8f * s, Screen.height * 0.24f - h / 2f);
            float slide = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.35f))) * 30f * s;
            GUI.color = new Color(0.01f, 0.015f, 0.04f, 0.62f * a);
            GUI.DrawTexture(new Rect(0, y, Screen.width, h), pixel);
            // Thin glowing lines along the strip's edges, in the banner's color, that sweep out from the middle.
            float lineW = Screen.width * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.45f));
            GUI.color = new Color(bannerColor.r, bannerColor.g, bannerColor.b, 0.75f * a);
            GUI.DrawTexture(new Rect((Screen.width - lineW) / 2f, y, lineW, 2f * s), pixel);
            GUI.DrawTexture(new Rect((Screen.width - lineW) / 2f, y + h - 2f * s, lineW, 2f * s), pixel);

            Color c = bannerColor;
            c.a = a;
            Shadowed(new Rect(40f * s, y + 22f * s + slide, textWidth, titleH), bannerTitle, big, c);
            if (subH > 0f)
                Shadowed(new Rect(40f * s, y + 26f * s + titleH + slide, textWidth, subH), bannerSub, center, new Color(1f, 1f, 1f, a));
            GUI.color = Color.white;
        }

        private void DrawToasts()
        {
            float y = Mathf.Max(74f * s, controlsBottom + 8f * s);   // Below the controls hint.
            foreach (Toasty t in toasts)
            {
                float age = Time.unscaledTime - t.Start;
                float a = Mathf.Clamp01(age / 0.2f) * Mathf.Clamp01((4f - age) / 0.6f);
                var size = small.CalcSize(new GUIContent(t.Text));
                float drop = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.25f))) * 10f * s;   // Slides down into place.
                var r = new Rect((Screen.width - size.x) / 2f - 26f * s, y - drop, size.x + 52f * s, 42f * s);
                Color c = t.Color;
                Frame(r, new Color(Panel.r, Panel.g, Panel.b, Panel.a * a), new Color(c.r, c.g, c.b, 0.35f * a));
                Box(new Rect(r.x + 8f * s, r.y + 9f * s, 4f * s, r.height - 18f * s), new Color(c.r, c.g, c.b, 0.9f * a));
                c.a = a;
                Shadowed(new Rect(r.x + 8f * s, r.y, r.width - 8f * s, r.height), t.Text, smallCenter, c);
                y += 50f * s;
            }
        }

        private void DrawPrompt()
        {
            if (string.IsNullOrEmpty(prompt) || Time.unscaledTime > promptUntil || dialogueLine != null || menu != null) return;
            // "[E] Talk to Elder Ribbit": the key becomes a keycap, the action reads beside it.
            bool hasKey = SplitKey(prompt, out string key, out string rest);
            string label = hasKey ? rest : prompt;
            float keyW = hasKey ? Mathf.Max(34f * s, keyStyle.CalcSize(new GUIContent(key)).x + 18f * s) + 14f * s : 0f;
            var size = text.CalcSize(new GUIContent(label));
            float w = keyW + size.x + 48f * s;
            var r = new Rect((Screen.width - w) / 2f, Screen.height * 0.72f, w, 54f * s);
            Frame(r, Panel, Edge);
            float x = r.x + 20f * s;
            if (hasKey) x += Keycap(x, r.center.y - 1f * s, key) + 14f * s;
            Shadowed(new Rect(x, r.y, size.x + 8f * s, r.height), label, text, Color.white);
        }

        private void DrawControls()
        {
            controlsBottom = 0f;
            if (TouchControls.Enabled) return;   // Phones: the buttons are on screen, no key list.
            if (string.IsNullOrEmpty(controls) || Time.unscaledTime > controlsUntil) return;
            float a = Mathf.Clamp01((controlsUntil - Time.unscaledTime) / 1f);
            var size = small.CalcSize(new GUIContent(controls));
            var r = new Rect(Screen.width - size.x - 56f * s, 30f * s, size.x + 32f * s, Mathf.Max(40f * s, size.y + 14f * s));   // Top-right; grows for 2 lines.
            controlsBottom = r.yMax;
            Frame(r, new Color(Panel.r, Panel.g, Panel.b, Panel.a * a), new Color(Edge.r, Edge.g, Edge.b, Edge.a * a));
            Shadowed(new Rect(r.x + 16f * s, r.y, r.width, r.height), controls, small, new Color(1f, 1f, 1f, 0.88f * a));
        }

        private int VisibleChars(string line) => Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime - dialogueStart) * 60f), 0, line.Length);

        private void DrawDialogue()
        {
            if (string.IsNullOrEmpty(dialogueLine) || menu != null) return;
            float w = Mathf.Min(Screen.width - 80f * s, 1100f * s), h = 176f * s;
            var r = new Rect((Screen.width - w) / 2f, Screen.height - h - 36f * s, w, h);
            Color c = dialogueColor;
            Frame(r, new Color(Panel.r, Panel.g, Panel.b, 0.92f), new Color(c.r, c.g, c.b, 0.45f));
            Box(new Rect(r.x + 10f * s, r.y + 18f * s, 5f * s, r.height - 36f * s), new Color(c.r, c.g, c.b, 0.85f));   // Accent bar.

            // The speaker's nameplate: a tab sitting on the box's top edge, in their color.
            if (!string.IsNullOrEmpty(dialogueSpeaker))
            {
                float nw = nameStyle.CalcSize(new GUIContent(dialogueSpeaker)).x + 44f * s;
                var plate = new Rect(r.x + 30f * s, r.y - 24f * s, nw, 46f * s);
                Frame(plate, new Color(c.r * 0.22f + 0.03f, c.g * 0.22f + 0.03f, c.b * 0.22f + 0.06f, 0.97f), new Color(c.r, c.g, c.b, 0.85f));
                Shadowed(new Rect(plate.x + 22f * s, plate.y, plate.width, plate.height), dialogueSpeaker, nameStyle, c);
            }
            string shown = dialogueLine.Substring(0, VisibleChars(dialogueLine));
            Shadowed(new Rect(r.x + 36f * s, r.y + 38f * s, w - 80f * s, h - 56f * s), shown, wrap, new Color(0.96f, 0.97f, 1f));
            if (shown.Length == dialogueLine.Length)
            {
                // "Press E": a keycap bobbing gently in the corner.
                float bob = Mathf.Sin(Time.unscaledTime * 4f) * 3f * s;
                Keycap(r.xMax - 64f * s, r.yMax - 30f * s + bob, "E", 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f));
            }
        }

        private void DrawMenu()
        {
            if (menu == null) return;
            GUI.color = new Color(0f, 0f, 0f, menu.Wide ? 0.7f : 0.45f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), pixel);
            GUI.color = Color.white;
            if (menu.Wide) { DrawShopMenu(); return; }

            float itemH = 54f * s, w = 620f * s;
            float titleH = menu.BigTitle ? 120f * s : 70f * s;
            float subH = string.IsNullOrEmpty(menu.Subtitle) ? 0f : wrap.CalcHeight(new GUIContent(menu.Subtitle), w - 60f * s) + 16f * s;
            float h = 40f * s + titleH + subH + menu.Items.Length * itemH + 30f * s;
            var r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f + (menu.BigTitle ? 80f * s : 0f), w, h);
            if (!menu.BigTitle) Frame(r, new Color(Panel.r, Panel.g, Panel.b, 0.94f), Edge);

            float y = r.y + 24f * s;
            if (menu.BigTitle)
            {
                var tr = new Rect(0, r.y - 150f * s, Screen.width, 160f * s);
                Shadowed(tr, menu.Title, title, Gold);
            }
            else Shadowed(new Rect(r.x, y, w, titleH), menu.Title, big, Gold);
            if (!menu.BigTitle) y += titleH;
            if (subH > 0f)
            {
                Shadowed(new Rect(r.x + 30f * s, y, w - 60f * s, subH), menu.Subtitle, wrapCenter, new Color(1f, 1f, 1f, 0.85f));
                y += subH;
            }

            Event e = Event.current;
            for (int i = 0; i < menu.Items.Length; i++)
            {
                var ir = new Rect(r.x + 50f * s, y + i * itemH, w - 100f * s, itemH - 8f * s);
                bool disabled = menu.Disabled != null && i < menu.Disabled.Length && menu.Disabled[i];
                bool hover = ir.Contains(e.mousePosition);
                if (hover && e.type == EventType.MouseMove && !disabled) menu.Selected = i;
                if (hover && e.type == EventType.MouseDown && e.button == 0) { pendingClick = i; e.Use(); }

                bool sel = i == menu.Selected;
                if (sel)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                    Frame(ir, new Color(1f, 0.8f, 0.35f, 0.16f + 0.06f * pulse), new Color(Gold.r, Gold.g, Gold.b, 0.55f));
                    Box(new Rect(ir.x + 8f * s, ir.y + 10f * s, 5f * s, ir.height - 20f * s), Gold);
                    Box(new Rect(ir.xMax - 13f * s, ir.y + 10f * s, 5f * s, ir.height - 20f * s), Gold);
                }
                else Box(ir, new Color(1f, 1f, 1f, 0.05f));
                Color c = disabled ? new Color(1f, 1f, 1f, 0.3f) : sel ? Gold : new Color(0.9f, 0.93f, 1f, 0.92f);
                Shadowed(ir, menu.Items[i], center, c);
            }
        }

        private void DrawShopMenu()
        {
            float rowH = 44f * s, headH = 36f * s, pad = 28f * s;
            float w = Mathf.Min(Screen.width - 40f * s, 1180f * s);
            float listW = w * 0.56f, detailW = w - listW - pad * 3f;
            float titleH = 64f * s;
            float subH = string.IsNullOrEmpty(menu.Subtitle) ? 0f : wrap.CalcHeight(new GUIContent(menu.Subtitle), w - pad * 2f) + 10f * s;
            int headers = 0;
            if (menu.Headers != null) foreach (string hdr in menu.Headers) if (!string.IsNullOrEmpty(hdr)) headers++;
            float listH = menu.Items.Length * rowH + headers * headH;
            float h = pad + titleH + subH + listH + pad;
            var r = new Rect((Screen.width - w) / 2f, Mathf.Max(10f * s, (Screen.height - h) / 2f), w, h);
            Frame(r, new Color(Panel.r, Panel.g, Panel.b, 0.97f), Edge);

            float y = r.y + pad * 0.6f;
            Shadowed(new Rect(r.x, y, w, titleH), menu.Title, big, Gold);
            y += titleH;
            if (subH > 0f)
            {
                var sub = new GUIStyle(wrap) { alignment = TextAnchor.UpperCenter };
                Shadowed(new Rect(r.x + pad, y, w - pad * 2f, subH), menu.Subtitle, sub, new Color(1f, 1f, 1f, 0.95f));
                y += subH;
            }

            // Left: the rows.
            Event e = Event.current;
            var nameStyle = new GUIStyle(text) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip };
            var priceStyle = new GUIStyle(text) { alignment = TextAnchor.MiddleRight, wordWrap = false };
            var headStyle = new GUIStyle(small) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            float lx = r.x + pad;
            for (int i = 0; i < menu.Items.Length; i++)
            {
                string hdr = menu.Headers != null && i < menu.Headers.Length ? menu.Headers[i] : null;
                if (!string.IsNullOrEmpty(hdr))
                {
                    Shadowed(new Rect(lx + 6f * s, y, listW, headH), hdr.ToUpper(), headStyle, Mint);
                    y += headH;
                }
                var ir = new Rect(lx, y, listW, rowH - 6f * s);
                y += rowH;
                bool hover = ir.Contains(e.mousePosition);
                if (hover && e.type == EventType.MouseMove) menu.Selected = i;
                if (hover && e.type == EventType.MouseDown && e.button == 0)
                {
                    if (TouchControls.Enabled && menu.Selected != i) menu.Selected = i;   // Phones: first tap shows it, second buys (no hover on a touchscreen).
                    else pendingClick = i;
                    e.Use();
                }
                bool sel = i == menu.Selected;
                bool dim = menu.Dim != null && i < menu.Dim.Length && menu.Dim[i];
                if (sel)
                {
                    Frame(ir, new Color(1f, 0.8f, 0.35f, 0.2f), new Color(Gold.r, Gold.g, Gold.b, 0.55f));
                    Box(new Rect(ir.x + 5f * s, ir.y + 8f * s, 4f * s, ir.height - 16f * s), Gold);
                }
                else Box(ir, new Color(1f, 1f, 1f, 0.06f));
                Color c = sel ? Gold : dim ? new Color(1f, 1f, 1f, 0.6f) : Color.white;
                string price = menu.Prices != null && i < menu.Prices.Length ? menu.Prices[i] : "";
                float priceW = string.IsNullOrEmpty(price) ? 0f : priceStyle.CalcSize(new GUIContent(price)).x + 16f * s;
                Shadowed(new Rect(ir.x + 14f * s, ir.y, ir.width - priceW - 20f * s, ir.height), menu.Items[i], nameStyle, c);
                if (priceW > 0f)
                    Shadowed(new Rect(ir.xMax - priceW - 10f * s, ir.y, priceW, ir.height), price, priceStyle, dim ? new Color(1f, 0.55f, 0.5f, 0.9f) : sel ? Gold : Mint);
            }

            // Right: details of the selected row.
            float dy = r.y + pad * 0.6f + titleH + subH;
            var dr = new Rect(lx + listW + pad, dy, detailW + pad, r.yMax - dy - pad);
            Box(dr, new Color(0f, 0f, 0f, 0.35f));
            int s0 = Mathf.Clamp(menu.Selected, 0, menu.Items.Length - 1);
            var dName = new GUIStyle(text) { fontSize = Mathf.RoundToInt(32 * s), wordWrap = true, alignment = TextAnchor.UpperLeft };
            string nm = menu.Items[s0];
            float nh = dName.CalcHeight(new GUIContent(nm), dr.width - pad * 2f);
            Shadowed(new Rect(dr.x + pad, dr.y + pad * 0.8f, dr.width - pad * 2f, nh), nm, dName, Gold);
            string detail = menu.Details != null && s0 < menu.Details.Length ? menu.Details[s0] : "";
            if (!string.IsNullOrEmpty(detail))
            {
                var dStyle = new GUIStyle(wrap) { fontSize = Mathf.RoundToInt(24 * s) };
                float dh = dStyle.CalcHeight(new GUIContent(detail), dr.width - pad * 2f);
                Shadowed(new Rect(dr.x + pad, dr.y + pad * 0.8f + nh + 14f * s, dr.width - pad * 2f, dh), detail, dStyle, Color.white);
            }
            Shadowed(new Rect(dr.x + pad, dr.yMax - 40f * s, dr.width - pad * 2f, 30f * s), TouchControls.Enabled ? "Tap an item to see it, tap again to buy      BACK  leave" : "W / S  choose      E  buy      Esc  leave", small, new Color(1f, 1f, 1f, 0.6f));
        }

        private BloomBeyond.Combat.PlayerController2D labelHero;
        private const float LabelLift = 0.7f;      // World units above the label's placed position.
        private const float LabelHideNear = 1.2f;  // Hero this close (sideways) = label dims to 25%.

        private void DrawLabels()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            // In the side-view fights, labels fade out while the hero stands right under them (mid-fight they'd
            // only cover the action) and come back when you step away.
            if (labelHero == null) labelHero = FindAnyObjectByType<BloomBeyond.Combat.PlayerController2D>();
            var hero = labelHero;
            foreach (WorldLabel label in labels)
            {
                if (label == null || !label.isActiveAndEnabled) continue;
                // Lifted a little above where it was placed, clear of the glowing mushroom caps.
                Vector3 p = label.transform.position + Vector3.up * LabelLift;
                if (Vector3.Distance(cam.transform.position, p) > label.MaxDistance) continue;
                Vector3 sp = cam.WorldToScreenPoint(p);
                if (sp.z < 0f) continue;
                // Fade out as it nears a screen edge, so no label is ever drawn cut in half ("IP", "ORLD 1-1").
                float half = smallCenter.CalcSize(new GUIContent(label.Text)).x / 2f;
                float room = Mathf.Min(Mathf.Min(sp.x - half, Screen.width - sp.x - half), Mathf.Min(sp.y - 16f * s, Screen.height - sp.y - 16f * s));
                float alpha = Mathf.Clamp01(room / (30f * s));
                if (hero != null)
                {
                    float near = Mathf.Abs(hero.transform.position.x - label.transform.position.x);
                    alpha *= Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(LabelHideNear, LabelHideNear + 1.5f, near));
                }
                if (alpha <= 0f) continue;
                float bw = Mathf.Max(600f * s, half * 2f + 24f);   // Wide enough that long labels never wrap onto themselves.
                var r = new Rect(sp.x - bw / 2f, Screen.height - sp.y - 16f * s, bw, 32f * s);
                // Dark see-through pill behind the text, so it reads over anything bright behind it.
                var pill = new Rect(sp.x - half - 14f * s, r.y + 2f * s, half * 2f + 28f * s, 28f * s);
                Frame(pill, new Color(0.03f, 0.04f, 0.08f, 0.68f * alpha), new Color(label.Color.r, label.Color.g, label.Color.b, 0.3f * alpha));
                Color c = label.Color;
                c.a *= alpha;
                Shadowed(r, label.Text, smallCenter, c);
            }
        }

        // ================= Helpers =================

        private GUIStyle wrapCenter, nameStyle, keyStyle;

        private void Setup()
        {
            s = Mathf.Max(0.6f, Screen.height / 1080f);
            if (pixel == null)
            {
                pixel = Texture2D.whiteTexture;
                rounded = MakeRounded(32, 12);
                heart = MakeHeart(64);
            }
            if (uiFont == null)
            {
                // Chakra Petch (SIL Open Font License, in Resources/Fonts): a crisp, squared-off sci-fi face.
                // Falls back to the Windows fonts if the files are ever missing.
                headFont = Resources.Load<Font>("Fonts/ChakraPetch-Bold") ?? Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift SemiBold", "Arial" }, 64);
                uiFont = Resources.Load<Font>("Fonts/ChakraPetch-SemiBold") ?? Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift SemiBold", "Arial" }, 32);
                bodyFont = Resources.Load<Font>("Fonts/ChakraPetch-Medium") ?? Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Semibold", "Arial" }, 32);
                fill = MakeGradient();
                text = null;
            }
            outline = Mathf.Max(1f, 1.4f * s);
            if (text == null || text.fontSize != Mathf.RoundToInt(26 * s))
            {
                // No synthetic bold anywhere: the fonts are already semibold (fake bold is what made the text look smeared).
                text = new GUIStyle(GUI.skin.label) { font = uiFont, fontSize = Mathf.RoundToInt(26 * s), fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleLeft, richText = false };
                small = new GUIStyle(text) { fontSize = Mathf.RoundToInt(20 * s) };
                smallCenter = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
                center = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                big = new GUIStyle(text) { font = headFont, fontSize = Mathf.RoundToInt(60 * s), alignment = TextAnchor.MiddleCenter, wordWrap = true };
                title = new GUIStyle(text) { font = headFont, fontSize = Mathf.RoundToInt(118 * s), alignment = TextAnchor.MiddleCenter };
                wrap = new GUIStyle(small) { font = bodyFont, fontSize = Mathf.RoundToInt(24 * s), wordWrap = true, alignment = TextAnchor.UpperLeft };
                wrapCenter = new GUIStyle(wrap) { alignment = TextAnchor.UpperCenter };
                nameStyle = new GUIStyle(text) { font = headFont, fontSize = Mathf.RoundToInt(27 * s), alignment = TextAnchor.MiddleLeft };
                keyStyle = new GUIStyle(text) { font = headFont, fontSize = Mathf.RoundToInt(20 * s), alignment = TextAnchor.MiddleCenter };
            }
        }

        private static Texture2D fill;

        private void Box(Rect r, Color c)
        {
            // A plain white texture with GPU-rounded corners. (Stretching a small pre-rounded texture turned every
            // panel into an ellipse: the corners stretched with the box.)
            float radius = Mathf.Min(6f * s, Mathf.Min(r.width, r.height) * 0.5f);
            GUI.color = Color.white;
            GUI.DrawTexture(r, pixel, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
        }

        /// <summary>
        /// Text with one clean, slightly soft drop shadow. (The old 8-way dark outline is what made letters look
        /// smudged and jagged: nine overlapping copies of every glyph.) Big titles get a faint colored glow too.
        /// </summary>
        private static void Shadowed(Rect r, string content, GUIStyle style, Color color)
        {
            if (string.IsNullOrEmpty(content)) return;
            if (Event.current.type == EventType.Repaint)
            {
                float o = Mathf.Max(1f, Mathf.Round(outline * (style.fontSize >= 44 ? 1.6f : 1f)));
                GUI.color = new Color(0f, 0.01f, 0.03f, color.a * 0.55f);
                GUI.Label(new Rect(r.x + o * 0.5f, r.y + o * 1.5f, r.width, r.height), content, style);
                GUI.color = new Color(0f, 0.01f, 0.03f, color.a * 0.25f);
                GUI.Label(new Rect(r.x + o, r.y + o * 2.5f, r.width, r.height), content, style);
                if (style.fontSize >= 44)
                {
                    GUI.color = new Color(color.r, color.g, color.b, color.a * 0.12f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                        GUI.Label(new Rect(r.x + Mathf.Cos(a) * o * 2f, r.y + Mathf.Sin(a) * o * 2f, r.width, r.height), content, style);
                    }
                }
            }
            GUI.color = color;
            GUI.Label(r, content, style);
            GUI.color = Color.white;
        }

        /// <summary>
        /// A sleek sci-fi panel: a soft drop shadow, a glassy gradient fill (lighter at the top), a hairline rim,
        /// bright corner brackets in the rim color and a thin highlight along the top edge.
        /// </summary>
        private void Frame(Rect r, Color fillColor, Color edge)
        {
            float a = fillColor.a;
            float radius = Mathf.Min(6f * s, Mathf.Min(r.width, r.height) * 0.5f);
            GUI.color = Color.white;
            // Shadow: three widening, fading layers read as a blur.
            for (int i = 1; i <= 3; i++)
            {
                Rect sh = Grow(new Rect(r.x, r.y + 4f * s, r.width, r.height), i * 2.5f * s);
                GUI.DrawTexture(sh, pixel, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0.02f, 0.13f * a), 0f, radius + i * 2.5f * s);
            }
            // Fill, then a glassy sheen over the top half (brightest at the top edge).
            GUI.DrawTexture(r, pixel, ScaleMode.StretchToFill, true, 0f, fillColor, 0f, radius);
            if (fill != null)
                GUI.DrawTexture(r, fill, ScaleMode.StretchToFill, true, 0f, new Color(edge.r, edge.g, edge.b, 0.16f * a), 0f, radius);
            // Hairline rim.
            float hair = Mathf.Max(1f, 1.2f * s);
            GUI.DrawTexture(r, pixel, ScaleMode.StretchToFill, true, 0f, new Color(edge.r, edge.g, edge.b, edge.a * 0.55f), hair, radius);
            // Corner brackets: short bright L-shapes hugging each corner.
            if (r.width > 40f * s && r.height > 26f * s)
            {
                float len = Mathf.Min(16f * s, r.width * 0.2f, r.height * 0.35f), th = Mathf.Max(1.5f, 2f * s);
                var c = new Color(Mathf.Min(1f, edge.r * 1.3f + 0.1f), Mathf.Min(1f, edge.g * 1.3f + 0.1f), Mathf.Min(1f, edge.b * 1.3f + 0.1f), Mathf.Min(1f, edge.a * 2f));
                GUI.color = c;
                float x0 = r.x - th * 0.5f, x1 = r.xMax - th * 0.5f, y0 = r.y - th * 0.5f, y1 = r.yMax - th * 0.5f;
                GUI.DrawTexture(new Rect(x0, y0, len, th), pixel); GUI.DrawTexture(new Rect(x0, y0, th, len), pixel);
                GUI.DrawTexture(new Rect(x1 - len + th, y0, len, th), pixel); GUI.DrawTexture(new Rect(x1, y0, th, len), pixel);
                GUI.DrawTexture(new Rect(x0, y1, len, th), pixel); GUI.DrawTexture(new Rect(x0, y1 - len + th, th, len), pixel);
                GUI.DrawTexture(new Rect(x1 - len + th, y1, len, th), pixel); GUI.DrawTexture(new Rect(x1, y1 - len + th, th, len), pixel);
                GUI.color = Color.white;
            }
            // Top highlight: a thin bright line fading out toward the ends.
            GUI.color = new Color(1f, 1f, 1f, 0.1f * a);
            GUI.DrawTexture(new Rect(r.x + radius + 6f * s, r.y + hair + 1f * s, r.width - radius * 2f - 12f * s, Mathf.Max(1f, s)), pixel);
            GUI.color = Color.white;
        }

        /// <summary>The panel sheen: white, fading from the top edge to nothing by the middle.</summary>
        private static Texture2D MakeGradient()
        {
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
            {
                float k = Mathf.Clamp01((y / 63f - 0.45f) / 0.55f);   // 0 below the middle, 1 at the top.
                tex.SetPixel(0, y, new Color(1f, 1f, 1f, k * k));
            }
            tex.Apply();
            return tex;
        }

        /// <summary>A keyboard key drawn as a little keycap. Returns its width.</summary>
        private float Keycap(float x, float centerY, string key, float alpha = 1f)
        {
            float h = 34f * s;
            float w = Mathf.Max(h, keyStyle.CalcSize(new GUIContent(key)).x + 18f * s);
            var r = new Rect(x, centerY - h / 2f, w, h);
            Box(new Rect(r.x, r.y + 3f * s, r.width, r.height), new Color(0.35f, 0.5f, 0.62f, 0.95f * alpha));
            Box(r, new Color(0.93f, 0.97f, 1f, 0.97f * alpha));
            GUI.color = new Color(Ink.r, Ink.g, Ink.b, alpha);
            GUI.Label(r, key, keyStyle);
            GUI.color = Color.white;
            return w;
        }

        /// <summary>"[E] Talk to Elder Ribbit" → the key and the rest, so the key can be drawn as a keycap.</summary>
        private static bool SplitKey(string line, out string key, out string rest)
        {
            key = rest = null;
            if (string.IsNullOrEmpty(line) || line[0] != '[') return false;
            int close = line.IndexOf(']');
            if (close < 2 || close > 12) return false;
            key = line.Substring(1, close - 1);
            rest = line.Substring(close + 1).TrimStart();
            return true;
        }

        private static Rect Grow(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + by * 2, r.height + by * 2);

        private static Rect Scale(Rect r, float k)
        {
            float w = r.width * k, h = r.height * k;
            return new Rect(r.center.x - w / 2f, r.center.y - h / 2f, w, h);
        }

        private static Texture2D MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        /// <summary>A heart drawn from the math curve (x² + y² − 1)³ − x²·y³ ≤ 0.</summary>
        private static Texture2D MakeHeart(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = 0f;
                for (int sy = 0; sy < 3; sy++)   // 3x3 samples per pixel for smooth edges.
                for (int sx = 0; sx < 3; sx++)
                {
                    float u = ((x + (sx + 0.5f) / 3f) / size - 0.5f) * 2.6f;
                    float v = ((y + (sy + 0.5f) / 3f) / size - 0.45f) * 2.6f;
                    float f = Mathf.Pow(u * u + v * v - 1f, 3f) - u * u * v * v * v;
                    if (f <= 0f) a += 1f / 9f;
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }
    }
}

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
        private static readonly Color Panel = new Color(0.05f, 0.06f, 0.12f, 0.72f);

        public static Hud Instance { get; private set; }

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
        }
        private MenuSpec menu;
        private int pendingClick = -1;

        // ================= Public API =================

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
            Instance.bannerSub = subtitle;
            Instance.bannerColor = color;
            Instance.bannerStart = Time.unscaledTime;
            Instance.bannerEnd = seconds > 0f ? Time.unscaledTime + seconds : 0f;
        }

        public static void HideBanner()
        {
            if (Instance != null) Instance.bannerTitle = null;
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
                Title = title, Subtitle = subtitle, Items = items, Disabled = disabled, OnPick = onPick, OnCancel = onCancel,
                Selected = Mathf.Clamp(selected, 0, items.Length - 1), OpenedFrame = Time.frameCount, BigTitle = bigTitle,
            };
            Instance.SkipDisabled(1);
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
                Sfx.Play(SfxType.Confirm, 0.4f);
                if (GameFlow.Instance != null) GameFlow.Instance.BlockInputThisFrame();
                m.OnPick?.Invoke(pick);
                return;
            }
            if (InputHelper.EscapePressed && menu.OnCancel != null)
            {
                MenuSpec m = menu;
                menu = null;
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

            DrawLabels();
            DrawHearts();
            DrawObjective();
            DrawBossBar();
            DrawToasts();
            DrawPrompt();
            DrawControls();
            DrawInfo();
            DrawPip();
            DrawDialogue();
            DrawBanner();
            DrawMenu();

            if (fadeAlpha > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, fadeAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), pixel);
                GUI.color = Color.white;
            }
        }

        // ================= Drawing =================

        private float heartsBottom, controlsBottom;

        private void DrawHearts()
        {
            heartsBottom = 22f * s;
            if (player == null) return;
            float size = 40f * s, gap = 8f * s, pad = 14f * s;
            var panel = new Rect(24f * s, 22f * s, pad * 2 + player.Max * size + (player.Max - 1) * gap, size + pad * 2);
            Box(panel, Panel);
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
            Box(r, Panel);
            var bar = new Rect(r.x + 12f * s, r.y + 9f * s, r.width - 24f * s, r.height - 18f * s);
            Box(bar, new Color(1f, 1f, 1f, 0.08f));
            float k = gauge.Fraction;
            Color fill = gauge.Full ? Color.Lerp(Gold, Color.white, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f))
                       : gauge.CanFire ? new Color(1f, 0.55f, 0.85f) : new Color(0.6f, 0.5f, 0.75f, 0.8f);
            if (k > 0f) Box(new Rect(bar.x, bar.y, bar.width * k, bar.height), fill);
            // A tick at 25: the least V needs.
            float tick = bar.x + bar.width * (BloomGauge.MinToFire / BloomGauge.Max);
            Box(new Rect(tick - 1f * s, bar.y - 3f * s, 2f * s, bar.height + 6f * s), new Color(1f, 1f, 1f, 0.5f));
            heartsBottom = r.yMax + 8f * s;
        }

        /// <summary>One small box per move: its key, bright if unlocked, faded if locked.</summary>
        private void DrawSkills(float x)
        {
            float y = heartsBottom;
            float h = 46f * s, gap = 6f * s;
            for (int i = 0; i < PlayerSkills.All.Length; i++)
            {
                Skill skill = PlayerSkills.All[i];
                bool on = PlayerSkills.Has(skill);
                float w = Mathf.Max(56f * s, smallCenter.CalcSize(new GUIContent(PlayerSkills.Key(skill))).x + 24f * s);
                var r = new Rect(x, y, w, h);
                x += w + gap;
                Color bg = Panel;
                if (on && skill == Skill.Burst && gauge != null && gauge.Full)   // I is ready to burst.
                    bg = Color.Lerp(new Color(0.45f, 0.15f, 0.35f, 0.85f), new Color(0.6f, 0.45f, 0.1f, 0.9f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
                if (!on) bg.a *= 0.45f;
                Box(r, bg);
                Color c = on ? Mint : new Color(1f, 1f, 1f, 0.25f);
                Shadowed(r, PlayerSkills.Key(skill), smallCenter, c);
                if (!on) Box(new Rect(r.x + 10f * s, r.center.y - 1f * s, r.width - 20f * s, 2f * s), new Color(1f, 1f, 1f, 0.35f));   // Crossed out = locked.
            }
            heartsBottom = y + h + 10f * s;
        }

        private void DrawObjective()
        {
            float y = heartsBottom;
            if (!string.IsNullOrEmpty(objective))
            {
                float w = Mathf.Max(small.CalcSize(new GUIContent(objective)).x, 200f * s) + 40f * s;
                var r = new Rect(24f * s, y, w, 44f * s);
                Box(r, Panel);
                Shadowed(new Rect(r.x + 20f * s, r.y, r.width, r.height), objective, small, Gold);
                y = r.yMax + 8f * s;
            }
            if (counters && GameFlow.Instance != null)
            {
                SaveData d = GameFlow.Instance.Data;
                string line = $"Coins {d.coins}      Star-shards {d.starShards}/{Levels.TotalShards}";
                float w = small.CalcSize(new GUIContent(line)).x + 40f * s;
                var r = new Rect(24f * s, y, w, 40f * s);
                Box(r, Panel);
                Shadowed(new Rect(r.x + 20f * s, r.y, r.width, r.height), line, small, Color.white);
            }
        }

        private void DrawInfo()
        {
            if (string.IsNullOrEmpty(info)) return;
            float w = 520f * s;
            float h = wrap.CalcHeight(new GUIContent(info), w - 40f * s) + 30f * s;
            var r = new Rect(24f * s, Screen.height - h - 24f * s, w, h);
            Box(r, Panel);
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
            Box(r, new Color(Panel.r, Panel.g, Panel.b, Panel.a * a));
            Shadowed(new Rect(r.x + 20f * s, r.y, r.width - 30f * s, r.height), text, small, new Color(Sky.r, Sky.g, Sky.b, a));
        }

        private void DrawBossBar()
        {
            if (boss == null || (boss.IsDead && bossTrail <= 0.001f)) return;
            float w = Mathf.Min(Screen.width * 0.6f, 900f * s), h = 18f * s;
            var bar = new Rect((Screen.width - w) / 2f, Screen.height - 64f * s, w, h);

            Shadowed(new Rect(bar.x, bar.y - 34f * s, w, 30f * s), bossName.ToUpperInvariant(), text, Color.white);
            Box(Grow(bar, 6f * s), Panel);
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
            GUI.color = new Color(0f, 0f, 0f, 0.55f * a);
            GUI.DrawTexture(new Rect(0, y, Screen.width, h), pixel);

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
                var r = new Rect((Screen.width - size.x) / 2f - 18f * s, y, size.x + 36f * s, 40f * s);
                Box(r, new Color(Panel.r, Panel.g, Panel.b, Panel.a * a));
                Color c = t.Color;
                c.a = a;
                Shadowed(r, t.Text, smallCenter, c);
                y += 48f * s;
            }
        }

        private void DrawPrompt()
        {
            if (string.IsNullOrEmpty(prompt) || Time.unscaledTime > promptUntil || dialogueLine != null || menu != null) return;
            var size = text.CalcSize(new GUIContent(prompt));
            var r = new Rect((Screen.width - size.x) / 2f - 24f * s, Screen.height * 0.72f, size.x + 48f * s, 50f * s);
            Box(r, Panel);
            Shadowed(r, prompt, center, Color.white);
        }

        private void DrawControls()
        {
            controlsBottom = 0f;
            if (string.IsNullOrEmpty(controls) || Time.unscaledTime > controlsUntil) return;
            float a = Mathf.Clamp01((controlsUntil - Time.unscaledTime) / 1f);
            var size = small.CalcSize(new GUIContent(controls));
            var r = new Rect(Screen.width - size.x - 56f * s, 30f * s, size.x + 32f * s, Mathf.Max(40f * s, size.y + 14f * s));   // Top-right; grows for 2 lines.
            controlsBottom = r.yMax;
            Box(r, new Color(Panel.r, Panel.g, Panel.b, Panel.a * a));
            Shadowed(new Rect(r.x + 16f * s, r.y, r.width, r.height), controls, small, new Color(1f, 1f, 1f, 0.85f * a));
        }

        private int VisibleChars(string line) => Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime - dialogueStart) * 60f), 0, line.Length);

        private void DrawDialogue()
        {
            if (string.IsNullOrEmpty(dialogueLine) || menu != null) return;
            float w = Mathf.Min(Screen.width - 80f * s, 1100f * s), h = 190f * s;
            var r = new Rect((Screen.width - w) / 2f, Screen.height - h - 40f * s, w, h);
            Box(r, new Color(Panel.r, Panel.g, Panel.b, 0.88f));
            Shadowed(new Rect(r.x + 30f * s, r.y + 14f * s, w - 60f * s, 40f * s), dialogueSpeaker, text, dialogueColor);
            string shown = dialogueLine.Substring(0, VisibleChars(dialogueLine));
            Shadowed(new Rect(r.x + 30f * s, r.y + 60f * s, w - 60f * s, h - 80f * s), shown, wrap, Color.white);
            if (shown.Length == dialogueLine.Length && Mathf.Repeat(Time.unscaledTime, 1f) < 0.7f)
                Shadowed(new Rect(r.xMax - 150f * s, r.yMax - 44f * s, 130f * s, 36f * s), "E  >", small, Gold);
        }

        private void DrawMenu()
        {
            if (menu == null) return;
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), pixel);
            GUI.color = Color.white;

            float itemH = 54f * s, w = 620f * s;
            float titleH = menu.BigTitle ? 120f * s : 70f * s;
            float subH = string.IsNullOrEmpty(menu.Subtitle) ? 0f : wrap.CalcHeight(new GUIContent(menu.Subtitle), w - 60f * s) + 16f * s;
            float h = 40f * s + titleH + subH + menu.Items.Length * itemH + 30f * s;
            var r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f + (menu.BigTitle ? 80f * s : 0f), w, h);
            if (!menu.BigTitle) Box(r, new Color(Panel.r, Panel.g, Panel.b, 0.92f));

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
                Box(ir, sel ? new Color(1f, 0.85f, 0.4f, 0.22f) : new Color(1f, 1f, 1f, 0.06f));
                Color c = disabled ? new Color(1f, 1f, 1f, 0.35f) : sel ? Gold : Color.white;
                Shadowed(ir, (sel ? "> " : "") + menu.Items[i] + (sel ? " <" : ""), center, c);
            }
        }

        private void DrawLabels()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            foreach (WorldLabel label in labels)
            {
                if (label == null || !label.isActiveAndEnabled) continue;
                Vector3 p = label.transform.position;
                if (Vector3.Distance(cam.transform.position, p) > label.MaxDistance) continue;
                Vector3 sp = cam.WorldToScreenPoint(p);
                if (sp.z < 0f) continue;
                var r = new Rect(sp.x - 300f * s, Screen.height - sp.y - 16f * s, 600f * s, 32f * s);
                Shadowed(r, label.Text, smallCenter, label.Color);
            }
        }

        // ================= Helpers =================

        private GUIStyle wrapCenter;

        private void Setup()
        {
            s = Mathf.Max(0.6f, Screen.height / 1080f);
            if (pixel == null)
            {
                pixel = Texture2D.whiteTexture;
                rounded = MakeRounded(32, 12);
                heart = MakeHeart(64);
            }
            if (text == null || text.fontSize != Mathf.RoundToInt(26 * s))
            {
                text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                small = new GUIStyle(text) { fontSize = Mathf.RoundToInt(19 * s), fontStyle = FontStyle.Normal };
                smallCenter = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
                center = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                big = new GUIStyle(text) { fontSize = Mathf.RoundToInt(56 * s), alignment = TextAnchor.MiddleCenter, wordWrap = true };
                title = new GUIStyle(text) { fontSize = Mathf.RoundToInt(110 * s), alignment = TextAnchor.MiddleCenter };
                wrap = new GUIStyle(small) { fontSize = Mathf.RoundToInt(23 * s), wordWrap = true, alignment = TextAnchor.UpperLeft };
                wrapCenter = new GUIStyle(wrap) { alignment = TextAnchor.UpperCenter };
            }
        }

        private void Box(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, rounded, ScaleMode.StretchToFill, true, 0f, c, 0f, 10f * s);
            GUI.color = Color.white;
        }

        private static void Shadowed(Rect r, string content, GUIStyle style, Color color)
        {
            if (string.IsNullOrEmpty(content)) return;
            GUI.color = new Color(0f, 0f, 0f, color.a * 0.6f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), content, style);
            GUI.color = color;
            GUI.Label(r, content, style);
            GUI.color = Color.white;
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

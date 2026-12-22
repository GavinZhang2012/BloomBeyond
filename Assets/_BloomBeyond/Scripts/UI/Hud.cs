using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Data;
using BloomBeyond.Farming;
using BloomBeyond.Interaction;
using BloomBeyond.Player;

namespace BloomBeyond.UI
{
    /// <summary>
    /// Prototype HUD drawn with IMGUI (OnGUI). IMGUI is code-only UI that needs no setup,
    /// which makes it perfect for a prototype. For the real game we'll switch to UI Toolkit
    /// or uGUI Canvases (closer to Godot's Control nodes) with proper icons and art.
    ///
    /// Shows: credits & Gardener Level, seed selector, interaction prompt, crosshair,
    /// pop-up "toast" messages, and floating need labels above every pot.
    /// </summary>
    [RequireComponent(typeof(PlayerInteractor))]
    public class Hud : MonoBehaviour
    {
        // Shared colors so all messages look consistent.
        public static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
        public static readonly Color Mint = new Color(0.55f, 1f, 0.8f);
        public static readonly Color Coral = new Color(1f, 0.55f, 0.5f);
        public static readonly Color Lavender = new Color(0.82f, 0.75f, 1f);

        /// <summary>
        /// A "singleton": one globally reachable HUD, so any script can call Hud.Toast(...).
        /// Godot equivalent: an Autoload. Fine for a prototype; we'll use a proper event bus later.
        /// </summary>
        public static Hud Instance { get; private set; }

        [SerializeField] private float potLabelDistance = 7f;
        [SerializeField] private float toastDuration = 3.5f;

        private struct ToastMessage { public string Text; public Color Color; public float StartTime; }
        private readonly List<ToastMessage> toasts = new List<ToastMessage>();

        private PlayerInteractor interactor;
        private PlanterPot[] pots;
        private WorldLabel[] worldLabels;
        private float controlsHintUntil;

        private GUIStyle textStyle, bigStyle, smallStyle;
        private Texture2D pixel;
        private float uiScale = 1f;

        // ---------------- Public API ----------------

        public static void Toast(string text) => Toast(text, Color.white);

        public static void Toast(string text, Color color)
        {
            if (Instance == null) { Debug.Log(text); return; }
            Instance.toasts.Add(new ToastMessage { Text = text, Color = color, StartTime = Time.time });
            if (Instance.toasts.Count > 6) Instance.toasts.RemoveAt(0);
        }

        // ---------------- Lifecycle ----------------

        private void Awake()
        {
            Instance = this;
            interactor = GetComponent<PlayerInteractor>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            // Find every pot in the scene once (Godot: get_tree().get_nodes_in_group("pots")).
            pots = FindObjectsByType<PlanterPot>(FindObjectsSortMode.None);
            worldLabels = FindObjectsByType<WorldLabel>(FindObjectsSortMode.None);
            controlsHintUntil = Time.time + 15f;
            Toast("Welcome aboard, botanist! Plant your Glow-Moss seeds in the DIM pot.", Lavender);
        }

        // OnGUI can run several times per frame. Only draw here; never change game state.
        private void OnGUI()
        {
            EnsureStyles();
            DrawWorldLabels();
            DrawPotLabels();
            DrawStatusPanel();
            DrawSeedBar();
            DrawCrosshairAndPrompt();
            DrawToasts();
            DrawControlsHint();
        }

        // ---------------- Drawing ----------------

        private void DrawStatusPanel()
        {
            PlayerProgress p = interactor.Progress;
            float s = uiScale;
            Rect panel = new Rect(16 * s, 16 * s, 270 * s, 92 * s);
            DrawPanel(panel);

            Label(new Rect(panel.x + 12 * s, panel.y + 8 * s, panel.width, 28 * s), $"{p.Credits} credits", bigStyle, Gold);
            Label(new Rect(panel.x + 12 * s, panel.y + 38 * s, panel.width, 22 * s),
                  $"Gardener Lv {p.GardenerLevel}     Seed-Dex {interactor.Inventory.DiscoveredCount}", textStyle, Color.white);

            // XP bar
            Rect bar = new Rect(panel.x + 12 * s, panel.y + 66 * s, panel.width - 24 * s, 10 * s);
            DrawRect(bar, new Color(1f, 1f, 1f, 0.15f));
            float t = p.XPToNextLevel > 0 ? (float)p.XP / p.XPToNextLevel : 0f;
            DrawRect(new Rect(bar.x, bar.y, bar.width * t, bar.height), Mint);
        }

        private void DrawSeedBar()
        {
            PlayerInventory inv = interactor.Inventory;
            float s = uiScale;
            int n = inv.Catalog.Count;
            if (n == 0) return;

            float rowH = 24 * s;
            Rect panel = new Rect(16 * s, Screen.height - (n * rowH + 52 * s), 300 * s, n * rowH + 36 * s);
            DrawPanel(panel);
            Label(new Rect(panel.x + 12 * s, panel.y + 6 * s, panel.width, rowH), "SEEDS  (1-9 / scroll / Q)", smallStyle, Lavender);

            for (int i = 0; i < n; i++)
            {
                PlantData plant = inv.Catalog[i];
                bool selected = i == inv.SelectedIndex;
                int count = inv.GetSeedCount(plant);
                string line = $"{(selected ? ">" : " ")} {i + 1}. {plant.PlantName}  x{count}   " +
                              $"[{plant.IdealLight} light, {Droplets((int)plant.IdealWater)}]";
                Color c = selected ? Gold : (count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f));
                Label(new Rect(panel.x + 12 * s, panel.y + 28 * s + i * rowH, panel.width, rowH), line, textStyle, c);
            }
        }

        private void DrawCrosshairAndPrompt()
        {
            float s = uiScale;
            bool hasTarget = interactor.Current != null;
            float size = (hasTarget ? 8f : 5f) * s;
            DrawRect(new Rect(Screen.width / 2f - size / 2f, Screen.height / 2f - size / 2f, size, size),
                     hasTarget ? Gold : new Color(1f, 1f, 1f, 0.6f));

            string prompt = interactor.CurrentPrompt;
            if (string.IsNullOrEmpty(prompt)) return;

            var content = new GUIContent(prompt);
            Vector2 textSize = bigStyle.CalcSize(content);
            Rect r = new Rect((Screen.width - textSize.x) / 2f - 14 * s, Screen.height * 0.62f, textSize.x + 28 * s, textSize.y + 12 * s);
            DrawPanel(r);
            Label(new Rect(r.x + 14 * s, r.y + 6 * s, textSize.x, textSize.y), prompt, bigStyle, Color.white);
        }

        private void DrawWorldLabels()
        {
            Camera cam = interactor.ViewCamera;
            if (cam == null || worldLabels == null) return;

            foreach (WorldLabel label in worldLabels)
            {
                if (label == null) continue;
                Vector3 screen = cam.WorldToScreenPoint(label.transform.position);
                if (screen.z <= 0f || screen.z > label.MaxDistance) continue;

                // Fade out with distance so far-away signs don't clutter the screen.
                float fade = Mathf.Clamp01((label.MaxDistance - screen.z) / 3f);
                var content = new GUIContent(label.Text);
                Vector2 size = smallStyle.CalcSize(content);
                Rect r = new Rect(screen.x - size.x / 2f - 8 * uiScale, Screen.height - screen.y - size.y / 2f - 3 * uiScale,
                                  size.x + 16 * uiScale, size.y + 6 * uiScale);
                DrawRect(r, new Color(0.06f, 0.04f, 0.14f, 0.45f * fade));
                Label(new Rect(r.x + 8 * uiScale, r.y + 3 * uiScale, size.x, size.y), label.Text, smallStyle,
                      new Color(label.Color.r, label.Color.g, label.Color.b, fade));
            }
        }

        private void DrawPotLabels()
        {
            Camera cam = interactor.ViewCamera;
            if (cam == null || pots == null) return;
            float s = uiScale;

            foreach (PlanterPot pot in pots)
            {
                if (pot == null) continue;

                // Convert a 3D point above the pot to a 2D screen position (Godot: camera.unproject_position).
                Vector3 screen = cam.WorldToScreenPoint(pot.transform.position + Vector3.up * 1.45f);
                if (screen.z <= 0f || screen.z > potLabelDistance) continue;   // Behind us or too far.

                string header, line1, line2;
                Color headerColor;
                string lampText = $"Lamp: {pot.LightLevel}   Water: {Droplets(pot.WaterDroplets)}";

                switch (pot.State)
                {
                    case PotState.Empty:
                        header = "Empty pot";
                        headerColor = new Color(1f, 1f, 1f, 0.8f);
                        line1 = lampText;
                        line2 = "";
                        break;

                    case PotState.ReadyToHarvest:
                        header = $"{pot.CurrentPlant.PlantName}: READY!";
                        headerColor = Gold;
                        line1 = "Press E to harvest";
                        line2 = "";
                        break;

                    default:
                        PlantData plant = pot.CurrentPlant;
                        string mood = pot.Condition == GrowthCondition.Ideal ? "Ideal x2"
                                    : pot.Condition == GrowthCondition.Normal ? "Growing" : "Paused";
                        headerColor = pot.Condition == GrowthCondition.Ideal ? Mint
                                    : pot.Condition == GrowthCondition.Normal ? Color.white : Coral;
                        header = $"{plant.PlantName}  {pot.GrowthProgress:P0}  ({mood})";
                        line1 = lampText;
                        line2 = $"Likes: {plant.IdealLight} light, {Droplets((int)plant.IdealWater)}";
                        break;
                }

                float w = 270 * s, h = (string.IsNullOrEmpty(line2) ? 52 : 72) * s;
                Rect r = new Rect(screen.x - w / 2f, Screen.height - screen.y - h, w, h);   // GUI Y is flipped.
                DrawPanel(r);
                Label(new Rect(r.x + 10 * s, r.y + 4 * s, w, 22 * s), header, textStyle, headerColor);
                Label(new Rect(r.x + 10 * s, r.y + 26 * s, w, 20 * s), line1, smallStyle, Color.white);
                if (!string.IsNullOrEmpty(line2))
                    Label(new Rect(r.x + 10 * s, r.y + 46 * s, w, 20 * s), line2, smallStyle, Lavender);
            }
        }

        private void DrawToasts()
        {
            float s = uiScale;
            float y = 16 * s;
            toasts.RemoveAll(t => Time.time - t.StartTime > toastDuration);

            foreach (ToastMessage t in toasts)
            {
                float age = Time.time - t.StartTime;
                float alpha = Mathf.Clamp01((toastDuration - age) / 0.6f);   // Fade out at the end.
                var content = new GUIContent(t.Text);
                Vector2 size = textStyle.CalcSize(content);
                Rect r = new Rect(Screen.width - size.x - 40 * s, y, size.x + 24 * s, size.y + 10 * s);
                DrawRect(r, new Color(0.06f, 0.04f, 0.14f, 0.7f * alpha));
                Label(new Rect(r.x + 12 * s, r.y + 5 * s, size.x, size.y), t.Text, textStyle,
                      new Color(t.Color.r, t.Color.g, t.Color.b, alpha));
                y += r.height + 6 * s;
            }
        }

        private void DrawControlsHint()
        {
            bool cursorFree = Cursor.lockState != CursorLockMode.Locked;
            if (!cursorFree && Time.time > controlsHintUntil) return;

            string text = cursorFree
                ? "Click to look around"
                : "WASD move  -  Mouse look  -  Shift sprint  -  E interact  -  Scroll / Q / 1-9 pick seed  -  Esc free mouse";
            var content = new GUIContent(text);
            Vector2 size = smallStyle.CalcSize(content);
            Rect r = new Rect((Screen.width - size.x) / 2f - 10 * uiScale, Screen.height - size.y - 24 * uiScale,
                              size.x + 20 * uiScale, size.y + 8 * uiScale);
            DrawPanel(r);
            Label(new Rect(r.x + 10 * uiScale, r.y + 4 * uiScale, size.x, size.y), text, smallStyle, Color.white);
        }

        // ---------------- Tiny drawing helpers ----------------

        private static string Droplets(int count) => count <= 0 ? "dry" : count == 1 ? "1 drop" : $"{count} drops";

        private void EnsureStyles()
        {
            uiScale = Mathf.Max(0.75f, Screen.height / 1080f);
            if (pixel == null)
            {
                pixel = new Texture2D(1, 1);
                pixel.SetPixel(0, 0, Color.white);
                pixel.Apply();
            }
            if (textStyle == null || textStyle.fontSize != Mathf.RoundToInt(18 * uiScale))
            {
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(18 * uiScale), wordWrap = false };
                textStyle.normal.textColor = Color.white;
                bigStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(22 * uiScale), fontStyle = FontStyle.Bold };
                smallStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(15 * uiScale) };
            }
        }

        private void DrawPanel(Rect r) => DrawRect(r, new Color(0.06f, 0.04f, 0.14f, 0.62f));

        private void DrawRect(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, pixel);
            GUI.color = old;
        }

        private static void Label(Rect r, string text, GUIStyle style, Color c)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, c.a * 0.7f);                 // Soft drop shadow.
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, style);
            GUI.color = c;
            GUI.Label(r, text, style);
            GUI.color = old;
        }
    }
}

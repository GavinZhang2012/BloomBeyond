using System.Collections.Generic;
using System.Text;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Farming;
using BloomBeyond.Interaction;
using BloomBeyond.Player;
using BloomBeyond.Trading;

namespace BloomBeyond.UI
{
    /// <summary>
    /// DEV HUD drawn with IMGUI (OnGUI): code-only UI that needs no setup, perfect while the
    /// real UI (UI Toolkit, with icons and art) doesn't exist yet.
    ///
    /// Shows: credits / level / day, seed bag, harvest bag, interaction prompt, toasts,
    /// floating labels, pot needs, the Tab journal (Seed-Dex, friendships, requests, ship),
    /// plus the travel fade and cutscene bars.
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
        /// Godot equivalent: an Autoload.
        /// </summary>
        public static Hud Instance { get; private set; }

        [SerializeField] private float potLabelDistance = 7f;
        [SerializeField] private float toastDuration = 4.5f;

        private struct ToastMessage { public string Text; public Color Color; public float StartTime; }
        private readonly List<ToastMessage> toasts = new List<ToastMessage>();
        private readonly Queue<ToastMessage> pending = new Queue<ToastMessage>();
        private float nextToastTime;

        private PlayerInteractor interactor;
        private PlanterPot[] pots = new PlanterPot[0];
        private WorldLabel[] worldLabels = new WorldLabel[0];
        private float refreshTimer;
        private float controlsHintUntil;
        private bool journalOpen;

        private float fadeAlpha, fadeTarget, fadeSpeed = 2f;
        private bool cinematicBars;
        private float barAmount;

        private GUIStyle textStyle, bigStyle, smallStyle, wrapStyle;
        private Texture2D pixel;
        private float uiScale = 1f;

        // ---------------- Public API ----------------

        public static void Toast(string text) => Toast(text, Color.white);

        public static void Toast(string text, Color color)
        {
            if (Instance == null) { Debug.Log(text); return; }
            // Queue them so a burst of messages appears one after another instead of all at once.
            Instance.pending.Enqueue(new ToastMessage { Text = text, Color = color });
        }

        public static void ToggleJournal()
        {
            if (Instance != null) Instance.journalOpen = !Instance.journalOpen;
        }

        /// <summary>Fades the screen to black (1) or back (0) over 'seconds'.</summary>
        public static void FadeTo(float alpha, float seconds)
        {
            if (Instance == null) return;
            Instance.fadeTarget = alpha;
            Instance.fadeSpeed = 1f / Mathf.Max(0.05f, seconds);
        }

        public static void ShowCinematicBars(bool on)
        {
            if (Instance != null) Instance.cinematicBars = on;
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
            controlsHintUntil = Time.time + 20f;
            fadeAlpha = 1f;          // Start black and fade in.
            FadeTo(0f, 1.2f);
        }

        private void Update()
        {
            fadeAlpha = Mathf.MoveTowards(fadeAlpha, fadeTarget, fadeSpeed * Time.deltaTime);
            barAmount = Mathf.MoveTowards(barAmount, cinematicBars ? 1f : 0f, Time.deltaTime * 1.5f);

            // Find pots and labels about once a second (wings and the hub can switch on later).
            refreshTimer -= Time.deltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 1f;
                pots = FindObjectsByType<PlanterPot>();
                worldLabels = FindObjectsByType<WorldLabel>();
            }

            if (pending.Count > 0 && Time.time >= nextToastTime)
            {
                ToastMessage t = pending.Dequeue();
                t.StartTime = Time.time;
                toasts.Add(t);
                if (toasts.Count > 7) toasts.RemoveAt(0);
                nextToastTime = Time.time + 0.35f;
            }
        }

        // OnGUI can run several times per frame. Only draw here; never change game state.
        private void OnGUI()
        {
            EnsureStyles();
            bool cutscene = barAmount > 0.01f;

            if (!cutscene)
            {
                DrawWorldLabels();
                DrawPotLabels();
                DrawStatusPanel();
                DrawSeedBag();
                DrawHarvestBag();
                DrawCrosshairAndPrompt();
                DrawControlsHint();
            }
            DrawCinematicBars();
            DrawToasts();
            if (journalOpen && !cutscene) DrawJournal();
            if (fadeAlpha > 0.001f) DrawRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.01f, 0f, 0.03f, fadeAlpha));
        }

        // ---------------- Panels ----------------

        private void DrawStatusPanel()
        {
            Game g = Game.Instance;
            if (g == null) return;
            PlayerProgress p = interactor.Progress;
            float s = uiScale;
            Rect panel = new Rect(16 * s, 16 * s, 330 * s, 116 * s);
            DrawPanel(panel);

            Label(new Rect(panel.x + 12 * s, panel.y + 8 * s, panel.width, 28 * s), $"{p.Credits} credits", bigStyle, Gold);
            string where = g.Travel.Current != null ? g.Travel.Current.DisplayName : "";
            Label(new Rect(panel.x + 12 * s, panel.y + 38 * s, panel.width, 22 * s),
                  $"Gardener Lv {p.GardenerLevel}   Day {g.Clock.Day}   {where}", textStyle, Color.white);
            Label(new Rect(panel.x + 12 * s, panel.y + 60 * s, panel.width, 22 * s),
                  $"Seed-Dex {interactor.Inventory.DiscoveredSpecies}/{Game.Db.DexSize}   (Tab: journal)", smallStyle, Lavender);

            // XP bar and day bar
            Rect bar = new Rect(panel.x + 12 * s, panel.y + 86 * s, panel.width - 24 * s, 8 * s);
            DrawRect(bar, new Color(1f, 1f, 1f, 0.15f));
            float t = p.XPToNextLevel > 0 ? (float)p.XP / p.XPToNextLevel : 0f;
            DrawRect(new Rect(bar.x, bar.y, bar.width * t, bar.height), Mint);

            Rect dayBar = new Rect(bar.x, bar.y + 13 * s, bar.width, 4 * s);
            DrawRect(dayBar, new Color(1f, 1f, 1f, 0.1f));
            DrawRect(new Rect(dayBar.x, dayBar.y, dayBar.width * g.Clock.DayProgress, dayBar.height), Lavender);
        }

        private void DrawSeedBag()
        {
            PlayerInventory inv = interactor.Inventory;
            float s = uiScale;
            IReadOnlyList<PlantKey> list = inv.SeedList;
            int shown = Mathf.Min(list.Count, 9);
            float rowH = 22 * s;
            Rect panel = new Rect(16 * s, Screen.height - (Mathf.Max(1, shown) * rowH + 52 * s), 380 * s, Mathf.Max(1, shown) * rowH + 36 * s);
            DrawPanel(panel);
            Label(new Rect(panel.x + 12 * s, panel.y + 6 * s, panel.width, rowH), "SEEDS  (1-9 / scroll / Q)", smallStyle, Lavender);

            if (list.Count == 0)
            {
                Label(new Rect(panel.x + 12 * s, panel.y + 28 * s, panel.width, rowH), "  none. Buy some from the dispenser or aliens", smallStyle, Coral);
                return;
            }

            int selected = inv.SelectedSeedIndex;
            int start = Mathf.Clamp(selected - 4, 0, Mathf.Max(0, list.Count - shown));
            for (int row = 0; row < shown; row++)
            {
                int i = start + row;
                PlantKey key = list[i];
                bool isSel = i == selected;
                string line = $"{(isSel ? ">" : " ")} {i + 1}. {key.DisplayName}  x{inv.GetSeedCount(key)}   " +
                              $"[{key.Plant.IdealLight}, {Droplets((int)key.Plant.IdealWater)}]";
                Label(new Rect(panel.x + 12 * s, panel.y + 28 * s + row * rowH, panel.width, rowH), line, smallStyle,
                      isSel ? Gold : MutationColor(key.Mutation));
            }
        }

        private void DrawHarvestBag()
        {
            PlayerInventory inv = interactor.Inventory;
            IReadOnlyList<PlantKey> list = inv.HarvestList;
            if (list.Count == 0) return;
            float s = uiScale;
            int shown = Mathf.Min(list.Count, 8);
            float rowH = 22 * s;
            float w = 320 * s;
            Rect panel = new Rect(Screen.width - w - 16 * s, Screen.height - (shown * rowH + 52 * s), w, shown * rowH + 36 * s);
            DrawPanel(panel);
            Label(new Rect(panel.x + 12 * s, panel.y + 6 * s, panel.width, rowH), $"HARVEST BAG ({inv.HarvestCount})  R: select", smallStyle, Lavender);

            int selected = inv.SelectedHarvestIndex;
            int start = Mathf.Clamp(selected - 3, 0, Mathf.Max(0, list.Count - shown));
            for (int row = 0; row < shown; row++)
            {
                int i = start + row;
                PlantKey key = list[i];
                bool isSel = i == selected;
                string line = $"{(isSel ? ">" : " ")} {key.DisplayName}  x{inv.GetHarvestCount(key)}   ({key.Plant.Element} {key.Plant.Shape})";
                Label(new Rect(panel.x + 12 * s, panel.y + 28 * s + row * rowH, panel.width, rowH), line, smallStyle,
                      isSel ? Gold : MutationColor(key.Mutation));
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

            // First line big, any further lines (after \n) smaller.
            string[] lines = prompt.Split('\n');
            float maxW = Mathf.Min(Screen.width * 0.8f, 1100 * s);
            var first = new GUIContent(lines[0]);
            float w = Mathf.Min(maxW, bigStyle.CalcSize(first).x);
            float h1 = bigStyle.CalcHeight(first, w);
            float rest = 0f;
            for (int i = 1; i < lines.Length; i++)
            {
                var c = new GUIContent(lines[i]);
                w = Mathf.Max(w, Mathf.Min(maxW, wrapStyle.CalcSize(c).x));
            }
            for (int i = 1; i < lines.Length; i++) rest += wrapStyle.CalcHeight(new GUIContent(lines[i]), w) + 2 * s;

            Rect r = new Rect((Screen.width - w) / 2f - 14 * s, Screen.height * 0.6f, w + 28 * s, h1 + rest + 14 * s);
            DrawPanel(r);
            Label(new Rect(r.x + 14 * s, r.y + 6 * s, w, h1), lines[0], bigStyle, Color.white);
            float y = r.y + 8 * s + h1;
            for (int i = 1; i < lines.Length; i++)
            {
                float lh = wrapStyle.CalcHeight(new GUIContent(lines[i]), w);
                Label(new Rect(r.x + 14 * s, y, w, lh), lines[i], wrapStyle, Lavender);
                y += lh + 2 * s;
            }
        }

        private void DrawWorldLabels()
        {
            Camera cam = interactor.ViewCamera;
            if (cam == null) return;

            foreach (WorldLabel label in worldLabels)
            {
                if (label == null || !label.isActiveAndEnabled) continue;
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
            if (cam == null) return;
            float s = uiScale;

            foreach (PlanterPot pot in pots)
            {
                if (pot == null || !pot.isActiveAndEnabled) continue;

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
                        header = $"{pot.CurrentKey.DisplayName}: READY!";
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
                        header = $"{pot.CurrentKey.DisplayName}  {pot.GrowthProgress:P0}  ({mood})";
                        line1 = lampText;
                        line2 = $"Likes: {plant.IdealLight} light, {Droplets((int)plant.IdealWater)}";
                        break;
                }

                float w = 290 * s, h = (string.IsNullOrEmpty(line2) ? 52 : 72) * s;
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
            float maxW = Mathf.Min(620 * s, Screen.width * 0.45f);

            foreach (ToastMessage t in toasts)
            {
                float age = Time.time - t.StartTime;
                float alpha = Mathf.Clamp01((toastDuration - age) / 0.6f) * Mathf.Clamp01(age / 0.15f);
                var content = new GUIContent(t.Text);
                float w = Mathf.Min(maxW, textStyle.CalcSize(content).x);
                float h = wrapStyle.CalcHeight(content, w);
                Rect r = new Rect(Screen.width - w - 40 * s, y, w + 24 * s, h + 10 * s);
                DrawRect(r, new Color(0.06f, 0.04f, 0.14f, 0.75f * alpha));
                Label(new Rect(r.x + 12 * s, r.y + 5 * s, w, h), t.Text, wrapStyle, new Color(t.Color.r, t.Color.g, t.Color.b, alpha));
                y += r.height + 6 * s;
            }
        }

        private void DrawControlsHint()
        {
            bool cursorFree = Cursor.lockState != CursorLockMode.Locked;
            if (!cursorFree && Time.time > controlsHintUntil) return;

            string text = cursorFree
                ? "Click to look around"
                : "WASD move - Mouse look - Shift sprint - Space jump - E interact - Scroll/Q seeds & menus - R harvest - Tab journal - Esc mouse";
            var content = new GUIContent(text);
            Vector2 size = smallStyle.CalcSize(content);
            Rect r = new Rect((Screen.width - size.x) / 2f - 10 * uiScale, Screen.height - size.y - 24 * uiScale,
                              size.x + 20 * uiScale, size.y + 8 * uiScale);
            DrawPanel(r);
            Label(new Rect(r.x + 10 * uiScale, r.y + 4 * uiScale, size.x, size.y), text, smallStyle, Color.white);
        }

        private void DrawCinematicBars()
        {
            if (barAmount <= 0.001f) return;
            float h = Screen.height * 0.11f * barAmount;
            DrawRect(new Rect(0, 0, Screen.width, h), Color.black);
            DrawRect(new Rect(0, Screen.height - h, Screen.width, h), Color.black);
        }

        // ---------------- Journal (Tab) ----------------

        private void DrawJournal()
        {
            Game g = Game.Instance;
            if (g == null) return;
            float s = uiScale;
            Rect panel = new Rect(Screen.width * 0.06f, Screen.height * 0.07f, Screen.width * 0.88f, Screen.height * 0.8f);
            DrawRect(panel, new Color(0.05f, 0.03f, 0.12f, 0.92f));
            Label(new Rect(panel.x + 20 * s, panel.y + 12 * s, panel.width, 30 * s), "BOTANIST'S JOURNAL   (Tab to close)", bigStyle, Gold);

            float colW = (panel.width - 80 * s) / 3f;
            float top = panel.y + 52 * s;
            float h = panel.height - 64 * s;
            Label(new Rect(panel.x + 20 * s, top, colW, h), SeedDexText(g), wrapStyle, Color.white);
            Label(new Rect(panel.x + 40 * s + colW, top, colW, h), FriendsText(g), wrapStyle, Color.white);
            Label(new Rect(panel.x + 60 * s + colW * 2, top, colW, h), ShipText(g), wrapStyle, Color.white);
        }

        private string SeedDexText(Game g)
        {
            var sb = new StringBuilder();
            PlayerInventory inv = g.Inventory;
            GameDatabase db = Game.Db;
            sb.Append($"<b><color=#FFD966>SEED-DEX  {inv.DiscoveredSpecies}/{db.DexSize}</color></b>   mutations found: {inv.DiscoveredMutations}\n\n");

            for (int e = 0; e < 4; e++)
            {
                var element = (Element)e;
                sb.Append($"<b>{element}</b>\n");
                for (int sh = 0; sh < 4; sh++)
                {
                    PlantData p = db.FindByTags(element, (Shape)sh);
                    if (p == null) continue;
                    if (!inv.HasDiscovered(p)) { sb.Append($"   <color=#777788>??? ({(Shape)sh})</color>\n"); continue; }
                    string gold = inv.HasDiscovered(new PlantKey(p, Mutation.Golden)) ? " <color=#FFD24D>[Golden]</color>" : "";
                    string prism = inv.HasDiscovered(new PlantKey(p, Mutation.Prismatic)) ? " <color=#FF99FF>[Prismatic]</color>" : "";
                    sb.Append($"   {p.PlantName}{gold}{prism}  <color=#AAAACC>{p.IdealLight}/{(int)p.IdealWater} drops, {p.BaseValue}c</color>");
                    string craved = CravedBy(p);
                    if (craved.Length > 0) sb.Append($"  <color=#88FFCC>x2: {craved}</color>");
                    sb.Append('\n');
                }
            }
            if (inv.HasDiscovered(db.StarSeed)) sb.Append("\n<b><color=#FFD966>THE STAR-SEED</color></b>\n");
            sb.Append("\n<color=#AAAACC>Cross-breed: A's Element + B's Shape, or B's Element + A's Shape.</color>");
            return sb.ToString();
        }

        private static string CravedBy(PlantData p)
        {
            var names = new List<string>();
            foreach (PlanetData planet in Game.Db.Planets)
                if (planet != null && !planet.IsHollowCore && planet.Craves(p)) names.Add(planet.PlanetName);
            return string.Join(", ", names);
        }

        private string FriendsText(Game g)
        {
            var sb = new StringBuilder();
            sb.Append($"<b><color=#FFD966>FRIENDSHIP & REQUESTS</color></b>   Day {g.Clock.Day}{(g.Clock.IsWeeklyDay ? " (weekly!)" : "")}\n\n");
            foreach (PlanetData p in Game.Db.Planets)
            {
                if (p == null || p.IsHollowCore) continue;
                int leaf = g.Reputation.GetLeaf(p);
                string leaves = new string('#', leaf) + new string('-', 5 - leaf);
                var loc = g.Travel.FindByPlanet(p);
                bool reachable = loc != null && g.Travel.CanTravel(loc, out _);
                sb.Append($"<b>{p.PlanetName}</b> ({p.SpeciesName}){(reachable ? "" : "  <color=#FF8C80>[locked]</color>")}\n");
                sb.Append($"   Leaf [{leaves}] {ReputationSystem.LeafTitle(leaf)}   ({g.Reputation.GetPoints(p)} pts)\n");
                sb.Append($"   Craves: {p.CravingDescription}\n");

                PlanetRequest r = g.Reputation.GetRequest(p);
                if (r != null && r.Plant != null)
                    sb.Append(r.Completed ? "   Request: done today\n"
                        : $"   Request: {r.Quantity}x {r.Plant.PlantName}{(r.Weekly ? " (weekly)" : "")}\n");

                int days = g.Clock.DaysUntilFestival(p);
                if (days == 0) sb.Append($"   <color=#FFD966>{p.FestivalName} TODAY!</color>\n");
                else if (days > 0) sb.Append($"   {p.FestivalName} in {days} day{(days == 1 ? "" : "s")}\n");
                sb.Append('\n');
            }
            if (g.Reputation.AllPlanetsAtLeaf(4))
                sb.Append(g.EndingComplete ? "<color=#88FFCC>The Great Galactic Bloom is complete.</color>"
                                           : "<color=#FFD966>Everyone trusts you: breed the Star-Seed and fly to the Hollow Core!</color>");
            else sb.Append("<color=#AAAACC>Reach Leaf 4 with every planet to unlock the Hollow Core.</color>");
            return sb.ToString();
        }

        private string ShipText(Game g)
        {
            var sb = new StringBuilder();
            sb.Append("<b><color=#FFD966>SHIP</color></b>\n");
            foreach (UpgradeData u in Game.Db.Upgrades)
                if (u != null && g.Upgrades.Owns(u)) sb.Append($"   {u.DisplayName}\n");
            if (g.Upgrades.OwnedTools.Count > 0)
            {
                sb.Append("\n<b>Tools</b>\n");
                foreach (string t in g.Upgrades.OwnedTools) sb.Append($"   {ToolIds.NameOf(t)}\n");
            }
            sb.Append($"\nCross-Breeder: {(g.Progress.GardenerLevel >= Game.Db.CrossBreederLevel ? "unlocked" : $"Gardener Lv {Game.Db.CrossBreederLevel}")}\n");
            sb.Append($"Mutation chance: {Game.Db.MutationChance(g.Progress.GardenerLevel):P0}\n");

            sb.Append("\n<b><color=#FFD966>CONTROLS</color></b>\n" +
                      "WASD move, Shift sprint, Space jump\n" +
                      "E interact\n" +
                      "Scroll / Q: browse seeds, or the menu you're looking at\n" +
                      "1-9: pick a seed    R: pick a harvest stack\n" +
                      "Tab: journal    Esc: free the mouse\n" +
                      "F5 save    F9 load\n");
            if (Debug.isDebugBuild)
                sb.Append("\n<b><color=#FF8C80>DEV KEYS</color></b>\n" +
                          "F2 +500c   F3 +1 level   F4 grow all pots\n" +
                          "F6 +1 leaf everywhere   F7 next day\n" +
                          "F8 +3 of every seed   F10 delete save & restart\n");
            return sb.ToString();
        }

        // ---------------- Tiny drawing helpers ----------------

        private static string Droplets(int count) => count <= 0 ? "dry" : count == 1 ? "1 drop" : $"{count} drops";

        private static Color MutationColor(Mutation m) =>
            m == Mutation.Golden ? new Color(1f, 0.82f, 0.3f) : m == Mutation.Prismatic ? new Color(1f, 0.6f, 1f) : Color.white;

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
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(18 * uiScale), wordWrap = false, richText = true };
                textStyle.normal.textColor = Color.white;
                bigStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(21 * uiScale), fontStyle = FontStyle.Bold, wordWrap = true };
                smallStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(15 * uiScale) };
                wrapStyle = new GUIStyle(textStyle) { fontSize = Mathf.RoundToInt(16 * uiScale), wordWrap = true };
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

using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Galaxy
{
    /// <summary>
    /// Runs the galaxy map: puts the ship next to the planet you last visited, shows your
    /// progress, and plays PIP's (your ship's AI) story lines at the right moments:
    /// the intro on a new game, and a comment each time you bring back a new Power Core.
    /// </summary>
    public class GalaxyMap : MonoBehaviour
    {
        [SerializeField] private ShipController ship;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private Transform startPoint;

        public const string Pip = "PIP (ship AI)";

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            SaveData d = flow.Data;

            // Park the ship beside the planet you came from.
            PlanetNode from = null;
            foreach (PlanetNode p in FindObjectsByType<PlanetNode>()) if (p.LevelId == d.lastLevel) from = p;
            if (from != null)
            {
                Vector3 dir = (Vector3.zero - from.transform.position);
                dir.y = 0f;
                dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
                Vector3 pos = from.transform.position + dir * (from.Radius + 3f);
                pos.y = ship.transform.position.y;
                ship.Place(pos, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            }
            else if (startPoint != null) ship.Place(startPoint.position, startPoint.eulerAngles.y);
            if (followCamera != null) followCamera.Snap();

            Hud.ShowCounters(true);
            Hud.ShowControls("WASD fly   E land / dock   Esc pause", 12f);
            Hud.Banner("THE BLOOM SECTOR", "Galaxy map", 2.2f, Hud.Sky);
            UpdateInfo();

            Invoke(nameof(Story), 1.2f);
        }

        private void UpdateInfo()
        {
            GameFlow flow = GameFlow.Instance;
            LevelInfo next = Levels.Current();
            string goal = next == null ? "Every world is blooming again. Hunt for the last star-shards!"
                : next.IsFinale ? "Fly to the Hollow Core and rekindle it!"
                : $"Next: {next.Title} ({next.Label}). Beat the {next.BossName}.";
            Hud.SetObjective(goal);
            var moves = new System.Collections.Generic.List<string>();
            foreach (Skill sk in PlayerSkills.All) if (PlayerSkills.Has(sk)) moves.Add(PlayerSkills.Key(sk));
            string upgrades = "";
            foreach (Upgrade u in PlayerUpgrades.All) if (PlayerUpgrades.Has(u)) upgrades += (upgrades.Length > 0 ? ", " : "") + PlayerUpgrades.Name(u);
            Hud.SetInfo($"Power Cores: {flow.PowerCores}/{Levels.MainLevelCount}     Hearts: {flow.MaxHearts}     Moves: {string.Join(" ", moves)}" +
                        (upgrades.Length > 0 ? $"\nUpgrades: {upgrades}" : "") +
                        "\nSpend coins at the Bloom Station: hearts, upgrades, supplies and aura colors.");
        }

        private void Story()
        {
            GameFlow flow = GameFlow.Instance;
            SaveData d = flow.Data;
            if (!d.introSeen)
            {
                d.introSeen = true;
                flow.Save();
                Dialogue.Play(Pip, Hud.Sky, new[]
                {
                    "Good morning, Botanist! Systems green. Well... mostly green.",
                    "Bad news: the Bloom Sector's heart, the Hollow Core, is going dark. Without its light, every garden out here will wilt.",
                    "Three planets hold Power Cores that can rekindle it. And of course, three grumpy creatures are sitting on them.",
                    "Let's start with Glimmermarsh, the glowing swamp. Fly close (WASD) and press E to land.",
                    "Oh! Coins you find buy extra hearts at the Bloom Station. Mossy runs it. Mossy is a moss.",
                });
                d.coresAnnounced = flow.PowerCores;
                flow.Save();
                return;
            }

            int cores = flow.PowerCores;
            if (cores > d.coresAnnounced)
            {
                d.coresAnnounced = cores;
                flow.Save();
                string[] lines = cores switch
                {
                    1 => new[]
                    {
                        "Power Core number one, secured! Glimmermarsh's lanterns are shining again.",
                        "Next stop: Cinder-4, the volcanic canyon. The rock nomads say something big is rolling around down there.",
                    },
                    2 => new[]
                    {
                        "Two Power Cores! Next: Whisper-Ring, the cloud world. Its Storm-Crow sings shockwaves too tall to jump.",
                        "Remember Corvus's Flash-Step? Shift makes you untouchable for a moment. Dash right through those waves!",
                        "And with two cores aboard, your bloom is stronger: hold I to charge the Bloom Gauge, then tap I to burst!",
                    },
                    _ => new[]
                    {
                        "All three Power Cores! The sector is humming!",
                        "And three cores means your bloom can go SUPERNOVA: press ; for your ultimate. It hits everything around you, but it needs a long rest after.",
                        "The Hollow Core is open now. Whatever has been drinking its light is waiting inside.",
                        "Bring the cores home, Botanist. I'll keep the engine warm.",
                    },
                };
                Dialogue.Play(Pip, Hud.Sky, lines);
            }
            else if (flow.IsCleared("F") && !d.endingSeen)
            {
                d.endingSeen = true;
                flow.Save();
            }
        }
    }
}

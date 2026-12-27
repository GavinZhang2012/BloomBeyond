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
        [Tooltip("Which chapter's sector this map shows: 1 = the Bloom Sector, 2 = the Verdant Reach.")]
        [SerializeField] private int chapter = 1;
        [Tooltip("Where the ship appears when it arrives through the warp gate.")]
        [SerializeField] private Transform warpArrival;

        public const string Pip = "PIP (ship AI)";
        public int Chapter => chapter;

        /// <summary>Set by the warp gate just before it loads the other sector's map.</summary>
        public static bool ArrivingByWarp;

        private void Start()
        {
            GameFlow flow = GameFlow.Ensure();
            SaveData d = flow.Data;

            // Park the ship beside the planet you came from.
            PlanetNode from = null;
            foreach (PlanetNode p in FindObjectsByType<PlanetNode>()) if (p.LevelId == d.lastLevel) from = p;
            if (ArrivingByWarp && warpArrival != null)
            {
                ArrivingByWarp = false;
                ship.Place(warpArrival.position, warpArrival.eulerAngles.y);
            }
            else if (from != null)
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
            Hud.Banner(chapter == 2 ? "THE VERDANT REACH" : "THE BLOOM SECTOR", chapter == 2 ? "Chapter 2  ·  galaxy map" : "Galaxy map", 2.2f, chapter == 2 ? Hud.Mint : Hud.Sky);
            UpdateInfo();

            Invoke(chapter == 2 ? nameof(Story2) : nameof(Story), 1.2f);
        }

        private void UpdateInfo()
        {
            GameFlow flow = GameFlow.Instance;
            if (chapter == 2) { UpdateInfo2(); return; }
            LevelInfo next = Levels.CurrentIn(1);
            string goal = next == null ? (Levels.ChapterUnlocked(2) ? "The warp gate is open: fly through it to the Verdant Reach (Chapter 2)!" : "Every world is blooming again. Hunt for the last star-shards!")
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
                // The new power gets its illustrated story chapter first (once), then Pip talks.
                BloomBeyond.Story.StoryChapters.Play("core_" + Mathf.Min(cores, 3), () => Dialogue.Play(Pip, Hud.Sky, lines));
            }
            else if (flow.IsCleared("F") && !d.endingSeen)
            {
                d.endingSeen = true;
                flow.Save();
            }
            else if (flow.IsCleared("F") && !StoryFlags.Has(Flag2Gate))
            {
                StoryFlags.Set(Flag2Gate);
                Dialogue.Play(Pip, Hud.Sky, new[]
                {
                    "Botanist! The sprout from the Warden's seed... its first leaf is pointing at the warp gate. And the gate just switched ON.",
                    "Something on the other side is calling for help. A whole sector, the Verdant Reach, and its star-heart is fading.",
                    "And the toads of Glimmermarsh swear King Grogg's tracks lead right up to the gate. Mud. Thorns. A dropped crown-jewel.",
                    "Fly through the gate whenever you're ready. Chapter 2 starts there!",
                });
            }
        }

        // ================= Chapter 2: the Verdant Reach =================

        public const string Flag2Gate = "ch2_gate_told", Flag2Intro = "ch2_intro_seen";

        private void UpdateInfo2()
        {
            GameFlow flow = GameFlow.Instance;
            LevelInfo next = Levels.CurrentIn(2);
            string goal = next == null ? "The Evergreen Heart beats again! Hunt for the Reach's last star-shards."
                : next.IsFinale ? "Fly to the Withered Crown and face the Wilt King!"
                : $"Next: {next.Title} ({next.Label}). Beat {next.BossName}.";
            Hud.SetObjective(goal);
            Hud.SetInfo($"Verdant Seeds: {flow.VerdantSeeds}/{Levels.MainLevelsIn(2)}     Hearts: {flow.MaxHearts}     Power Cores: {flow.PowerCores}/{Levels.MainLevelCount}" +
                        "\nEach Verdant Seed grows you an extra heart.   The warp gate leads back to the Bloom Sector.");
        }

        private void Story2()
        {
            GameFlow flow = GameFlow.Instance;
            SaveData d = flow.Data;
            if (!StoryFlags.Has(Flag2Intro))
            {
                StoryFlags.Set(Flag2Intro);
                d.seedsAnnounced = flow.VerdantSeeds;
                flow.Save();
                // The chapter's illustrated opening, then PIP gets you oriented.
                BloomBeyond.Story.StoryChapters.Play("chapter2", () => Dialogue.Play(Pip, Hud.Sky, new[]
                {
                    "Warp complete! Welcome to the Verdant Reach. Ooh. It's... greener than the readings said. And browner. Mostly browner.",
                    "Its star-heart, the Evergreen Heart, grows inside a giant world-tree: the Withered Crown. Something is draining it dry.",
                    "Corvus sent a message: \"The Wilt King. He calls himself a gardener. He is not. Watch the three worlds he's poisoning.\"",
                    "Each world's boss guards a VERDANT SEED. Bring all three to the Crown and it might bloom again.",
                    "Oh, and I'm picking up toad-frequency chatter. Lots of 'ribbit'. Lots of 'by order of the Collector'.",
                    "...Remember the empty mud-throne back in Glimmermarsh? I have a bad feeling I know who's wearing that new crown.",
                    "Coralume first: the reef world. Fly close and press E to land.",
                }));
                return;
            }

            int seeds = flow.VerdantSeeds;
            if (seeds > d.seedsAnnounced)
            {
                d.seedsAnnounced = seeds;
                flow.Save();
                string[] lines = seeds switch
                {
                    1 => new[]
                    {
                        "Verdant Seed number one! It's warm. And... is it purring? I think it's purring.",
                        "And look at your hearts: the seed took root in you. One more heart!",
                        "Next stop: Frostveil, the snow world. Lumen's home! The moths there have gone quiet...",
                    },
                    2 => new[]
                    {
                        "Two Verdant Seeds! Your hearts keep growing. So does my respect.",
                        "Next: Clockwood. A forest of gears. Somebody wound it up and threw away the key.",
                        "Corvus says the Wilt King built that place's guardian. Ticks a lot. Bites more.",
                    },
                    _ => new[]
                    {
                        "All three Verdant Seeds! The Withered Crown is open.",
                        "The Wilt King is waiting inside the world-tree. He's been drinking its heart for a long time.",
                        "Plant the seeds, Botanist. Then show him what a REAL gardener does.",
                    },
                };
                BloomBeyond.Story.StoryChapters.Play("seed_" + Mathf.Min(seeds, 3), () => Dialogue.Play(Pip, Hud.Sky, lines));
            }
        }
    }
}

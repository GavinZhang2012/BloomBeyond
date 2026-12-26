using UnityEngine;

namespace BloomBeyond.Core
{
    /// <summary>One level of the game: a planet stage plus its boss arena.</summary>
    public sealed class LevelInfo
    {
        public string Id;            // "1-1", "1-2", "1-3", "F"
        public string Title;         // "Glimmermarsh"
        public string Kind;          // "swamp world" (galaxy map subtitle)
        public string PlanetScene;
        public string ArenaScene;
        public string BossName;
        public string Requires;      // Level that must be cleared first (null = always open).
        public string RewardMove;    // Move unlocked on first clear (null = none).
        public string RewardText;    // "POWER CORE #1"
        public bool IsFinale;
        public Color Color;
        public int Chapter = 1;      // 1 = the Bloom Sector, 2 = the Verdant Reach.

        public string Label => IsFinale ? (Chapter == 1 ? "FINALE" : $"CHAPTER {Chapter} FINALE") : "WORLD " + Id;
        /// <summary>The galaxy map this level is reached from (and returns to).</summary>
        public string GalaxyScene => Levels.GalaxyForChapter(Chapter);
        /// <summary>What a chapter's levels reward: Power Cores (chapter 1), Verdant Seeds (chapter 2).</summary>
        public string RewardName => Chapter == 1 ? "Power Core" : "Verdant Seed";
    }

    /// <summary>
    /// The whole game's structure in one place: which levels exist, their scenes, their order
    /// and what each one unlocks. The galaxy map, planet stages and arenas all read from here.
    ///
    ///   Title -> Galaxy Map -> Planet stage -> Boss arena -> back to the Galaxy Map
    ///   CHAPTER 1, the Bloom Sector:
    ///   1-1 Glimmermarsh -> 1-2 Cinder-4 -> 1-3 Whisper-Ring -> Finale: the Hollow Core -> Ending
    ///   CHAPTER 2, the Verdant Reach (opens after the Hollow Core; its own galaxy map, reached by the warp gate):
    ///   2-1 Coralume -> 2-2 Frostveil -> 2-3 Clockwood -> Finale: the Withered Crown -> Ending_Ch2
    /// </summary>
    public static class Levels
    {
        public const string TitleScene = "Title";
        public const string GalaxyScene = "GalaxyMap";
        public const string EndingScene = "Ending";
        public const string GalaxyScene2 = "GalaxyMap_Ch2";
        public const string EndingScene2 = "Ending_Ch2";
        public const int Chapters = 2;

        public static string GalaxyForChapter(int chapter) => chapter == 2 ? GalaxyScene2 : GalaxyScene;
        public static string EndingForChapter(int chapter) => chapter == 2 ? EndingScene2 : EndingScene;
        public static bool IsGalaxyScene(string scene) => scene == GalaxyScene || scene == GalaxyScene2;
        public static bool IsEndingScene(string scene) => scene == EndingScene || scene == EndingScene2;

        /// <summary>Chapter 2 opens once chapter 1's finale (the Hollow Core) is cleared.</summary>
        public static bool ChapterUnlocked(int chapter) =>
            chapter <= 1 || (GameFlow.Instance != null && GameFlow.Instance.IsCleared(FinaleOf(chapter - 1)?.Id ?? ""));

        public static LevelInfo FinaleOf(int chapter)
        {
            foreach (LevelInfo l in All) if (l.Chapter == chapter && l.IsFinale) return l;
            return null;
        }

        /// <summary>The galaxy map to go back to: the one of the last level you visited.</summary>
        public static string HomeGalaxy
        {
            get
            {
                LevelInfo l = GameFlow.Instance != null ? Get(GameFlow.Instance.Data.lastLevel) : null;
                return l != null ? l.GalaxyScene : GalaxyScene;
            }
        }
        /// <summary>The first landing on Glimmermarsh: ambushed with no attacks, rescued and trained by Corvus.</summary>
        public const string ColdOpenScene = "Story_1-1_ColdOpen";
        /// <summary>Cinder-4's mid-level side fight (reached through the lava maze): magma slimes and Clinker the slag golem.</summary>
        public const string EmberPassScene = "Fight_1-2_EmberPass";

        public const int ShardsPerLevel = 3;
        public const int HeartUpgradeCost = 25;
        public const int MaxHeartUpgrades = 3;
        public const int BaseHearts = 5;

        public static readonly LevelInfo[] All =
        {
            new LevelInfo
            {
                Id = "1-1", Title = "Glimmermarsh", Kind = "glowing swamp world",
                PlanetScene = "Planet_1-1_Glimmermarsh", ArenaScene = "Arena_1-1_MarshToad",
                BossName = "Marsh-Toad Bandit", Requires = null, RewardText = "POWER CORE #1",
                Color = new Color(0.4f, 1f, 0.75f),
            },
            new LevelInfo
            {
                Id = "1-2", Title = "Cinder-4", Kind = "volcanic canyon world",
                PlanetScene = "Planet_1-2_Cinder4", ArenaScene = "Arena_1-2_MagmaBeetle",
                BossName = "Magma Beetle", Requires = "1-1", RewardMove = null, RewardText = "POWER CORE #2",
                Color = new Color(1f, 0.55f, 0.3f),
            },
            new LevelInfo
            {
                Id = "1-3", Title = "Whisper-Ring", Kind = "floating cloud world",
                PlanetScene = "Planet_1-3_WhisperRing", ArenaScene = "Arena_1-3_StormCrow",
                BossName = "Storm-Crow Rival", Requires = "1-2", RewardText = "POWER CORE #3",
                Color = new Color(0.7f, 0.8f, 1f),
            },
            new LevelInfo
            {
                Id = "F", Title = "The Hollow Core", Kind = "the sector's dying star-heart",
                PlanetScene = "Planet_F_HollowCore", ArenaScene = "Arena_F_HollowWarden",
                BossName = "Hollow Warden", Requires = "1-3", RewardText = "THE HOLLOW CORE",
                IsFinale = true, Color = new Color(0.8f, 0.6f, 1f),
            },

            // ---------------- CHAPTER 2: THE VERDANT REACH ----------------
            new LevelInfo
            {
                Id = "2-1", Title = "Coralume", Kind = "glowing reef world", Chapter = 2,
                PlanetScene = "Planet_2-1_Coralume", ArenaScene = "Arena_2-1_Clawdette",
                BossName = "Captain Clawdette", Requires = "F", RewardText = "VERDANT SEED #1",
                Color = new Color(0.35f, 0.85f, 1f),
            },
            new LevelInfo
            {
                Id = "2-2", Title = "Frostveil", Kind = "snowbound moth world", Chapter = 2,
                PlanetScene = "Planet_2-2_Frostveil", ArenaScene = "Arena_2-2_Rimefang",
                BossName = "Rimefang", Requires = "2-1", RewardText = "VERDANT SEED #2",
                Color = new Color(0.75f, 0.9f, 1f),
            },
            new LevelInfo
            {
                Id = "2-3", Title = "Clockwood", Kind = "clockwork forest world", Chapter = 2,
                PlanetScene = "Planet_2-3_Clockwood", ArenaScene = "Arena_2-3_TickTock",
                BossName = "Tick-Tock Mantis", Requires = "2-2", RewardText = "VERDANT SEED #3",
                Color = new Color(1f, 0.75f, 0.35f),
            },
            new LevelInfo
            {
                Id = "2F", Title = "The Withered Crown", Kind = "the Reach's dying world-tree", Chapter = 2,
                PlanetScene = "Planet_2F_WitheredCrown", ArenaScene = "Arena_2F_WiltKing",
                BossName = "Wilt King", Requires = "2-3", RewardText = "THE EVERGREEN HEART",
                IsFinale = true, Color = new Color(0.55f, 1f, 0.45f),
            },
        };

        /// <summary>Chapter 1's three main planets (each gives a Power Core).</summary>
        public static int MainLevelCount => MainLevelsIn(1);

        /// <summary>The main (non-finale) planets of one chapter.</summary>
        public static int MainLevelsIn(int chapter)
        {
            int n = 0;
            foreach (LevelInfo l in All) if (l.Chapter == chapter && !l.IsFinale) n++;
            return n;
        }

        public static int TotalShards => All.Length * ShardsPerLevel;

        /// <summary>Star-shards a chapter holds (3 per level).</summary>
        public static int ShardsIn(int chapter)
        {
            int n = 0;
            foreach (LevelInfo l in All) if (l.Chapter == chapter) n += ShardsPerLevel;
            return n;
        }

        /// <summary>The first unlocked, uncleared level of one chapter (where its story continues), or null.</summary>
        public static LevelInfo CurrentIn(int chapter)
        {
            foreach (LevelInfo l in All)
                if (l.Chapter == chapter && IsUnlocked(l.Id) && GameFlow.Instance != null && !GameFlow.Instance.IsCleared(l.Id)) return l;
            return null;
        }

        public static LevelInfo Get(string id)
        {
            foreach (LevelInfo l in All) if (l.Id == id) return l;
            return null;
        }

        public static LevelInfo ByScene(string sceneName)
        {
            foreach (LevelInfo l in All) if (l.PlanetScene == sceneName || l.ArenaScene == sceneName) return l;
            return null;
        }

        public static bool IsArenaScene(string sceneName)
        {
            foreach (LevelInfo l in All) if (l.ArenaScene == sceneName) return true;
            return false;
        }

        public static bool IsPlanetScene(string sceneName)
        {
            foreach (LevelInfo l in All) if (l.PlanetScene == sceneName) return true;
            return false;
        }

        /// <summary>The level this one unlocks (null for the finale).</summary>
        public static LevelInfo Next(string id)
        {
            foreach (LevelInfo l in All) if (l.Requires == id) return l;
            return null;
        }

        public static bool IsUnlocked(string id)
        {
            LevelInfo l = Get(id);
            if (l == null) return false;
            return string.IsNullOrEmpty(l.Requires) || (GameFlow.Instance != null && GameFlow.Instance.IsCleared(l.Requires));
        }

        /// <summary>The first unlocked level that isn't cleared yet (where the story continues), or null.</summary>
        public static LevelInfo Current()
        {
            foreach (LevelInfo l in All)
                if (IsUnlocked(l.Id) && GameFlow.Instance != null && !GameFlow.Instance.IsCleared(l.Id)) return l;
            return null;
        }
    }
}

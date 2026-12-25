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

        public string Label => IsFinale ? "FINALE" : "WORLD " + Id;
    }

    /// <summary>
    /// The whole game's structure in one place: which levels exist, their scenes, their order
    /// and what each one unlocks. The galaxy map, planet stages and arenas all read from here.
    ///
    ///   Title -> Galaxy Map -> Planet stage -> Boss arena -> back to the Galaxy Map
    ///   1-1 Glimmermarsh -> 1-2 Cinder-4 -> 1-3 Whisper-Ring -> Finale: the Hollow Core -> Ending
    /// </summary>
    public static class Levels
    {
        public const string TitleScene = "Title";
        public const string GalaxyScene = "GalaxyMap";
        public const string EndingScene = "Ending";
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
        };

        /// <summary>The three main planets (each gives a Power Core).</summary>
        public static int MainLevelCount => All.Length - 1;

        public static int TotalShards => All.Length * ShardsPerLevel;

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

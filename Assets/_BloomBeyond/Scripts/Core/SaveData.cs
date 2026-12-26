using System;
using System.Collections.Generic;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Everything that gets written to the save file. [Serializable] lets JsonUtility turn it into
    /// JSON text and back (Godot: a Dictionary you'd store with JSON.stringify / FileAccess).
    /// Only plain fields are saved: no properties, no dictionaries.
    /// New fields simply start at their default value when an older save is loaded.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 2;
        public List<string> clearedLevels = new List<string>();   // e.g. "1-1"
        public List<string> unlockedMoves = new List<string>();   // e.g. "dash"
        public int coins;
        public int starShards;

        /// <summary>IDs of coins / star-shards already picked up, so they don't come back ("1-1:coin:7").</summary>
        public List<string> collected = new List<string>();

        /// <summary>Extra hearts bought at the Bloom Station.</summary>
        public int heartUpgrades;

        /// <summary>Bloom Station: upgrades and blade colors you own (ids from Shop), supplies you carry, your blade.</summary>
        public List<string> shopOwned = new List<string>();
        public int nectars;
        public int reviveSeeds;
        public string bladeSkin = "";

        /// <summary>The planet you visited last (the ship appears next to it on the galaxy map).</summary>
        public string lastLevel = "";

        /// <summary>How many Power Cores PIP has already congratulated you on (galaxy map story beats).</summary>
        public int coresAnnounced;
        public int seedsAnnounced;        // Chapter 2: Verdant Seeds PIP has already celebrated.

        public bool introSeen;
        public bool endingSeen;

        /// <summary>Side quests the player has accepted, and ones they've finished (ids from SideQuests).</summary>
        public List<string> questsStarted = new List<string>();
        public List<string> questsCompleted = new List<string>();

        /// <summary>Optional combat upgrades earned from side quests (ids from PlayerUpgrades).</summary>
        public List<string> upgrades = new List<string>();

        /// <summary>One-off story beats already played ("corvusMet", "corvusRevealed"...; see StoryFlags).</summary>
        public List<string> storyFlags = new List<string>();
    }
}

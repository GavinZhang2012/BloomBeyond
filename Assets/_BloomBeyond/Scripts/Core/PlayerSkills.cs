using System.Collections.Generic;

namespace BloomBeyond.Core
{
    /// <summary>The player's combat moves: an arcade "WASD + J/K/L" layout (see Docs/GameDesignDocument.md).</summary>
    public enum Skill
    {
        Rush,     // J (or left click): light rush combo, reflects shots, Down + J in the air = pogo
        KiBlast,  // K: Seed Shot; hold K (or Down + K) for a Bloom Beam that costs Bloom Energy
        Heavy,    // L: Vanish Strike, a heavy knockback hit that breaks armor (Shift right after = chase)
        Dash,     // Shift: Flash-Step, an instant dash with i-frames and afterimages
        Burst,    // I / U: hold to charge the Bloom Gauge, tap when full for Star-Bloom Burst
    }

    /// <summary>
    /// One place that answers "can the player use this move yet?".
    /// Unlocks are stored in the save file (SaveData.unlockedMoves), so they survive quitting.
    /// SandboxAll turns everything on without saving (the test room and the F3 dev key).
    /// </summary>
    public static class PlayerSkills
    {
        public static readonly Skill[] All = { Skill.Rush, Skill.KiBlast, Skill.Heavy, Skill.Dash, Skill.Burst };

        /// <summary>Everything unlocked for now, not saved (test room / dev key).</summary>
        public static bool SandboxAll { get; set; }

        /// <summary>The id stored in the save file. Kept from the older layout so existing saves keep their unlocks.</summary>
        public static string Id(Skill s)
        {
            switch (s)
            {
                case Skill.Rush: return "slash";
                case Skill.KiBlast: return "kiblast";
                case Skill.Heavy: return "smash";
                case Skill.Dash: return "dash";
                default: return "burst";
            }
        }

        /// <summary>The key shown on the HUD.</summary>
        public static string Key(Skill s)
        {
            switch (s)
            {
                case Skill.Rush: return "J";
                case Skill.KiBlast: return "K";
                case Skill.Heavy: return "L";
                case Skill.Dash: return "Shift";
                default: return "I";
            }
        }

        public static string Name(Skill s)
        {
            switch (s)
            {
                case Skill.Rush: return "Rush Combo";
                case Skill.KiBlast: return "Seed Shot";
                case Skill.Heavy: return "Vanish Strike";
                case Skill.Dash: return "Flash-Step";
                default: return "Star-Bloom Burst";
            }
        }

        /// <summary>How to use it, for unlock messages.</summary>
        public static string Hint(Skill s)
        {
            switch (s)
            {
                case Skill.Rush: return "Tap J for a rush combo. It hits shots back too. Down + J in the air bounces.";
                case Skill.KiBlast: return "K fires seed shots. Hold K (or Down + K) for a Bloom Beam.";
                case Skill.Heavy: return "L: a heavy blow that cracks armor. Press Shift right after to chase!";
                case Skill.Dash: return "Shift: flash-step through attacks.";
                default: return "Hold I to charge the Bloom Gauge, tap I when it's full to burst.";
            }
        }

        public static bool Has(Skill s)
        {
            if (SandboxAll) return true;
            GameFlow flow = GameFlow.Instance;
            return flow != null && flow.HasMove(Id(s));
        }

        /// <summary>Unlocks and saves. Returns true if it was new.</summary>
        public static bool Unlock(Skill s)
        {
            GameFlow flow = GameFlow.Ensure();
            if (flow.HasMove(Id(s))) return false;
            flow.UnlockMove(Id(s));
            return true;
        }

        /// <summary>
        /// Gives the moves the player has earned by their progress. Returns the ones that are new.
        /// TEMPORARY (until the story beats exist): J and K are free from the start (Corvus will teach
        /// them), L comes with clearing 1-1 (the Rock Nomads), I with two Star-Seeds.
        /// Shift still comes from beating the Magma Beetle (Levels.cs, RewardMove "dash").
        /// </summary>
        public static List<Skill> SyncWithProgress(GameFlow flow)
        {
            var added = new List<Skill>();
            void Give(Skill s)
            {
                if (flow.Data.unlockedMoves.Contains(Id(s))) return;
                flow.Data.unlockedMoves.Add(Id(s));
                added.Add(s);
            }

            Give(Skill.Rush);
            Give(Skill.KiBlast);
            if (flow.IsCleared("1-1")) Give(Skill.Heavy);
            if (flow.PowerCores >= 2) Give(Skill.Burst);
            return added;
        }
    }
}

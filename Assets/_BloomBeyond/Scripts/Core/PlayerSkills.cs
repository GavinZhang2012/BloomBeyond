using System.Collections.Generic;

namespace BloomBeyond.Core
{
    /// <summary>
    /// The player's combat moves: an arcade "WASD + J/K/L" layout (see Docs/GameDesignDocument.md).
    /// J and I are basic moves. K, L and ; are SKILLS: each has a cooldown, shown on the HUD's skill bar.
    /// </summary>
    public enum Skill
    {
        Rush,     // J (or left click): light rush combo, reflects shots, Down + J in the air = pogo
        KiBlast,  // K (skill, short cooldown): Seed Shot; hold K (or Down + K) for a Bloom Beam that costs Bloom Energy
        Heavy,    // L (skill, short cooldown): Vanish Strike, a heavy knockback hit that breaks armor (Shift right after = chase)
        Dash,     // Shift: Flash-Step, an instant dash with i-frames and afterimages
        Burst,    // I / U: tap when the Bloom Gauge is full for Star-Bloom Burst (holding I charges, see Charge)
        Ultimate, // ; (ultimate skill, long cooldown): Bloom Supernova, a huge blast that hits every enemy around
        Charge,   // I / U held: Charge Aura, fills the Bloom Gauge (taught by Corvus). Shares the I box on the HUD with Burst.

        // ---- Combo moves (taught by Sensei Obsidian on Cinder-4, the second island) ----
        MeteorSmash,   // W + Shift + J: leap, hang, dive and slam a shockwave out both sides
        RisingDragon,  // W + J (as you jump): a launching uppercut into an air combo
        CometRush,     // Shift + J: dash-punch through enemies, ending in a knockback finisher
        SpiritBarrage, // Shift + K: hover and fire a volley of ki shots
        PhantomStep,   // Shift + L: vanish behind the nearest enemy and smash them the other way
    }

    /// <summary>Whoever can answer "how long until this skill is ready?" (the player's PlayerCombat).</summary>
    public interface ISkillCooldowns
    {
        /// <summary>Seconds left before the skill can be used again (0 = ready).</summary>
        float CooldownLeft(Skill skill);
        /// <summary>The skill's full cooldown in seconds (0 = it has none).</summary>
        float CooldownLength(Skill skill);
    }

    /// <summary>
    /// One place that answers "can the player use this move yet?".
    /// Unlocks are stored in the save file (SaveData.unlockedMoves), so they survive quitting.
    /// SandboxAll turns everything on without saving (the test room and the F3 dev key).
    /// </summary>
    public static class PlayerSkills
    {
        public static readonly Skill[] All = { Skill.Rush, Skill.KiBlast, Skill.Heavy, Skill.Dash, Skill.Burst, Skill.Ultimate };

        /// <summary>The five combo moves (not on the HUD skill bar; Sensei Obsidian teaches them all at once).</summary>
        public static readonly Skill[] Combos = { Skill.MeteorSmash, Skill.RisingDragon, Skill.CometRush, Skill.SpiritBarrage, Skill.PhantomStep };

        public static bool IsCombo(Skill s) => System.Array.IndexOf(Combos, s) >= 0;

        /// <summary>The active player's cooldowns (set by PlayerCombat while it exists).</summary>
        public static ISkillCooldowns Cooldowns { get; set; }

        public static float CooldownLeft(Skill s) => Cooldowns != null ? Cooldowns.CooldownLeft(s) : 0f;
        public static float CooldownLength(Skill s) => Cooldowns != null ? Cooldowns.CooldownLength(s) : 0f;

        /// <summary>K, L and ; are skills (they have cooldowns); J, Shift and I are basic moves.</summary>
        public static bool IsSkill(Skill s) => s == Skill.KiBlast || s == Skill.Heavy || s == Skill.Ultimate;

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
                case Skill.Ultimate: return "ultimate";
                case Skill.Charge: return "charge";
                case Skill.MeteorSmash: return "combo-meteor";
                case Skill.RisingDragon: return "combo-rising";
                case Skill.CometRush: return "combo-comet";
                case Skill.SpiritBarrage: return "combo-barrage";
                case Skill.PhantomStep: return "combo-phantom";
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
                case Skill.Ultimate: return ";";
                case Skill.MeteorSmash: return "W+Shift+J";
                case Skill.RisingDragon: return "W+J";
                case Skill.CometRush: return "Shift+J";
                case Skill.SpiritBarrage: return "Shift+K";
                case Skill.PhantomStep: return "Shift+L";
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
                case Skill.Ultimate: return "Bloom Supernova";
                case Skill.Charge: return "Charge Aura";
                case Skill.MeteorSmash: return "Meteor Smash";
                case Skill.RisingDragon: return "Rising Dragon";
                case Skill.CometRush: return "Comet Rush";
                case Skill.SpiritBarrage: return "Spirit Barrage";
                case Skill.PhantomStep: return "Phantom Step";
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
                case Skill.Heavy: return Has(Skill.Dash)   // Don't mention the chase before Shift exists.
                    ? "L: a heavy blow that cracks armor. Press Shift right after to chase!"
                    : "L: a heavy blow that cracks armor and knocks enemies flying.";
                case Skill.Dash: return Has(Skill.Heavy)
                    ? "Shift: flash-step through attacks. Right after an L hit, it chases the enemy!"
                    : "Shift: flash-step through attacks.";
                case Skill.Ultimate: return "Your ultimate! Press ; to blast every enemy around you. Then it needs a long rest.";
                case Skill.Charge: return "Hold I to gather Bloom Energy (you can't move while you do). Landing hits fills it too.";
                case Skill.MeteorSmash: return "Hold W and Shift, then J: leap up and SLAM down. The shockwave hits both sides and breaks armor.";
                case Skill.RisingDragon: return "Hold W and press J as you jump: a rising uppercut that launches enemies. Follow up with J in the air!";
                case Skill.CometRush: return "Shift + J: a dash punch that blasts straight through enemies and knocks the last one flying.";
                case Skill.SpiritBarrage: return "Shift + K: hover and fire a rapid volley of ki shots.";
                case Skill.PhantomStep: return "Shift + L: vanish behind the nearest enemy and smash them the other way. Breaks armor.";
                default: return "Hold I to charge the Bloom Gauge, tap I when it's full to burst.";
            }
        }

        /// <summary>
        /// A scene script deciding exactly which moves work right now, whatever the save says (the cold
        /// open: none, then J, then J + K as Corvus teaches them). Null = normal. Never saved.
        /// </summary>
        public static Skill[] Forced { get; set; }

        /// <summary>True while the player hasn't learned a single attack (before Corvus's training).</summary>
        public static bool NoMovesYet => !Has(Skill.Rush) && !Has(Skill.KiBlast);

        /// <summary>Holding I charges the gauge (Corvus's lesson; the burst implies it).</summary>
        public static bool CanCharge => Has(Skill.Charge) || Has(Skill.Burst);

        public static bool Has(Skill s)
        {
            if (Forced != null) return System.Array.IndexOf(Forced, s) >= 0;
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
        ///   J and K: Corvus teaches them in the cold open (StoryFlags.TrainingDone). A brand-new game has NO attacks.
        ///   Shift (dash) and holding I (charge) are taught by Corvus too.
        ///   L comes with clearing 1-1 (the Rock Nomads), the I burst with two Star-Seeds, ; (ultimate) with all three (beating 1-3).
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

            // Saves from before the cold open existed (already past 1-1) count as trained.
            if (flow.Data.clearedLevels.Count > 0 && !flow.Data.storyFlags.Contains(StoryFlags.TrainingDone))
            {
                flow.Data.storyFlags.Add(StoryFlags.ColdOpenDone);
                flow.Data.storyFlags.Add(StoryFlags.CorvusMet);
                flow.Data.storyFlags.Add(StoryFlags.TrainingDone);
            }
            if (!flow.Data.storyFlags.Contains(StoryFlags.TrainingDone))
            {
                // Older builds handed J and K out on a fresh game: take them back until Corvus teaches them.
                flow.Data.unlockedMoves.Remove(Id(Skill.Rush));
                flow.Data.unlockedMoves.Remove(Id(Skill.KiBlast));
                return added;
            }
            Give(Skill.Rush);
            Give(Skill.KiBlast);
            Give(Skill.Dash);
            Give(Skill.Charge);
            if (flow.IsCleared("1-1")) Give(Skill.Heavy);
            if (flow.PowerCores >= 2) Give(Skill.Burst);
            if (flow.IsCleared("1-3")) Give(Skill.Ultimate);
            return added;
        }
    }
}

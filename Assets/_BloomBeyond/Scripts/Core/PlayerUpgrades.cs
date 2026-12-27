namespace BloomBeyond.Core
{
    /// <summary>Optional combat upgrades, one per side quest.</summary>
    public enum Upgrade
    {
        TwinPetalCharge,  // Glimmermarsh: holding I charges the Bloom Gauge 40% faster.            (WIRED UP)
        EmberKnuckles,    // Cinder-4 (The Iron Duel): L +1 damage, plus a shockwave when L cracks armor.  (WIRED UP)
        GoldenSeedCore,   // Whisper-Ring (The Sky Gauntlet): the Bloom Gauge stores a second burst.    (WIRED UP)
        // ---- Chapter 2 (the Verdant Reach) side quests ----
        HeartwoodBark,    // Coralume (The Tide Trial): +1 max heart.                                    (WIRED UP: GameFlow.MaxHearts)
        FrostbiteSeeds,   // Frostveil (The Aurora Trial): K shots and beams do +1 damage.               (WIRED UP: PlayerCombat)
        MainspringCoil,   // Clockwood (The Mainspring Trial): holding I charges 30% faster (stacks).    (WIRED UP: PlayerCombat)
    }

    /// <summary>
    /// Saved upgrade flags (SaveData.upgrades). Unlike moves, the test room's "everything unlocked"
    /// sandbox does NOT turn these on, so the side-quest reward can be felt there.
    /// </summary>
    public static class PlayerUpgrades
    {
        public static readonly Upgrade[] All =
        {
            Upgrade.TwinPetalCharge, Upgrade.EmberKnuckles, Upgrade.GoldenSeedCore,
            Upgrade.HeartwoodBark, Upgrade.FrostbiteSeeds, Upgrade.MainspringCoil,
        };

        /// <summary>How much faster holding I charges with Twin-Petal Charge.</summary>
        public const float TwinPetalChargeBonus = 1.4f;
        /// <summary>How much faster again with the Mainspring Coil (multiplies with Twin-Petal).</summary>
        public const float MainspringCoilBonus = 1.3f;

        public static bool HasTwinPetalCharge => Has(Upgrade.TwinPetalCharge);
        public static bool HasEmberKnuckles => Has(Upgrade.EmberKnuckles);
        public static bool HasGoldenSeedCore => Has(Upgrade.GoldenSeedCore);
        public static bool HasHeartwoodBark => Has(Upgrade.HeartwoodBark);
        public static bool HasFrostbiteSeeds => Has(Upgrade.FrostbiteSeeds);
        public static bool HasMainspringCoil => Has(Upgrade.MainspringCoil);

        public static string Id(Upgrade u)
        {
            switch (u)
            {
                case Upgrade.TwinPetalCharge: return "twin-petal-charge";
                case Upgrade.EmberKnuckles: return "ember-knuckles";
                case Upgrade.HeartwoodBark: return "heartwood-bark";
                case Upgrade.FrostbiteSeeds: return "frostbite-seeds";
                case Upgrade.MainspringCoil: return "mainspring-coil";
                default: return "golden-seed-core";
            }
        }

        public static string Name(Upgrade u)
        {
            switch (u)
            {
                case Upgrade.TwinPetalCharge: return "Twin-Petal Charge";
                case Upgrade.EmberKnuckles: return "Ember Knuckles";
                case Upgrade.HeartwoodBark: return "Heartwood Bark";
                case Upgrade.FrostbiteSeeds: return "Frostbite Seeds";
                case Upgrade.MainspringCoil: return "Mainspring Coil";
                default: return "Golden Seed Core";
            }
        }

        public static string Hint(Upgrade u)
        {
            switch (u)
            {
                case Upgrade.TwinPetalCharge: return "I charges 40% faster";
                case Upgrade.EmberKnuckles: return "L hits harder and guard-breaks send out a shockwave";
                case Upgrade.HeartwoodBark: return "+1 max heart";
                case Upgrade.FrostbiteSeeds: return "K shots and beams do +1 damage";
                case Upgrade.MainspringCoil: return "I charges 30% faster (stacks with Twin-Petal)";
                default: return "The Bloom Gauge holds two bursts";
            }
        }

        public static bool Has(Upgrade u)
        {
            GameFlow flow = GameFlow.Instance;
            return flow != null && flow.Data.upgrades.Contains(Id(u));
        }

        public static bool Grant(Upgrade u, bool save = true)
        {
            GameFlow flow = GameFlow.Ensure();
            if (flow.Data.upgrades.Contains(Id(u))) return false;
            flow.Data.upgrades.Add(Id(u));
            if (save) flow.Save();
            return true;
        }
    }
}

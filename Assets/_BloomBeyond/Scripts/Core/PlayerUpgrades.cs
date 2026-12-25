namespace BloomBeyond.Core
{
    /// <summary>Optional combat upgrades, one per side quest.</summary>
    public enum Upgrade
    {
        TwinPetalCharge,  // Glimmermarsh: holding I charges the Bloom Gauge 40% faster.            (WIRED UP)
        EmberKnuckles,    // Cinder-4: stronger L, plus a small shockwave when it breaks a guard.    (placeholder)
        GoldenSeedCore,   // Whisper-Ring: bigger Bloom Gauge (2 bursts stored / longer beam).       (placeholder)
    }

    /// <summary>
    /// Saved upgrade flags (SaveData.upgrades). Unlike moves, the test room's "everything unlocked"
    /// sandbox does NOT turn these on, so the side-quest reward can be felt there.
    /// </summary>
    public static class PlayerUpgrades
    {
        public static readonly Upgrade[] All = { Upgrade.TwinPetalCharge, Upgrade.EmberKnuckles, Upgrade.GoldenSeedCore };

        /// <summary>How much faster holding I charges with Twin-Petal Charge.</summary>
        public const float TwinPetalChargeBonus = 1.4f;

        public static bool HasTwinPetalCharge => Has(Upgrade.TwinPetalCharge);
        public static bool HasEmberKnuckles => Has(Upgrade.EmberKnuckles);
        public static bool HasGoldenSeedCore => Has(Upgrade.GoldenSeedCore);

        public static string Id(Upgrade u)
        {
            switch (u)
            {
                case Upgrade.TwinPetalCharge: return "twin-petal-charge";
                case Upgrade.EmberKnuckles: return "ember-knuckles";
                default: return "golden-seed-core";
            }
        }

        public static string Name(Upgrade u)
        {
            switch (u)
            {
                case Upgrade.TwinPetalCharge: return "Twin-Petal Charge";
                case Upgrade.EmberKnuckles: return "Ember Knuckles";
                default: return "Golden Seed Core";
            }
        }

        public static string Hint(Upgrade u)
        {
            switch (u)
            {
                case Upgrade.TwinPetalCharge: return "I charges 40% faster";
                case Upgrade.EmberKnuckles: return "L hits harder and guard-breaks send out a shockwave";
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

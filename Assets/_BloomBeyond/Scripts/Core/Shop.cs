using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Everything Mossy sells at the Bloom Station (galaxy map), and whether you own it.
    ///   Upgrades (keep forever): Heart Bloom (x3), Sunrise Sap, Thorn Seeds, Quick Sprout, Iron Bark.
    ///   Supplies (used up):      Healing Nectar (H in a fight), Revive Seed (automatic when knocked out).
    ///   Aura colors (looks):     Sunset, Frost, Starlight, and the free Classic (scarf + energy trail).
    /// The effects are applied in fights by ShopPerks (on the 2D player) and BladeSkin (the hero model).
    /// </summary>
    public static class Shop
    {
        public enum Section { Upgrade, Supply, Look }

        public class Item
        {
            public string Id, Name, Description;
            public int Price, Max = 1;
            public Section Section;
            public Color BladeColor;
        }

        public const string Heart = "heart", SunriseSap = "sunrise-sap", ThornSeeds = "thorn-seeds", QuickSprout = "quick-sprout", IronBark = "iron-bark";
        public const string Nectar = "nectar", Revive = "revive";
        public const string BladeClassic = "blade-classic", BladeSunset = "blade-sunset", BladeFrost = "blade-frost", BladeStar = "blade-star";

        /// <summary>Tuning for the upgrades.</summary>
        public const float SunriseSapEnergy = 50f, QuickSproutCooldown = 0.7f, IronBarkIFrames = 1.5f;
        public const int NectarHeal = 2, ReviveHearts = 3;

        public static readonly Item[] All =
        {
            new Item { Id = Heart, Name = "Heart Bloom", Price = Levels.HeartUpgradeCost, Max = Levels.MaxHeartUpgrades, Section = Section.Upgrade,
                       Description = "+1 heart in every fight. You can buy three." },
            new Item { Id = SunriseSap, Name = "Sunrise Sap", Price = 40, Section = Section.Upgrade,
                       Description = "Start every fight with half a Bloom Gauge, so a Bloom Beam (hold K) is ready right away." },
            new Item { Id = ThornSeeds, Name = "Thorn Seeds", Price = 45, Section = Section.Upgrade,
                       Description = "K seed shots do 2 damage instead of 1, and Bloom Beams do 4 instead of 3." },
            new Item { Id = QuickSprout, Name = "Quick Sprout", Price = 40, Section = Section.Upgrade,
                       Description = "Your skills K and L cool down 30% faster." },
            new Item { Id = IronBark, Name = "Iron Bark", Price = 30, Section = Section.Upgrade,
                       Description = "After you get hit, you stay untouchable 50% longer. Great against fast bosses." },
            new Item { Id = Nectar, Name = "Healing Nectar", Price = 15, Max = 3, Section = Section.Supply,
                       Description = "Press H in a fight to drink one: +2 hearts. Carry up to 3." },
            new Item { Id = Revive, Name = "Revive Seed", Price = 35, Max = 2, Section = Section.Supply,
                       Description = "When you would be knocked out, it blooms and brings you back with 3 hearts. Used up automatically. Carry up to 2." },
            new Item { Id = BladeClassic, Name = "Classic Cyan Aura", Price = 0, Section = Section.Look, BladeColor = new Color(0.6f, 2.4f, 1.5f),
                       Description = "Your trusty electric-cyan energy trail." },
            new Item { Id = BladeSunset, Name = "Sunset Aura", Price = 20, Section = Section.Look, BladeColor = new Color(3f, 1.1f, 0.4f),
                       Description = "An energy trail that glows like a Cinder-4 sunset." },
            new Item { Id = BladeFrost, Name = "Frost Aura", Price = 20, Section = Section.Look, BladeColor = new Color(0.6f, 1.6f, 3f),
                       Description = "Cool and icy blue, like the skies over Whisper-Ring." },
            new Item { Id = BladeStar, Name = "Starlight Aura", Price = 30, Section = Section.Look, BladeColor = new Color(3f, 2.5f, 0.9f),
                       Description = "Pure golden starlight. Very shiny. Very fancy." },
        };

        public static Item Get(string id)
        {
            foreach (Item i in All) if (i.Id == id) return i;
            return null;
        }

        private static SaveData Data => GameFlow.Instance != null ? GameFlow.Instance.Data : null;

        /// <summary>How many you have (hearts bought, supplies carried, 1/0 for upgrades and blades).</summary>
        public static int Count(string id)
        {
            SaveData d = Data;
            if (d == null) return 0;
            if (id == Heart) return d.heartUpgrades;
            if (id == Nectar) return d.nectars;
            if (id == Revive) return d.reviveSeeds;
            if (id == BladeClassic) return 1;
            return d.shopOwned != null && d.shopOwned.Contains(id) ? 1 : 0;
        }

        public static bool Has(string id) => Count(id) > 0;

        public static bool SoldOut(Item item) => item.Section != Section.Look && Count(item.Id) >= item.Max;

        /// <summary>Buys one (spends the coins and saves). Blades you already own are just equipped.</summary>
        public static bool Buy(Item item)
        {
            GameFlow flow = GameFlow.Instance;
            if (flow == null) return false;
            SaveData d = flow.Data;
            if (item.Section == Section.Look && Has(item.Id)) { d.bladeSkin = item.Id; flow.Save(); return true; }
            if (SoldOut(item) || !flow.SpendCoins(item.Price)) return false;
            if (d.shopOwned == null) d.shopOwned = new List<string>();
            switch (item.Id)
            {
                case Heart: d.heartUpgrades++; break;
                case Nectar: d.nectars++; break;
                case Revive: d.reviveSeeds++; break;
                default: if (!d.shopOwned.Contains(item.Id)) d.shopOwned.Add(item.Id); break;
            }
            if (item.Section == Section.Look) d.bladeSkin = item.Id;
            flow.Save();
            return true;
        }

        /// <summary>Uses up one supply (returns false if there's none).</summary>
        public static bool Use(string id)
        {
            SaveData d = Data;
            if (d == null) return false;
            if (id == Nectar && d.nectars > 0) { d.nectars--; GameFlow.Instance.Save(); return true; }
            if (id == Revive && d.reviveSeeds > 0) { d.reviveSeeds--; GameFlow.Instance.Save(); return true; }
            return false;
        }

        public static string EquippedBlade
        {
            get
            {
                SaveData d = Data;
                return d == null || string.IsNullOrEmpty(d.bladeSkin) ? BladeClassic : d.bladeSkin;
            }
        }

        /// <summary>A short line for the HUD: what you're carrying ("Nectar x2 (H)  Revive x1").</summary>
        public static string SuppliesLine()
        {
            var parts = new List<string>();
            if (Count(Nectar) > 0) parts.Add($"Nectar x{Count(Nectar)} (H)");
            if (Count(Revive) > 0) parts.Add($"Revive x{Count(Revive)}");
            return string.Join("    ", parts);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Data
{
    public enum BarterRewardType
    {
        Seeds   = 0,
        Decor   = 1,   // A decoration for the ship (id + name)
        Tool    = 2,   // A gardening tool (id + name), see ShipUpgrades for what each tool does
        Credits = 3,
    }

    /// <summary>
    /// One barter deal: "give me X of these plants and I'll give you Y".
    /// [Serializable] lets Unity save a plain C# class INSIDE another asset and show it in the
    /// Inspector (Godot: a sub-resource / an exported Dictionary in a Resource).
    /// Plain data classes like this use public fields; that's the normal Unity style for them.
    /// </summary>
    [Serializable]
    public class BarterOffer
    {
        [Tooltip("Unique id (used to remember one-time deals in the save file).")]
        public string id = "offer";
        public string title = "A fair swap";

        [Header("What they want")]
        [Tooltip("A specific plant. Leave empty to use the element/shape filters instead.")]
        public PlantData wantPlant;
        public bool anyElement = true;
        public Element wantElement;
        public bool anyShape = true;
        public Shape wantShape;
        public bool wantHybrid;
        public Mutation wantMinMutation = Mutation.None;
        [Min(1)] public int wantQty = 1;

        [Header("What you get")]
        public BarterRewardType rewardType = BarterRewardType.Seeds;
        public PlantData rewardPlant;
        [Min(1)] public int rewardQty = 1;
        public string rewardId;
        public string rewardName;

        [Header("Rules")]
        [Range(1, 5)] public int requiredLeaf = 1;
        public bool oneTime;

        /// <summary>Does this harvested plant count towards the deal?</summary>
        public bool Accepts(PlantKey key)
        {
            if (!key.IsValid || key.Plant.IsStarSeed) return false;
            if (wantPlant != null && key.Plant != wantPlant) return false;
            if (!anyElement && key.Plant.Element != wantElement) return false;
            if (!anyShape && key.Plant.Shape != wantShape) return false;
            if (wantHybrid && !key.Plant.IsHybrid) return false;
            return key.Mutation >= wantMinMutation;
        }

        public string DescribeWant()
        {
            string mut = wantMinMutation == Mutation.None ? "" : wantMinMutation == Mutation.Golden ? "Golden+ " : "Prismatic ";
            if (wantPlant != null) return $"{wantQty}x {mut}{wantPlant.PlantName}";
            string e = anyElement ? "" : wantElement + " ";
            string s = anyShape ? "plant" : wantShape.ToString();
            string h = wantHybrid ? "hybrid " : "";
            return $"{wantQty}x {mut}{e}{h}{s}";
        }

        public string DescribeReward()
        {
            switch (rewardType)
            {
                case BarterRewardType.Seeds: return $"{rewardQty}x {(rewardPlant != null ? rewardPlant.PlantName : "?")} seed";
                case BarterRewardType.Credits: return $"{rewardQty} credits";
                default: return rewardName;
            }
        }
    }

    /// <summary>
    /// Everything about one planet and its alien culture: what grows there, what they crave,
    /// their festival, friendship rewards and dialogue. One .asset file per planet.
    /// </summary>
    [CreateAssetMenu(fileName = "NewPlanet", menuName = "Bloom Beyond/Planet Data", order = 1)]
    public class PlanetData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string planetName = "New Planet";
        [SerializeField, TextArea(2, 4)] private string description;
        [SerializeField] private string speciesName = "Locals";
        [SerializeField, TextArea(2, 4)] private string speciesDescription;

        [Header("Trading")]
        [Tooltip("Plants from this biome. Selling a planet's own plant back to them pays only 0.5x.")]
        [SerializeField] private List<PlantData> nativeSeeds = new List<PlantData>();
        [SerializeField] private bool cravesElement = true;
        [SerializeField] private Element cravedElement;
        [SerializeField] private bool cravesShape;
        [SerializeField] private Shape cravedShape;
        [SerializeField] private bool cravedMustBeHybrid;
        [SerializeField] private string cravingDescription = "exotic plants";

        [Header("Friendship rewards")]
        [Tooltip("Unlocked for sale at the seed stall at Leaf 4 (Honored Guest).")]
        [SerializeField] private PlantData rareSeed;
        [SerializeField] private string exclusiveDecorId;
        [SerializeField] private string exclusiveDecorName;
        [SerializeField] private string plushieDecorId;
        [SerializeField] private string plushieName;

        [Header("Festival")]
        [SerializeField] private string festivalName;
        [Tooltip("The festival happens every N days (0 = no festival).")]
        [SerializeField, Min(0)] private int festivalEveryDays = 6;
        [SerializeField, Min(0)] private int festivalDayOffset = 3;
        [Tooltip("Plants of this element pay extra during the festival.")]
        [SerializeField] private Element festivalElement;

        [Header("Dialogue")]
        [Tooltip("One greeting per friendship Leaf (5 lines).")]
        [SerializeField] private string[] greetings = new string[5];
        [Tooltip("Cross-breeding hints the elder shares from Leaf 3 (Trusted Botanist).")]
        [SerializeField] private string[] breedingHints = Array.Empty<string>();
        [Tooltip("What they say at the Great Galactic Bloom.")]
        [SerializeField, TextArea(2, 4)] private string thankYouLine;

        [Header("Access")]
        [Tooltip("Ship upgrade needed to fly here (empty = always reachable).")]
        [SerializeField] private UpgradeData requiredUpgrade;
        [Tooltip("The Hollow Core: needs Leaf 4 with every other planet.")]
        [SerializeField] private bool isHollowCore;

        [Header("Barter")]
        [SerializeField] private List<BarterOffer> barterOffers = new List<BarterOffer>();

        // ---- Read-only access ----
        public string Id                 => name;
        public string PlanetName         => planetName;
        public string Description        => description;
        public string SpeciesName        => speciesName;
        public string SpeciesDescription => speciesDescription;
        public IReadOnlyList<PlantData> NativeSeeds => nativeSeeds;
        public string CravingDescription => cravingDescription;
        public PlantData RareSeed        => rareSeed;
        public string ExclusiveDecorId   => exclusiveDecorId;
        public string ExclusiveDecorName => exclusiveDecorName;
        public string PlushieDecorId     => plushieDecorId;
        public string PlushieName        => plushieName;
        public string FestivalName       => festivalName;
        public bool HasFestival          => festivalEveryDays > 0 && !string.IsNullOrEmpty(festivalName);
        public int FestivalEveryDays     => festivalEveryDays;
        public int FestivalDayOffset     => festivalDayOffset;
        public Element FestivalElement   => festivalElement;
        public IReadOnlyList<string> BreedingHints => breedingHints;
        public string ThankYouLine       => thankYouLine;
        public UpgradeData RequiredUpgrade => requiredUpgrade;
        public bool IsHollowCore         => isHollowCore;
        public IReadOnlyList<BarterOffer> BarterOffers => barterOffers;

        public bool IsNative(PlantData plant) => plant != null && nativeSeeds.Contains(plant);

        /// <summary>Does this culture crave this plant (pays 2x)?</summary>
        public bool Craves(PlantData plant)
        {
            if (plant == null || plant.IsStarSeed || IsNative(plant)) return false;
            if (cravesElement && plant.Element != cravedElement) return false;
            if (cravesShape && plant.Shape != cravedShape) return false;
            if (cravedMustBeHybrid && !plant.IsHybrid) return false;
            return cravesElement || cravesShape;
        }

        public string GetGreeting(int leaf)
        {
            if (greetings == null || greetings.Length == 0) return $"The {speciesName} wave hello.";
            string line = greetings[Mathf.Clamp(leaf - 1, 0, greetings.Length - 1)];
            return string.IsNullOrEmpty(line) ? $"The {speciesName} wave hello." : line;
        }
    }
}

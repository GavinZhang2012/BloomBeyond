using System.Collections.Generic;
using UnityEngine;

namespace BloomBeyond.Data
{
    /// <summary>
    /// The one "master list" asset: every plant, planet and upgrade, plus all the balance numbers
    /// (prices, multipliers, mutation odds, day length). Tweak the game's economy here.
    /// Godot equivalent: a big Resource you'd load in an Autoload.
    /// </summary>
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "Bloom Beyond/Game Database", order = 10)]
    public class GameDatabase : ScriptableObject
    {
        [Header("Content")]
        [SerializeField] private List<PlantData> plants = new List<PlantData>();
        [SerializeField] private List<PlanetData> planets = new List<PlanetData>();
        [SerializeField] private List<UpgradeData> upgrades = new List<UpgradeData>();
        [SerializeField] private PlantData starterSeed;
        [SerializeField] private PlantData starSeed;

        [Header("Progression")]
        [SerializeField, Min(1)] private int crossBreederLevel = 3;
        [Tooltip("Golden mutation chance at Gardener Level 1 ...")]
        [SerializeField, Range(0f, 1f)] private float mutationChanceMin = 0.05f;
        [Tooltip("... rising to this at the max level below.")]
        [SerializeField, Range(0f, 1f)] private float mutationChanceMax = 0.15f;
        [SerializeField, Min(2)] private int mutationMaxLevel = 10;
        [Tooltip("Share of mutations that are Prismatic instead of Golden.")]
        [SerializeField, Range(0f, 1f)] private float prismaticShare = 0.25f;

        [Header("Value")]
        [SerializeField, Min(1f)] private float goldenValue = 3f;
        [SerializeField, Min(1f)] private float prismaticValue = 6f;

        [Header("Alien pricing (multipliers on Base Value)")]
        [SerializeField] private float nativeMultiplier = 0.5f;
        [SerializeField] private float offWorldMultiplier = 1f;
        [SerializeField] private float cravedMultiplier = 2f;
        [SerializeField] private float requestMultiplier = 3f;
        [SerializeField] private float festivalBonus = 1.5f;
        [SerializeField] private float communityHubMultiplier = 1.5f;
        [Tooltip("The ship's quick-sell terminal. Lower than aliens on purpose, so trading is worth the trip.")]
        [SerializeField] private float shipQuickSellMultiplier = 0.6f;

        [Header("Friendship")]
        [Tooltip("Friendship points needed for Leaf 1..5.")]
        [SerializeField] private int[] leafThresholds = { 0, 15, 40, 80, 140 };
        [SerializeField, Range(0f, 1f)] private float regularSeedDiscount = 0.1f;

        [Header("Time")]
        [Tooltip("Real seconds per in-game day (requests refresh, festivals, mail).")]
        [SerializeField, Min(30f)] private float dayLengthSeconds = 480f;

        // ---- Read-only access ----
        public IReadOnlyList<PlantData> Plants => plants;
        public IReadOnlyList<PlanetData> Planets => planets;
        public IReadOnlyList<UpgradeData> Upgrades => upgrades;
        public PlantData StarterSeed => starterSeed;
        public PlantData StarSeed => starSeed;
        public int CrossBreederLevel => crossBreederLevel;
        public float NativeMultiplier => nativeMultiplier;
        public float OffWorldMultiplier => offWorldMultiplier;
        public float CravedMultiplier => cravedMultiplier;
        public float RequestMultiplier => requestMultiplier;
        public float FestivalBonus => festivalBonus;
        public float CommunityHubMultiplier => communityHubMultiplier;
        public float ShipQuickSellMultiplier => shipQuickSellMultiplier;
        public float RegularSeedDiscount => regularSeedDiscount;
        public float DayLengthSeconds => dayLengthSeconds;
        public IReadOnlyList<int> LeafThresholds => leafThresholds;

        // ---- Lookups ----
        public PlantData FindPlant(string id) => plants.Find(p => p != null && p.Id == id);
        public PlanetData FindPlanet(string id) => planets.Find(p => p != null && p.Id == id);
        public UpgradeData FindUpgrade(string id) => upgrades.Find(u => u != null && u.Id == id);
        public int IndexOf(PlantData plant) => plants.IndexOf(plant);

        /// <summary>The Element + Shape rule: which plant has this combination?</summary>
        public PlantData FindByTags(Element element, Shape shape) =>
            plants.Find(p => p != null && !p.IsStarSeed && p.Element == element && p.Shape == shape);

        /// <summary>Breedable plants (everything except the Star-Seed). 4 elements x 4 shapes = 16.</summary>
        public int DexSize
        {
            get
            {
                int n = 0;
                foreach (PlantData p in plants) if (p != null && !p.IsStarSeed) n++;
                return n;
            }
        }

        public float MutationValue(Mutation m) =>
            m == Mutation.Prismatic ? prismaticValue : m == Mutation.Golden ? goldenValue : 1f;

        /// <summary>Total mutation chance for this Gardener Level (5% -> 15% by default).</summary>
        public float MutationChance(int gardenerLevel)
        {
            float t = Mathf.InverseLerp(1, mutationMaxLevel, gardenerLevel);
            return Mathf.Lerp(mutationChanceMin, mutationChanceMax, t);
        }

        public float PrismaticShare => prismaticShare;

        /// <summary>Friendship Leaf (1-5) for a number of points.</summary>
        public int LeafForPoints(int points)
        {
            int leaf = 1;
            for (int i = 1; i < leafThresholds.Length; i++)
                if (points >= leafThresholds[i]) leaf = i + 1;
            return Mathf.Clamp(leaf, 1, 5);
        }

        /// <summary>Points needed to reach the next leaf (or -1 at Leaf 5).</summary>
        public int PointsForLeaf(int leaf) =>
            leaf >= 1 && leaf <= leafThresholds.Length ? leafThresholds[leaf - 1] : -1;
    }
}

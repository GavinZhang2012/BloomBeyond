using UnityEngine;

namespace BloomBeyond.Data
{
    // A ScriptableObject is Unity's version of a Godot custom Resource.
    // It's a data file (.asset) in your project, not something placed in a scene.
    //
    // [CreateAssetMenu] adds this to the right-click menu:
    //   Project window -> right-click -> Create -> Bloom Beyond -> Plant Data
    // (like "New Resource..." in Godot's FileSystem dock).
    [CreateAssetMenu(fileName = "NewPlant", menuName = "Bloom Beyond/Plant Data", order = 0)]
    public class PlantData : ScriptableObject
    {
        // [SerializeField] on a private field = Godot's @export.
        // Unity saves it and shows it in the Inspector, but other scripts can't
        // change it. They only get the read-only properties at the bottom.
        //
        // Why so strict? A ScriptableObject is SHARED. All pots growing Glow-Moss
        // point to the SAME asset. If gameplay code changed growthTime at runtime,
        // it would change for every pot, and in the Editor it is saved to disk.
        // (Same as a Godot Resource without "local_to_scene".)
        // Treat PlantData as a read-only "recipe card".

        [Header("Identity")]   // [Header] just draws a bold label in the Inspector.
        [SerializeField] private string plantName = "New Plant";
        [SerializeField, TextArea(2, 4)] private string description;
        [SerializeField] private Sprite icon;   // For Seed-Dex / inventory UI later.

        [Header("Breeding Tags (Element + Shape rule)")]
        [SerializeField] private Element element;
        [SerializeField] private Shape shape;
        [Tooltip("Hybrids can only be made at the Cross-Breeder (no shop sells them).")]
        [SerializeField] private bool isHybrid;
        [Tooltip("The legendary Star-Seed. Can only be planted at the Hollow Core pedestal.")]
        [SerializeField] private bool isStarSeed;

        [Header("Care Needs")]
        [SerializeField] private LightLevel idealLight = LightLevel.Normal;
        [SerializeField] private WaterLevel idealWater = WaterLevel.Normal;

        [Header("Growth")]
        [Tooltip("Seconds to fully grow under normal conditions. Ideal conditions halve this.")]
        [SerializeField, Min(1f)] private float growthTime = 60f;

        [Tooltip("The 3D model that appears in the pot and scales up as it grows.")]
        [SerializeField] private GameObject plantModelPrefab;

        [Header("Economy & Rewards")]
        [Tooltip("Credits when sold at a normal trade terminal (before alien multipliers).")]
        [SerializeField, Min(0)] private int baseValue = 10;
        [Tooltip("Credits to buy one seed at the Seed Shop.")]
        [SerializeField, Min(0)] private int seedPrice = 4;
        [Tooltip("Gardener XP earned on harvest.")]
        [SerializeField, Min(0)] private int harvestXP = 5;
        [Tooltip("Chance of a bonus seed if the plant grew mostly in ideal conditions.")]
        [SerializeField, Range(0f, 1f)] private float bonusSeedChance = 0.25f;

        // ---- Read-only access for other scripts ----
        // "=>" means "this property just returns that value".
        // Other code can read  plant.GrowthTime  but never write  plant.GrowthTime = 5.
        /// <summary>Stable ID used by the save file: the asset's file name (e.g. "GlowMoss").</summary>
        public string Id                   => name;
        public string PlantName            => plantName;
        public bool IsHybrid               => isHybrid;
        public bool IsStarSeed             => isStarSeed;
        public string Description          => description;
        public Sprite Icon                 => icon;
        public Element Element             => element;
        public Shape Shape                 => shape;
        public LightLevel IdealLight       => idealLight;
        public WaterLevel IdealWater       => idealWater;
        public float GrowthTime            => growthTime;
        public GameObject PlantModelPrefab => plantModelPrefab;
        public int BaseValue               => baseValue;
        public int SeedPrice               => seedPrice;
        public int HarvestXP               => harvestXP;
        public float BonusSeedChance       => bonusSeedChance;
    }
}

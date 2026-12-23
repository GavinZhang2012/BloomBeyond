using UnityEngine;

namespace BloomBeyond.Data
{
    public enum UpgradeKind
    {
        BiodomeWing = 0,   // More pots
        Thrusters   = 1,   // Reach farther planets
        AutoWaterer = 2,   // Pots keep themselves at the plant's ideal water
        SmartLights = 3,   // Pots switch their lamp to the plant's ideal light
        Decor       = 4,   // Cosmetic ship decoration
        HullPaint   = 5,   // Recolors the ship's metal walls
    }

    /// <summary>
    /// Something you can buy at the ship's Upgrade Terminal with credits.
    /// Gardener Level gates WHEN you can buy it; credits are the price.
    /// </summary>
    [CreateAssetMenu(fileName = "NewUpgrade", menuName = "Bloom Beyond/Upgrade Data", order = 2)]
    public class UpgradeData : ScriptableObject
    {
        [SerializeField] private string displayName = "New Upgrade";
        [SerializeField, TextArea(2, 3)] private string description;
        [SerializeField] private UpgradeKind kind;
        [SerializeField, Min(0)] private int cost = 100;
        [SerializeField, Min(1)] private int requiredLevel = 1;
        [Tooltip("Must own this first (e.g. Thrusters Mk II needs Mk I).")]
        [SerializeField] private UpgradeData prerequisite;
        [Tooltip("Decor / wing id that ship objects listen for (DecorSpot, ShipWing).")]
        [SerializeField] private string unlockId;
        [Tooltip("Hull paint color (HullPaint upgrades only).")]
        [SerializeField] private Color paintColor = Color.gray;

        public string Id             => name;
        public string DisplayName    => displayName;
        public string Description    => description;
        public UpgradeKind Kind      => kind;
        public int Cost              => cost;
        public int RequiredLevel     => requiredLevel;
        public UpgradeData Prerequisite => prerequisite;
        public string UnlockId       => unlockId;
        public Color PaintColor      => paintColor;
    }
}

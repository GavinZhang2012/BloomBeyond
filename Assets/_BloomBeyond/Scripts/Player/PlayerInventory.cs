using System;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Data;

namespace BloomBeyond.Player
{
    /// <summary>
    /// Holds the player's seeds, harvested plants, and Seed-Dex discoveries.
    /// Plain C# collections (Dictionary = Godot Dictionary, HashSet = a "set" of unique items).
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        [Tooltip("Every seed type the player can select / buy. The first one is the starter seed.")]
        [SerializeField] private List<PlantData> seedCatalog = new List<PlantData>();

        [Tooltip("How many of the first catalog seed you start with.")]
        [SerializeField, Min(0)] private int startingSeeds = 3;

        private readonly Dictionary<PlantData, int> seeds = new Dictionary<PlantData, int>();
        private readonly Dictionary<PlantData, int> harvested = new Dictionary<PlantData, int>();
        private readonly HashSet<PlantData> discovered = new HashSet<PlantData>();
        private int selectedIndex;

        /// <summary>Fires whenever anything in the inventory changes (Godot: a signal).</summary>
        public event Action Changed;

        public IReadOnlyList<PlantData> Catalog => seedCatalog;
        public int SelectedIndex => selectedIndex;
        public PlantData SelectedSeed => seedCatalog.Count > 0 ? seedCatalog[selectedIndex] : null;
        public IReadOnlyDictionary<PlantData, int> Harvested => harvested;
        public int DiscoveredCount => discovered.Count;

        /// <summary>Total number of harvested plants being carried.</summary>
        public int HarvestCount
        {
            get
            {
                int total = 0;
                foreach (int count in harvested.Values) total += count;
                return total;
            }
        }

        private void Awake()
        {
            seedCatalog.RemoveAll(p => p == null);   // Ignore empty slots in the Inspector list.
            if (seedCatalog.Count > 0) AddSeeds(seedCatalog[0], startingSeeds);
        }

        // ---------------- Seeds ----------------

        public int GetSeedCount(PlantData plant) =>
            plant != null && seeds.TryGetValue(plant, out int count) ? count : 0;

        public void AddSeeds(PlantData plant, int amount)
        {
            if (plant == null || amount <= 0) return;
            seeds[plant] = GetSeedCount(plant) + amount;
            Changed?.Invoke();
        }

        public bool TryTakeSeed(PlantData plant)
        {
            int count = GetSeedCount(plant);
            if (count <= 0) return false;
            seeds[plant] = count - 1;
            Changed?.Invoke();
            return true;
        }

        public void CycleSeed(int direction)
        {
            int n = seedCatalog.Count;
            if (n == 0) return;
            // The "+ n" keeps the result positive when going backwards from 0.
            selectedIndex = ((selectedIndex + direction) % n + n) % n;
            Changed?.Invoke();
        }

        public void SelectSeed(int index)
        {
            if (index < 0 || index >= seedCatalog.Count) return;
            selectedIndex = index;
            Changed?.Invoke();
        }

        // ---------------- Harvest & Seed-Dex ----------------

        /// <summary>Adds a harvested plant. Returns true if this is a brand new Seed-Dex discovery.</summary>
        public bool AddHarvest(PlantData plant)
        {
            if (plant == null) return false;
            harvested[plant] = (harvested.TryGetValue(plant, out int count) ? count : 0) + 1;
            bool isNew = discovered.Add(plant);   // HashSet.Add returns false if it was already there.
            Changed?.Invoke();
            return isNew;
        }

        public bool HasDiscovered(PlantData plant) => discovered.Contains(plant);

        /// <summary>Removes and returns every harvested plant (used when selling).</summary>
        public Dictionary<PlantData, int> TakeAllHarvest()
        {
            var taken = new Dictionary<PlantData, int>(harvested);
            harvested.Clear();
            Changed?.Invoke();
            return taken;
        }
    }
}

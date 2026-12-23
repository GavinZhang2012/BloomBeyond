using System;
using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Save;

namespace BloomBeyond.Player
{
    /// <summary>
    /// The player's bag: seeds, harvested plants and the Seed-Dex (everything discovered).
    /// Items are counted per PlantKey (plant + mutation), so Golden Glow-Moss is its own stack.
    /// Plain C# collections (Dictionary = Godot Dictionary, HashSet = a "set" of unique items).
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        [Tooltip("The seed you start a new game with.")]
        [SerializeField] private PlantData starterSeed;
        [SerializeField, Min(0)] private int startingSeeds = 3;

        private readonly Dictionary<PlantKey, int> seeds = new Dictionary<PlantKey, int>();
        private readonly Dictionary<PlantKey, int> harvest = new Dictionary<PlantKey, int>();
        private readonly HashSet<PlantKey> dex = new HashSet<PlantKey>();

        // Sorted lists of the stacks you actually have (for the HUD and for selecting).
        private readonly List<PlantKey> seedList = new List<PlantKey>();
        private readonly List<PlantKey> harvestList = new List<PlantKey>();
        private PlantKey selectedSeed, selectedHarvest;

        /// <summary>Fires whenever anything in the inventory changes (Godot: a signal).</summary>
        public event Action Changed;

        public IReadOnlyList<PlantKey> SeedList => seedList;
        public IReadOnlyList<PlantKey> HarvestList => harvestList;
        public PlantKey SelectedSeed => selectedSeed;
        public PlantKey SelectedHarvest => selectedHarvest;
        public bool HasSelectedSeed => GetSeedCount(selectedSeed) > 0;
        public bool HasSelectedHarvest => GetHarvestCount(selectedHarvest) > 0;
        public int SelectedSeedIndex => seedList.IndexOf(selectedSeed);
        public int SelectedHarvestIndex => harvestList.IndexOf(selectedHarvest);

        public int HarvestCount
        {
            get
            {
                int total = 0;
                foreach (int count in harvest.Values) total += count;
                return total;
            }
        }

        private void Awake()
        {
            if (starterSeed != null) AddSeeds(new PlantKey(starterSeed), startingSeeds);
        }

        // ---------------- Seeds ----------------

        public int GetSeedCount(PlantKey key) => key.IsValid && seeds.TryGetValue(key, out int c) ? c : 0;

        public void AddSeeds(PlantKey key, int amount)
        {
            if (!key.IsValid || amount <= 0) return;
            seeds[key] = GetSeedCount(key) + amount;
            if (!HasSelectedSeed) selectedSeed = key;   // First seed you get becomes selected.
            Rebuild();
        }

        public bool TryTakeSeed(PlantKey key)
        {
            int count = GetSeedCount(key);
            if (count <= 0) return false;
            if (count == 1) seeds.Remove(key); else seeds[key] = count - 1;
            Rebuild();
            return true;
        }

        public int TotalSeeds
        {
            get
            {
                int total = 0;
                foreach (int c in seeds.Values) total += c;
                return total;
            }
        }

        public void CycleSeed(int direction) => selectedSeed = Cycle(seedList, selectedSeed, direction);

        public void SelectSeed(int index)
        {
            if (index < 0 || index >= seedList.Count) return;
            selectedSeed = seedList[index];
            Changed?.Invoke();
        }

        // ---------------- Harvest ----------------

        public int GetHarvestCount(PlantKey key) => key.IsValid && harvest.TryGetValue(key, out int c) ? c : 0;

        /// <summary>Adds harvested plants. Returns true if it's a brand new Seed-Dex discovery.</summary>
        public bool AddHarvest(PlantKey key, int amount = 1)
        {
            if (!key.IsValid || amount <= 0) return false;
            harvest[key] = GetHarvestCount(key) + amount;
            if (!HasSelectedHarvest) selectedHarvest = key;
            bool isNew = Discover(key);
            Rebuild();
            return isNew;
        }

        public bool TryTakeHarvest(PlantKey key, int amount = 1)
        {
            int count = GetHarvestCount(key);
            if (amount <= 0 || count < amount) return false;
            if (count == amount) harvest.Remove(key); else harvest[key] = count - amount;
            Rebuild();
            return true;
        }

        /// <summary>How many harvested plants pass a test (e.g. "is it an Ember plant?").</summary>
        public int CountHarvest(Predicate<PlantKey> match)
        {
            int total = 0;
            foreach (var pair in harvest) if (match(pair.Key)) total += pair.Value;
            return total;
        }

        /// <summary>
        /// Removes 'amount' plants that pass the test, cheapest (non-mutated) first, and returns them.
        /// Returns null (and takes nothing) if you don't have enough.
        /// </summary>
        public List<PlantKey> TakeHarvest(Predicate<PlantKey> match, int amount)
        {
            if (CountHarvest(match) < amount) return null;
            var keys = new List<PlantKey>(harvest.Keys);
            keys.Sort((a, b) => a.Mutation.CompareTo(b.Mutation));

            var taken = new List<PlantKey>();
            foreach (PlantKey key in keys)
            {
                while (taken.Count < amount && match(key) && GetHarvestCount(key) > 0)
                {
                    int c = harvest[key];
                    if (c == 1) harvest.Remove(key); else harvest[key] = c - 1;
                    taken.Add(key);
                }
            }
            Rebuild();
            return taken;
        }

        /// <summary>Removes and returns every harvested plant (ship quick-sell).</summary>
        public Dictionary<PlantKey, int> TakeAllHarvest()
        {
            var taken = new Dictionary<PlantKey, int>(harvest);
            harvest.Clear();
            Rebuild();
            return taken;
        }

        public void CycleHarvest(int direction) => selectedHarvest = Cycle(harvestList, selectedHarvest, direction);

        // ---------------- Seed-Dex ----------------

        /// <summary>Logs a plant (and its mutation) in the Seed-Dex. Returns true if it's new.</summary>
        public bool Discover(PlantKey key)
        {
            if (!key.IsValid || !dex.Add(key)) return false;
            Changed?.Invoke();
            return true;
        }

        public bool HasDiscovered(PlantKey key) => dex.Contains(key);
        public bool HasDiscovered(PlantData plant) => dex.Contains(new PlantKey(plant)) ||
                                                      dex.Contains(new PlantKey(plant, Mutation.Golden)) ||
                                                      dex.Contains(new PlantKey(plant, Mutation.Prismatic));

        /// <summary>Number of different species found (mutations don't count twice).</summary>
        public int DiscoveredSpecies
        {
            get
            {
                var species = new HashSet<PlantData>();
                foreach (PlantKey k in dex) if (!k.Plant.IsStarSeed) species.Add(k.Plant);
                return species.Count;
            }
        }

        public int DiscoveredMutations
        {
            get
            {
                int n = 0;
                foreach (PlantKey k in dex) if (k.Mutation != Mutation.None) n++;
                return n;
            }
        }

        // ---------------- Internals ----------------

        private PlantKey Cycle(List<PlantKey> list, PlantKey current, int direction)
        {
            if (list.Count == 0) return current;
            int i = list.IndexOf(current);
            // The "+ n" keeps the result positive when going backwards from 0.
            i = i < 0 ? 0 : ((i + direction) % list.Count + list.Count) % list.Count;
            Changed?.Invoke();
            return list[i];
        }

        /// <summary>Rebuilds the sorted lists and keeps the selection on something valid.</summary>
        private void Rebuild()
        {
            selectedSeed = RebuildList(seeds, seedList, selectedSeed);
            selectedHarvest = RebuildList(harvest, harvestList, selectedHarvest);
            Changed?.Invoke();
        }

        private static PlantKey RebuildList(Dictionary<PlantKey, int> source, List<PlantKey> list, PlantKey selected)
        {
            int oldIndex = Mathf.Max(0, list.IndexOf(selected));
            list.Clear();
            foreach (var pair in source) if (pair.Value > 0) list.Add(pair.Key);
            list.Sort(CompareKeys);

            if (list.Count == 0) return selected;
            if (list.Contains(selected)) return selected;
            return list[Mathf.Clamp(oldIndex, 0, list.Count - 1)];   // Selected stack ran out: pick its neighbour.
        }

        private static int CompareKeys(PlantKey a, PlantKey b)
        {
            int ia = Game.Db != null ? Game.Db.IndexOf(a.Plant) : 0;
            int ib = Game.Db != null ? Game.Db.IndexOf(b.Plant) : 0;
            return ia != ib ? ia.CompareTo(ib) : a.Mutation.CompareTo(b.Mutation);
        }

        // ---------------- Save / Load ----------------

        public void Capture(SaveData d)
        {
            d.seeds = ToStacks(seeds);
            d.harvest = ToStacks(harvest);
            d.dex.Clear();
            foreach (PlantKey k in dex) d.dex.Add(new StackSave { plant = k.Plant.Id, mutation = (int)k.Mutation, count = 1 });
        }

        public void Restore(SaveData d)
        {
            seeds.Clear();
            harvest.Clear();
            dex.Clear();
            FromStacks(d.seeds, seeds);
            FromStacks(d.harvest, harvest);
            foreach (StackSave s in d.dex)
            {
                PlantData p = Game.Db.FindPlant(s.plant);
                if (p != null) dex.Add(new PlantKey(p, (Mutation)s.mutation));
            }
            selectedSeed = default;
            selectedHarvest = default;
            Rebuild();
            if (seedList.Count > 0) selectedSeed = seedList[0];
            if (harvestList.Count > 0) selectedHarvest = harvestList[0];
        }

        private static List<StackSave> ToStacks(Dictionary<PlantKey, int> source)
        {
            var list = new List<StackSave>();
            foreach (var pair in source)
                if (pair.Value > 0)
                    list.Add(new StackSave { plant = pair.Key.Plant.Id, mutation = (int)pair.Key.Mutation, count = pair.Value });
            return list;
        }

        private static void FromStacks(List<StackSave> stacks, Dictionary<PlantKey, int> target)
        {
            if (stacks == null) return;
            foreach (StackSave s in stacks)
            {
                PlantData p = Game.Db.FindPlant(s.plant);
                if (p != null && s.count > 0) target[new PlantKey(p, (Mutation)s.mutation)] = s.count;
            }
        }
    }
}

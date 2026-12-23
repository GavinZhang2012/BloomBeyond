using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.Save;
using BloomBeyond.UI;

namespace BloomBeyond.Breeding
{
    /// <summary>
    /// The Cross-Breeder Table ("Element + Shape" rule):
    ///   Plant A + Plant B  ->  A's Element + B's Shape   OR   B's Element + A's Shape  (50/50)
    ///   e.g. Glow-Moss + Ember-Chili = Ember-Moss or Glow-Chili.
    /// Splicing can mutate into Golden / Prismatic (chance grows with Gardener Level).
    ///
    /// Slots C and D (celestial) open once every culture trusts you (Leaf 4 everywhere):
    /// fill all four with four DIFFERENT elements to create the legendary Star-Seed.
    /// </summary>
    public class CrossBreeder : MonoBehaviour
    {
        [Tooltip("A, B, then the two celestial slots C, D.")]
        [SerializeField] private BreederSlot[] slots = new BreederSlot[4];
        [SerializeField] private GameObject celestialSlotsRoot;
        [SerializeField] private ParticleSystem spliceBurst;
        [SerializeField] private GameObject lockedSign;
        [SerializeField, Min(0)] private int spliceXP = 5;
        [SerializeField, Min(0)] private int discoveryXP = 10;

        private float checkTimer;

        private static GameDatabase Db => Game.Db;
        private static Player.PlayerProgress Progress => Game.Instance.Progress;

        public bool IsUnlocked => Progress.GardenerLevel >= Db.CrossBreederLevel;
        public bool CelestialUnlocked => Game.Instance.Reputation.AllPlanetsAtLeaf(4);
        public string LockedText => $"Cross-Breeder Table: unlocks at Gardener Level {Db.CrossBreederLevel} (you are Lv {Progress.GardenerLevel})";

        private BreederSlot A => slots[0];
        private BreederSlot B => slots[1];

        private void Update()
        {
            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f) return;
            checkTimer = 0.5f;
            if (celestialSlotsRoot != null) celestialSlotsRoot.SetActive(CelestialUnlocked);
            if (lockedSign != null) lockedSign.SetActive(!IsUnlocked);
        }

        // ---------------- Outcomes ----------------

        public float MutationChance(PlantKey a, PlantKey b)
        {
            float chance = Db.MutationChance(Progress.GardenerLevel);
            if (Game.Instance.Upgrades.HasTool(ToolIds.PollenBrush)) chance += 0.05f;
            if (a.Mutation != Mutation.None || b.Mutation != Mutation.None) chance += 0.05f;
            return Mathf.Clamp01(chance);
        }

        private static void GetOutcomes(PlantKey a, PlantKey b, out PlantData first, out PlantData second)
        {
            first = Db.FindByTags(a.Plant.Element, b.Plant.Shape);
            second = Db.FindByTags(b.Plant.Element, a.Plant.Shape);
        }

        private static string Name(PlantData p, PlayerInteractor player)
        {
            if (p == null) return "?";
            bool known = player.Inventory.HasDiscovered(p) || Game.Instance.Upgrades.HasTool(ToolIds.SoilScanner);
            return known ? p.PlantName : "???";
        }

        private bool StarRecipeReady(out string problem)
        {
            problem = null;
            if (!CelestialUnlocked) return false;
            var elements = new HashSet<Element>();
            foreach (BreederSlot s in slots)
            {
                if (s == null || !s.IsFilled) return false;
                elements.Add(s.Held.Plant.Element);
            }
            if (elements.Count < 4) { problem = "The Star-Seed needs one plant of EACH element (Glow, Ember, Mist, Frost)"; return false; }
            return true;
        }

        public string GetSplicePrompt(PlayerInteractor player)
        {
            if (!IsUnlocked) return LockedText;
            if (StarRecipeReady(out string problem)) return "[E] Splice all four elements into the STAR-SEED!";
            if (problem != null) return problem;

            if (A == null || B == null || !A.IsFilled || !B.IsFilled)
                return "Splice button: place harvested plants in slots A and B first";

            GetOutcomes(A.Held, B.Held, out PlantData first, out PlantData second);
            string outcome = first == second ? Name(first, player) : $"{Name(first, player)} or {Name(second, player)}";
            return $"[E] Splice: {outcome}   (mutation chance {MutationChance(A.Held, B.Held):P0})";
        }

        // ---------------- Splicing ----------------

        public void Splice(PlayerInteractor player)
        {
            if (!IsUnlocked) { Sfx.Play(SfxType.Error); return; }

            if (StarRecipeReady(out _))
            {
                SpliceStarSeed(player);
                return;
            }
            if (!A.IsFilled || !B.IsFilled) { Sfx.Play(SfxType.Error); return; }

            PlantKey a = A.Held, b = B.Held;
            GetOutcomes(a, b, out PlantData first, out PlantData second);
            PlantData result = Random.value < 0.5f ? first : second;
            if (result == null) result = first ?? second;
            if (result == null) { Hud.Toast("Those two plants won't combine.", Hud.Coral); return; }

            // Mutation roll.
            Mutation mutation = Mutation.None;
            if (Random.value < MutationChance(a, b))
                mutation = Random.value < Db.PrismaticShare ? Mutation.Prismatic : Mutation.Golden;

            A.Clear();
            B.Clear();

            var key = new PlantKey(result, mutation);
            int seedCount = mutation == Mutation.None && Random.value < 0.3f ? 2 : 1;
            player.Inventory.AddSeeds(key, seedCount);

            bool isNew = player.Inventory.Discover(key);
            player.Progress.AddXP(spliceXP + (isNew ? discoveryXP : 0));
            if (spliceBurst != null) spliceBurst.Play();
            Sfx.Play(SfxType.Splice);

            Hud.Toast($"Splice complete: {seedCount}x {key.DisplayName} seed{(seedCount > 1 ? "s" : "")}!", Hud.Mint);
            if (mutation != Mutation.None) Hud.Toast($"A rare {mutation} mutation!", Hud.Gold);
            if (isNew)
            {
                Sfx.Play(SfxType.Discovery);
                Hud.Toast($"New Seed-Dex entry: {key.DisplayName}!", Hud.Gold);
            }
        }

        private void SpliceStarSeed(PlayerInteractor player)
        {
            foreach (BreederSlot s in slots) s.Clear();
            var key = new PlantKey(Db.StarSeed);
            player.Inventory.AddSeeds(key, 1);
            player.Inventory.Discover(key);
            player.Progress.AddXP(50);
            if (spliceBurst != null) spliceBurst.Play();
            Sfx.Play(SfxType.Discovery);
            Hud.Toast("THE STAR-SEED! All four elements, woven into one.", Hud.Gold);
            Hud.Toast("Fly to the Hollow Core and plant it on the stone pedestal.", Hud.Lavender);
        }

        // ---------------- Save / Load ----------------

        public void Capture(SaveData d)
        {
            d.breederSlots.Clear();
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] != null && slots[i].IsFilled)
                    d.breederSlots.Add(new SlotSave { slot = i, plant = slots[i].Held.Plant.Id, mutation = (int)slots[i].Held.Mutation });
        }

        public void Restore(SaveData d)
        {
            foreach (BreederSlot s in slots) if (s != null) s.Clear();
            foreach (SlotSave s in d.breederSlots)
            {
                PlantData p = Db.FindPlant(s.plant);
                if (p != null && s.slot >= 0 && s.slot < slots.Length && slots[s.slot] != null)
                    slots[s.slot].Set(new PlantKey(p, (Mutation)s.mutation));
            }
        }
    }
}

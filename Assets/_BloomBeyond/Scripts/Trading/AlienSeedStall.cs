using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    /// <summary>
    /// A planet's seed stall: native seeds, plus a rare seed once you're an Honored Guest (Leaf 4).
    /// Regulars (Leaf 2+) get a discount. Scroll to browse, E to buy one.
    /// </summary>
    public class AlienSeedStall : MonoBehaviour, IInteractable, ICyclable
    {
        [SerializeField] private PlanetData planet;
        private int index;

        private static ReputationSystem Rep => Game.Instance.Reputation;

        private List<PlantData> Offers()
        {
            var list = new List<PlantData>();
            foreach (PlantData p in planet.NativeSeeds) if (p != null) list.Add(p);
            if (planet.RareSeed != null) list.Add(planet.RareSeed);   // Shown (locked) before Leaf 4 as a goal.
            return list;
        }

        private bool IsLocked(PlantData p) => p == planet.RareSeed && !planet.IsNative(p) && Rep.GetLeaf(planet) < 4;

        public int GetPrice(PlantData p)
        {
            float price = p.SeedPrice * (Rep.GetLeaf(planet) >= 2 ? 1f - Game.Db.RegularSeedDiscount : 1f);
            if (p == planet.RareSeed && !planet.IsNative(p)) price = Mathf.Max(price, p.BaseValue * 1.2f);
            return Mathf.Max(1, Mathf.RoundToInt(price));
        }

        public string GetPrompt(PlayerInteractor player)
        {
            List<PlantData> offers = Offers();
            if (offers.Count == 0) return null;
            index = Mathf.Clamp(index, 0, offers.Count - 1);
            PlantData p = offers[index];
            string browse = $"({index + 1}/{offers.Count}, scroll for more)";

            if (IsLocked(p)) return $"Rare seed: {p.PlantName}. Unlocks at Leaf 4 (Honored Guest)   {browse}";
            string discount = Rep.GetLeaf(planet) >= 2 ? " (Regular discount)" : "";
            return $"[E] Buy {p.PlantName} seed: {GetPrice(p)}c{discount}   {browse}\n" +
                   $"Likes {p.IdealLight} light, {(int)p.IdealWater} drops. Grows in {p.GrowthTime:0}s. Sells for ~{p.BaseValue}c";
        }

        public void Interact(PlayerInteractor player)
        {
            List<PlantData> offers = Offers();
            if (offers.Count == 0) return;
            PlantData p = offers[Mathf.Clamp(index, 0, offers.Count - 1)];
            if (IsLocked(p)) { Sfx.Play(SfxType.Error); return; }

            int price = GetPrice(p);
            if (player.Progress.TrySpend(price))
            {
                player.Inventory.AddSeeds(new PlantKey(p), 1);
                Sfx.Play(SfxType.Coin, 0.35f);
                Hud.Toast($"Bought a {p.PlantName} seed  (-{price}c)", Hud.Mint);
            }
            else
            {
                Sfx.Play(SfxType.Error);
                Hud.Toast($"Not enough credits ({price} needed).", Hud.Coral);
            }
        }

        public void Cycle(int direction, PlayerInteractor player)
        {
            int n = Offers().Count;
            if (n > 0) index = ((index + direction) % n + n) % n;
        }
    }
}

using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    /// <summary>
    /// The ship's seed dispenser. Always sells the starter seed, and gives one FREE if you're
    /// completely out of seeds and credits, so you can never get stuck (non-punishing rule).
    /// Other seeds are bought from the aliens on their planets.
    /// </summary>
    public class SeedShop : MonoBehaviour, IInteractable
    {
        [SerializeField] private PlantData seed;

        private PlantData Seed => seed != null ? seed : Game.Db.StarterSeed;

        private static bool IsStuck(PlayerInteractor p, PlantData s) =>
            p.Inventory.TotalSeeds == 0 && p.Inventory.HarvestCount == 0 && p.Progress.Credits < s.SeedPrice;

        public string GetPrompt(PlayerInteractor player)
        {
            PlantData s = Seed;
            if (s == null) return null;
            if (IsStuck(player, s)) return $"[E] Take a free {s.PlantName} seed (emergency supply)";
            return $"[E] Buy 1 {s.PlantName} seed for {s.SeedPrice} credits   (you have {player.Progress.Credits})\n" +
                   "Other seeds are sold by aliens on their planets";
        }

        public void Interact(PlayerInteractor player)
        {
            PlantData s = Seed;
            if (s == null) return;

            if (IsStuck(player, s))
            {
                player.Inventory.AddSeeds(new PlantKey(s), 1);
                Hud.Toast($"The dispenser hums kindly. Here's a free {s.PlantName} seed.", Hud.Mint);
                Sfx.Play(SfxType.Plant);
                return;
            }

            if (player.Progress.TrySpend(s.SeedPrice))
            {
                player.Inventory.AddSeeds(new PlantKey(s), 1);
                Hud.Toast($"Bought 1 {s.PlantName} seed  (-{s.SeedPrice} credits)", Hud.Mint);
                Sfx.Play(SfxType.Coin, 0.35f);
            }
            else
            {
                Hud.Toast($"Not enough credits ({s.SeedPrice} needed).", Hud.Coral);
                Sfx.Play(SfxType.Error);
            }
        }
    }
}

using UnityEngine;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    /// <summary>
    /// Buy one of the currently selected seed (scroll / Q / number keys to choose).
    /// Closes the MVP loop: credits -> seeds -> grow -> sell -> more credits.
    /// </summary>
    public class SeedShop : MonoBehaviour, IInteractable
    {
        [Tooltip("Later: the Leaf 2 friendship discount (10%) plugs in here.")]
        [SerializeField, Min(0f)] private float priceMultiplier = 1f;

        public int GetPrice(PlantData plant) =>
            Mathf.Max(1, Mathf.RoundToInt(plant.SeedPrice * priceMultiplier));

        public string GetPrompt(PlayerInteractor player)
        {
            PlantData seed = player.Inventory.SelectedSeed;
            if (seed == null) return "Seed Shop is empty";

            int price = GetPrice(seed);
            return player.Progress.Credits >= price
                ? $"[E] Buy {seed.PlantName} seed for {price}c    (scroll / Q to browse)"
                : $"{seed.PlantName} seed costs {price}c. You have {player.Progress.Credits}c";
        }

        public void Interact(PlayerInteractor player)
        {
            PlantData seed = player.Inventory.SelectedSeed;
            if (seed == null) return;

            if (player.Progress.TrySpend(GetPrice(seed)))
            {
                player.Inventory.AddSeeds(seed, 1);
                Hud.Toast($"Bought 1 {seed.PlantName} seed");
            }
            else
            {
                Hud.Toast("Not enough credits", Hud.Coral);
            }
        }
    }
}

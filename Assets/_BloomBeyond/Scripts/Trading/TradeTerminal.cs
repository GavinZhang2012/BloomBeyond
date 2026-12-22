using UnityEngine;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    /// <summary>
    /// MVP Step 4: press E to sell everything you've harvested for credits.
    /// Later each alien planet gets its own terminal with the multipliers from the design doc.
    /// </summary>
    public class TradeTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private string terminalName = "Trade Terminal";

        [Tooltip("1 = standard off-world price. Later: native 0.5x, craved element 2x, daily request 3x.")]
        [SerializeField, Min(0f)] private float priceMultiplier = 1f;

        /// <summary>
        /// Price for ONE plant. This is the single place to add alien pricing rules later
        /// (native / craved / request / festival / friendship bonuses).
        /// </summary>
        public int GetSellPrice(PlantData plant) =>
            Mathf.Max(1, Mathf.RoundToInt(plant.BaseValue * priceMultiplier));

        public string GetPrompt(PlayerInteractor player)
        {
            int count = player.Inventory.HarvestCount;
            if (count == 0) return $"{terminalName}: nothing to sell yet. Harvest some plants first";

            int total = 0;
            foreach (var pair in player.Inventory.Harvested) total += GetSellPrice(pair.Key) * pair.Value;
            return $"[E] Sell {count} plant{(count == 1 ? "" : "s")} for {total} credits";
        }

        public void Interact(PlayerInteractor player)
        {
            if (player.Inventory.HarvestCount == 0) return;

            int total = 0;
            foreach (var pair in player.Inventory.TakeAllHarvest())
                total += GetSellPrice(pair.Key) * pair.Value;

            player.Progress.AddCredits(total);
            Hud.Toast($"Sold! +{total} credits", Hud.Gold);
        }
    }
}

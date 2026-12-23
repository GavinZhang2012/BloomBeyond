using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    /// <summary>
    /// The ship's quick-sell terminal: sells EVERYTHING in your bag at once, but at a lower price
    /// than aliens pay (0.6x by default). Convenient, but trading in person is worth the trip!
    /// </summary>
    public class TradeTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private string terminalName = "Ship Exchange";

        public int GetSellPrice(PlantKey key) =>
            Mathf.Max(1, Mathf.RoundToInt(key.Plant.BaseValue * Game.Db.ShipQuickSellMultiplier * Game.Db.MutationValue(key.Mutation)));

        public string GetPrompt(PlayerInteractor player)
        {
            int count = CountSellable(player);
            if (count == 0) return $"{terminalName}: nothing to sell. Harvest some plants first";

            int total = 0;
            foreach (PlantKey key in player.Inventory.HarvestList)
                if (!key.Plant.IsStarSeed) total += GetSellPrice(key) * player.Inventory.GetHarvestCount(key);
            return $"[E] Quick-sell all {count} plant{(count == 1 ? "" : "s")} for {total} credits\n" +
                   $"(x{Game.Db.ShipQuickSellMultiplier:0.#}. Aliens pay 1-3x more!)";
        }

        public void Interact(PlayerInteractor player)
        {
            if (CountSellable(player) == 0) return;

            int total = 0;
            foreach (var pair in player.Inventory.TakeAllHarvest())
                total += GetSellPrice(pair.Key) * pair.Value;

            player.Progress.AddCredits(total);
            Sfx.Play(SfxType.Coin);
            Hud.Toast($"Sold! +{total} credits", Hud.Gold);
        }

        private static int CountSellable(PlayerInteractor player) => player.Inventory.HarvestCount;
    }
}

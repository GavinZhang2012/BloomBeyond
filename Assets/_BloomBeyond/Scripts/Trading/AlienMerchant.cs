using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    /// <summary>
    /// An alien who buys your harvest with the design-doc multipliers:
    /// native 0.5x, off-world 1x, craved 2x (+ festival bonus, + mutation value).
    /// Sells your whole SELECTED harvest stack; R or the mouse wheel picks a different stack.
    /// </summary>
    public class AlienMerchant : MonoBehaviour, IInteractable, ICyclable
    {
        [SerializeField] private PlanetData planet;
        [SerializeField] private string merchantName = "Merchant";
        [Tooltip("The Hollow Core community hub after the ending: pays 1.5x for everything.")]
        [SerializeField] private bool communityHub;

        private static ReputationSystem Rep => Game.Instance.Reputation;

        public string GetPrompt(PlayerInteractor player)
        {
            var inv = player.Inventory;
            if (!inv.HasSelectedHarvest)
                return $"{merchantName}: \"Bring us plants! We pay double for {planet.CravingDescription}.\"";

            PlantKey key = inv.SelectedHarvest;
            if (key.Plant.IsStarSeed) return $"{merchantName}: \"That is far too precious to sell!\"";
            int count = inv.GetHarvestCount(key);
            SaleQuote q = Rep.Quote(planet, key, communityHub);

            string requestNote = "";
            PlanetRequest req = communityHub ? null : Rep.GetRequest(planet);
            if (req != null && !req.Completed && req.Plant == key.Plant) requestNote = "   (requested! use the Request Board for 3x)";

            return $"[E] Sell {count}x {key.DisplayName}: {q.Label} = {q.PricePerItem * count}c{requestNote}\n" +
                   $"R / scroll: choose another harvest ({inv.SelectedHarvestIndex + 1}/{inv.HarvestList.Count})";
        }

        public void Interact(PlayerInteractor player)
        {
            var inv = player.Inventory;
            if (!inv.HasSelectedHarvest) return;
            PlantKey key = inv.SelectedHarvest;
            if (key.Plant.IsStarSeed) return;

            int count = inv.GetHarvestCount(key);
            SaleQuote q = Rep.Quote(planet, key, communityHub);
            if (!inv.TryTakeHarvest(key, count)) return;

            int total = q.PricePerItem * count;
            player.Progress.AddCredits(total);
            if (!communityHub) Rep.AddFriendship(planet, q.FriendshipPerItem * count);
            Sfx.Play(SfxType.Coin);
            Hud.Toast($"Sold {count}x {key.DisplayName} ({q.Label})  +{total} credits", Hud.Gold);
            if (q.Kind == SaleKind.Craved) Hud.Toast($"The {planet.SpeciesName} are delighted!", Hud.Mint);
            else if (q.Kind == SaleKind.Native) Hud.Toast($"They already grow these here... (tip: sell native plants elsewhere)", Hud.Lavender);
        }

        public void Cycle(int direction, PlayerInteractor player) => player.Inventory.CycleHarvest(direction);
    }
}

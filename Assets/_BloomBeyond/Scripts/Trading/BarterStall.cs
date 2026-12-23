using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    /// <summary>
    /// Barter basket: swap plants for seeds, exclusive decor or tools (the only way to get tools).
    /// Scroll to browse the deals, E to trade.
    /// </summary>
    public class BarterStall : MonoBehaviour, IInteractable, ICyclable
    {
        [SerializeField] private PlanetData planet;
        private int index;

        private static ReputationSystem Rep => Game.Instance.Reputation;

        private List<BarterOffer> Offers()
        {
            var list = new List<BarterOffer>();
            foreach (BarterOffer o in planet.BarterOffers)
                if (o != null && !(o.oneTime && Rep.IsBarterDone(o.id))) list.Add(o);
            return list;
        }

        public string GetPrompt(PlayerInteractor player)
        {
            List<BarterOffer> offers = Offers();
            if (offers.Count == 0) return $"Barter basket: \"You've traded us everything we had. Thank you!\"";
            index = Mathf.Clamp(index, 0, offers.Count - 1);
            BarterOffer o = offers[index];
            string browse = $"({index + 1}/{offers.Count}, scroll for more)";

            if (Rep.GetLeaf(planet) < o.requiredLeaf)
                return $"{o.title}: needs Leaf {o.requiredLeaf} ({ReputationSystem.LeafTitle(o.requiredLeaf)})   {browse}";

            int have = player.Inventory.CountHarvest(o.Accepts);
            string verb = have >= o.wantQty ? "[E] Trade" : "Wants";
            return $"{verb} {o.DescribeWant()} -> {o.DescribeReward()}   (have {have}/{o.wantQty})   {browse}\n\"{o.title}\"";
        }

        public void Interact(PlayerInteractor player)
        {
            List<BarterOffer> offers = Offers();
            if (offers.Count == 0) return;
            BarterOffer o = offers[Mathf.Clamp(index, 0, offers.Count - 1)];
            if (Rep.GetLeaf(planet) < o.requiredLeaf) { Sfx.Play(SfxType.Error); return; }

            if (player.Inventory.TakeHarvest(o.Accepts, o.wantQty) == null)
            {
                Sfx.Play(SfxType.Error);
                Hud.Toast($"You need {o.DescribeWant()}.", Hud.Coral);
                return;
            }

            switch (o.rewardType)
            {
                case BarterRewardType.Seeds:
                    player.Inventory.AddSeeds(new PlantKey(o.rewardPlant), o.rewardQty);
                    Hud.Toast($"Traded! +{o.DescribeReward()}", Hud.Gold);
                    break;
                case BarterRewardType.Decor:
                    if (!Game.Instance.Upgrades.GrantDecor(o.rewardId, o.rewardName)) Hud.Toast("You already have that decoration.", Hud.Lavender);
                    break;
                case BarterRewardType.Tool:
                    if (!Game.Instance.Upgrades.GrantTool(o.rewardId)) Hud.Toast("You already have that tool.", Hud.Lavender);
                    break;
                case BarterRewardType.Credits:
                    player.Progress.AddCredits(o.rewardQty);
                    Hud.Toast($"Traded! +{o.rewardQty} credits", Hud.Gold);
                    break;
            }

            if (o.oneTime) Rep.MarkBarterDone(o.id);
            Rep.AddFriendship(planet, 3 * o.wantQty);
            Sfx.Play(SfxType.Coin);
        }

        public void Cycle(int direction, PlayerInteractor player)
        {
            int n = Offers().Count;
            if (n > 0) index = ((index + direction) % n + n) % n;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    /// <summary>
    /// The planet's daily request (weekly on every 7th day): deliver the asked-for plants
    /// for 3x their base value and a big friendship boost.
    /// </summary>
    public class RequestBoard : MonoBehaviour, IInteractable
    {
        [SerializeField] private PlanetData planet;

        private static ReputationSystem Rep => Game.Instance.Reputation;

        public string GetPrompt(PlayerInteractor player)
        {
            PlanetRequest r = Rep.GetRequest(planet);
            if (r == null || r.Plant == null) return null;
            if (r.Completed) return $"Request board: done for today, thank you! New request tomorrow (Day {r.Day + 1})";

            int have = player.Inventory.CountHarvest(k => k.Plant == r.Plant);
            string kind = r.Weekly ? "WEEKLY request" : "Today's request";
            int reward = Rep.RequestRewardPerItem(r, Mutation.None) * r.Quantity;
            return have >= r.Quantity
                ? $"[E] Deliver {r.Quantity}x {r.Plant.PlantName} for ~{reward}c (3x!)   [{kind}]"
                : $"{kind}: {r.Quantity}x {r.Plant.PlantName} for ~{reward}c (3x)   You have {have}/{r.Quantity}";
        }

        public void Interact(PlayerInteractor player)
        {
            PlanetRequest r = Rep.GetRequest(planet);
            if (r == null || r.Completed) return;

            List<PlantKey> taken = player.Inventory.TakeHarvest(k => k.Plant == r.Plant, r.Quantity);
            if (taken == null)
            {
                Sfx.Play(SfxType.Error);
                Hud.Toast($"You need {r.Quantity}x {r.Plant.PlantName}. Grow some and come back!", Hud.Coral);
                return;
            }

            int total = 0;
            foreach (PlantKey k in taken) total += Rep.RequestRewardPerItem(r, k.Mutation);
            r.Completed = true;

            player.Progress.AddCredits(total);
            player.Progress.AddXP(r.Quantity * 3);
            Rep.AddFriendship(planet, r.Quantity * (r.Weekly ? 5 : 3));
            Sfx.Play(SfxType.Coin);
            Hud.Toast($"Request complete! +{total} credits", Hud.Gold);
            Hud.Toast($"The {planet.SpeciesName} cheer for you!", Hud.Mint);
        }
    }
}

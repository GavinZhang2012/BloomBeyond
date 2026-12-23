using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;

namespace BloomBeyond.World
{
    /// <summary>The landing-pad beacon on every planet: E flies you home to the ship.</summary>
    public class ReturnBeacon : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerInteractor player) => "[E] Return to your ship";

        public void Interact(PlayerInteractor player)
        {
            TravelSystem travel = Game.Instance.Travel;
            travel.TravelTo(travel.Home);
        }
    }
}

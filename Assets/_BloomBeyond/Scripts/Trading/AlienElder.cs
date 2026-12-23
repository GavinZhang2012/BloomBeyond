using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Trading
{
    /// <summary>
    /// The planet's elder: chat for a greeting (+1 friendship per day), see your friendship,
    /// what they crave and when the festival is. From Leaf 3 they share cross-breeding hints.
    /// </summary>
    public class AlienElder : MonoBehaviour, IInteractable
    {
        [SerializeField] private PlanetData planet;
        private int hintIndex;

        private static ReputationSystem Rep => Game.Instance.Reputation;

        public string GetPrompt(PlayerInteractor player)
        {
            int leaf = Rep.GetLeaf(planet);
            return $"[E] Talk to the {planet.SpeciesName} elder   (Leaf {leaf}/5: {ReputationSystem.LeafTitle(leaf)})";
        }

        public void Interact(PlayerInteractor player)
        {
            int leaf = Rep.GetLeaf(planet);
            Hud.Toast($"\"{planet.GetGreeting(leaf)}\"", Hud.Lavender);

            if (leaf < 5)
            {
                int need = Game.Db.PointsForLeaf(leaf + 1) - Rep.GetPoints(planet);
                Hud.Toast($"Friendship: {need} more to Leaf {leaf + 1}. They pay double for {planet.CravingDescription}.", Color.white);
            }

            GameClock clock = Game.Instance.Clock;
            int days = clock.DaysUntilFestival(planet);
            if (days == 0) Hud.Toast($"{planet.FestivalName} is TODAY! {planet.FestivalElement} plants pay extra, friendship x2.", Hud.Gold);
            else if (days > 0) Hud.Toast($"{planet.FestivalName} is in {days} day{(days == 1 ? "" : "s")}.", Color.white);

            if (leaf >= 3 && planet.BreedingHints.Count > 0)
            {
                Hud.Toast($"Secret: \"{planet.BreedingHints[hintIndex % planet.BreedingHints.Count]}\"", Hud.Mint);
                hintIndex++;
            }

            if (Rep.TryDailyChat(planet)) Sfx.Play(SfxType.Water, 0.3f);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;

namespace BloomBeyond.World
{
    /// <summary>The ship's star map: scroll to pick a destination, E to fly there.</summary>
    public class StarMapConsole : MonoBehaviour, IInteractable, ICyclable
    {
        private int index;

        private static TravelSystem Travel => Game.Instance.Travel;

        private static List<Location> Destinations()
        {
            var list = new List<Location>();
            foreach (Location l in Travel.Locations)
                if (l != null && l != Travel.Current && l.Planet != null) list.Add(l);
            return list;
        }

        public string GetPrompt(PlayerInteractor player)
        {
            List<Location> list = Destinations();
            if (list.Count == 0) return null;
            index = Mathf.Clamp(index, 0, list.Count - 1);
            Location l = list[index];
            string browse = $"({index + 1}/{list.Count}, scroll for more)";

            string extra = "";
            if (l.Planet != null && !l.Planet.IsHollowCore)
            {
                int leaf = Game.Instance.Reputation.GetLeaf(l.Planet);
                extra = $"\n{l.Planet.SpeciesName}: Leaf {leaf}/5. They crave {l.Planet.CravingDescription}.";
                if (Game.Instance.Clock.IsFestival(l.Planet)) extra += $"  {l.Planet.FestivalName} TODAY!";
            }

            return Travel.CanTravel(l, out string reason)
                ? $"[E] Fly to {l.DisplayName}   {browse}{extra}"
                : $"{l.DisplayName}: {reason}   {browse}{extra}";
        }

        public void Interact(PlayerInteractor player)
        {
            List<Location> list = Destinations();
            if (list.Count > 0) Travel.TravelTo(list[Mathf.Clamp(index, 0, list.Count - 1)]);
        }

        public void Cycle(int direction, PlayerInteractor player)
        {
            int n = Destinations().Count;
            if (n > 0) index = ((index + direction) % n + n) % n;
        }
    }
}

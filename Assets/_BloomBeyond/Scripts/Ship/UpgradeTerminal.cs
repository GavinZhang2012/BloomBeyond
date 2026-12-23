using System.Collections.Generic;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Interaction;

namespace BloomBeyond.Ship
{
    /// <summary>
    /// The ship's Upgrade Terminal: browse with the mouse wheel, E to buy.
    /// Lists every upgrade you don't own yet (wings, thrusters, automation, decor, paint).
    /// </summary>
    public class UpgradeTerminal : MonoBehaviour, IInteractable, ICyclable
    {
        private int index;

        private static List<UpgradeData> Available()
        {
            var list = new List<UpgradeData>();
            foreach (UpgradeData u in Game.Db.Upgrades)
                if (u != null && !Game.Instance.Upgrades.Owns(u)) list.Add(u);
            return list;
        }

        public string GetPrompt(PlayerInteractor player)
        {
            List<UpgradeData> list = Available();
            if (list.Count == 0) return "Upgrade Terminal: you own every upgrade. What a ship!";
            index = Mathf.Clamp(index, 0, list.Count - 1);
            UpgradeData u = list[index];
            string browse = $"({index + 1}/{list.Count}, scroll for more)";

            bool canBuy = Game.Instance.Upgrades.CanBuy(u, player.Progress, out string reason);
            string head = canBuy ? $"[E] Buy {u.DisplayName}: {u.Cost}c" : $"{u.DisplayName} ({u.Cost}c): {reason}";
            return $"{head}   {browse}\n{u.Description}";
        }

        public void Interact(PlayerInteractor player)
        {
            List<UpgradeData> list = Available();
            if (list.Count == 0) return;
            Game.Instance.Upgrades.TryBuy(list[Mathf.Clamp(index, 0, list.Count - 1)], player.Progress);
        }

        public void Cycle(int direction, PlayerInteractor player)
        {
            int n = Available().Count;
            if (n > 0) index = ((index + direction) % n + n) % n;
        }
    }
}

using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Galaxy
{
    /// <summary>
    /// The Bloom Station: a little greenhouse satellite where Mossy sells upgrades, supplies and aura colors
    /// for coins (the catalogue is in Shop.cs). A two-column shop screen: the list, and details of the selected item.
    /// </summary>
    public class UpgradeStation : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerInteractor player) => "[E] Dock at the Bloom Station (shop)";

        public void Interact(PlayerInteractor player) => Open();

        public bool IsOpen { get; private set; }

        public void Open(int selected = 0)
        {
            GameFlow flow = GameFlow.Instance;
            int n = Shop.All.Length;
            var names = new string[n + 1];
            var prices = new string[n + 1];
            var details = new string[n + 1];
            var headers = new string[n + 1];
            var dim = new bool[n + 1];
            Shop.Section? last = null;
            for (int i = 0; i < n; i++)
            {
                Shop.Item it = Shop.All[i];
                int have = Shop.Count(it.Id);
                bool soldOut = Shop.SoldOut(it);
                bool look = it.Section == Shop.Section.Look;
                bool equipped = look && Shop.EquippedBlade == it.Id;
                names[i] = it.Max > 1 ? $"{it.Name}  ({have}/{it.Max})" : it.Name;
                if (look) prices[i] = equipped ? "Equipped" : have > 0 ? "Owned: equip" : $"{it.Price} coins";
                else prices[i] = soldOut ? (it.Max > 1 ? "Full" : "Owned") : $"{it.Price} coins";
                bool canAfford = flow.Data.coins >= it.Price;
                dim[i] = look ? (have == 0 && !canAfford) : (!soldOut && !canAfford);   // Red price = can't afford it yet.

                string status;
                if (look) status = equipped ? "You're using this aura." : have > 0 ? "You own it. Press E to use it." : StatusPrice(it, flow.Data.coins);
                else if (soldOut) status = it.Section == Shop.Section.Supply ? $"You're carrying the most you can ({it.Max})." : it.Max > 1 ? "You bought them all!" : "You own this. It works in every fight.";
                else status = StatusPrice(it, flow.Data.coins) + (it.Max > 1 ? $"\nYou have {have} of {it.Max}." : "");
                details[i] = it.Description + "\n\n" + status;

                if (last != it.Section)
                {
                    headers[i] = it.Section == Shop.Section.Upgrade ? "Upgrades (keep forever)" : it.Section == Shop.Section.Supply ? "Supplies (used up)" : "Aura colors";
                    last = it.Section;
                }
            }
            names[n] = "Leave the station";
            prices[n] = "";
            details[n] = "Back to the galaxy map. Mossy waves goodbye with a leaf.";
            headers[n] = " ";

            string sub = $"Mossy the shopkeeper waves a leaf at you.   Coins: {flow.Data.coins}     Hearts in battle: {flow.MaxHearts}";
            flow.InputLocked = true;
            IsOpen = true;
            Hud.ShowShopMenu("BLOOM STATION", sub, names, prices, details, headers, dim, Pick, Close, selected);
        }

        private static string StatusPrice(Shop.Item it, int coins) =>
            coins >= it.Price ? $"Costs {it.Price} coins. Press E to buy." : $"Costs {it.Price} coins. You need {it.Price - coins} more.";

        /// <summary>Buys (or equips) the item at this row, like picking it (used by the test too).</summary>
        public void Pick(int index)
        {
            if (index < 0 || index >= Shop.All.Length) { Close(); return; }
            Shop.Item it = Shop.All[index];
            bool owned = it.Section == Shop.Section.Look && Shop.Has(it.Id);
            if (Shop.Buy(it))
            {
                Sfx.Play(owned ? SfxType.Confirm : SfxType.Shard, 0.6f);
                string msg = it.Id == Shop.Heart ? $"A new heart blooms! You now have {GameFlow.Instance.MaxHearts} hearts in battle."
                           : it.Section == Shop.Section.Look ? $"Your energy now glows: {it.Name}!"
                           : it.Section == Shop.Section.Supply ? $"Got a {it.Name}! You're carrying {Shop.Count(it.Id)}."
                           : $"{it.Name} bought! It works in every fight from now on.";
                Hud.Toast(msg, Hud.Mint);
            }
            else
            {
                Sfx.Play(SfxType.Error, 0.5f);
                Hud.Toast(Shop.SoldOut(it) ? "You already have as many as you can carry." : $"Not enough coins. {it.Name} costs {it.Price}.", Hud.Coral);
            }
            Open(index);   // Stay in the shop.
        }

        private void Close()
        {
            IsOpen = false;
            GameFlow.Instance.InputLocked = false;
            GameFlow.Instance.BlockInputThisFrame();
        }
    }
}

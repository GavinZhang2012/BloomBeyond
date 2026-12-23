using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;
using BloomBeyond.UI;

namespace BloomBeyond.Galaxy
{
    /// <summary>
    /// The Bloom Station: a little greenhouse satellite where coins buy extra hearts
    /// (they apply in every boss fight).
    /// </summary>
    public class UpgradeStation : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerInteractor player) => "[E] Dock at the Bloom Station (upgrades)";

        public void Interact(PlayerInteractor player) => Open();

        private void Open()
        {
            GameFlow flow = GameFlow.Instance;
            SaveData d = flow.Data;
            bool maxed = d.heartUpgrades >= Levels.MaxHeartUpgrades;
            string heart = maxed
                ? $"Heart Bloom  (all {Levels.MaxHeartUpgrades} bought!)"
                : $"Heart Bloom: +1 heart  ·  {Levels.HeartUpgradeCost} coins  ({d.heartUpgrades}/{Levels.MaxHeartUpgrades})";
            string sub = $"Mossy the shopkeeper waves a leaf at you.\nCoins: {d.coins}     Hearts in battle: {flow.MaxHearts}";
            flow.InputLocked = true;
            Hud.ShowMenu("BLOOM STATION", sub, new[] { heart, "Leave" }, Pick, Close, 0,
                         new[] { maxed || d.coins < Levels.HeartUpgradeCost, false });
        }

        private void Pick(int index)
        {
            GameFlow flow = GameFlow.Instance;
            if (index == 0 && flow.Data.heartUpgrades < Levels.MaxHeartUpgrades && flow.SpendCoins(Levels.HeartUpgradeCost))
            {
                flow.Data.heartUpgrades++;
                flow.Save();
                Sfx.Play(SfxType.Shard, 0.6f);
                Hud.Toast($"A new heart blooms! You now have {flow.MaxHearts} hearts in battle.", Hud.Coral);
                Open();   // Stay in the shop.
                return;
            }
            Close();
        }

        private void Close()
        {
            GameFlow.Instance.InputLocked = false;
            GameFlow.Instance.BlockInputThisFrame();
        }
    }
}

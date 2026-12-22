using System;
using UnityEngine;
using BloomBeyond.UI;

namespace BloomBeyond.Player
{
    /// <summary>
    /// The two progression tracks from the design doc:
    ///  - Credits (spent on ship upgrades / seeds)
    ///  - Gardener Level (XP from planting and harvesting)
    /// </summary>
    public class PlayerProgress : MonoBehaviour
    {
        [SerializeField, Min(0)] private int startingCredits = 25;
        [Tooltip("XP needed for the next level = this x current level.")]
        [SerializeField, Min(1)] private int xpPerLevel = 20;

        public int Credits { get; private set; }
        public int GardenerLevel { get; private set; } = 1;
        public int XP { get; private set; }
        public int XPToNextLevel => xpPerLevel * GardenerLevel;

        public event Action Changed;

        private void Awake() => Credits = startingCredits;

        public void AddCredits(int amount)
        {
            if (amount <= 0) return;
            Credits += amount;
            Changed?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || amount > Credits) return false;
            Credits -= amount;
            Changed?.Invoke();
            return true;
        }

        public void AddXP(int amount)
        {
            if (amount <= 0) return;
            XP += amount;

            // "while" handles a big XP gain that skips more than one level.
            while (XP >= XPToNextLevel)
            {
                XP -= XPToNextLevel;
                GardenerLevel++;
                Hud.Toast($"Gardener Level {GardenerLevel}!", Hud.Gold);
            }
            Changed?.Invoke();
        }
    }
}

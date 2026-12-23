using System;
using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Save;
using BloomBeyond.UI;

namespace BloomBeyond.Player
{
    /// <summary>
    /// The two progression tracks from the design doc:
    ///  - Credits (spent on ship upgrades / seeds)
    ///  - Gardener Level (XP from planting, harvesting and breeding). Unlocks tools & features.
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
        /// <summary>Fires once per level gained, with the new level.</summary>
        public event Action<int> LeveledUp;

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
                Sfx.Play(SfxType.LevelUp);
                LeveledUp?.Invoke(GardenerLevel);
            }
            Changed?.Invoke();
        }

        public void Capture(SaveData d)
        {
            d.credits = Credits;
            d.level = GardenerLevel;
            d.xp = XP;
        }

        public void Restore(SaveData d)
        {
            Credits = Mathf.Max(0, d.credits);
            GardenerLevel = Mathf.Max(1, d.level);
            XP = Mathf.Max(0, d.xp);
            Changed?.Invoke();
        }
    }
}

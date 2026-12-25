using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Combat
{
    /// <summary>
    /// Applies what you bought at the Bloom Station to the 2D player in every fight (PlayerCombat adds it):
    ///   Sunrise Sap:    the Bloom Gauge starts half full.
    ///   Iron Bark:      longer i-frames after a hit.
    ///   Healing Nectar: H drinks one, +2 hearts.
    ///   Revive Seed:    a knockout blow brings you back with 3 hearts instead (used up).
    /// (Thorn Seeds and Quick Sprout are read directly by PlayerCombat.)
    /// </summary>
    public class ShopPerks : MonoBehaviour
    {
        private Health health;
        private PlayerCombat combat;
        private bool scripted;

        public static ShopPerks Instance { get; private set; }

        private void Awake()
        {
            health = GetComponent<Health>();
            combat = GetComponent<PlayerCombat>();
            Instance = this;
        }

        private void Start()
        {
            // The cold open's ambush is a scripted loss: no revives (or other perks) there.
            scripted = FindAnyObjectByType<Level.ColdOpen>() != null;
            if (scripted) return;
            if (Shop.Has(Shop.IronBark)) health.InvulnerableSeconds *= Shop.IronBarkIFrames;
            if (Shop.Has(Shop.SunriseSap) && combat != null && combat.Gauge != null && combat.Gauge.Value < Shop.SunriseSapEnergy)
                combat.Gauge.Add(Shop.SunriseSapEnergy - combat.Gauge.Value);
            health.LastChance = TryRevive;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (scripted || !InputHelper.NectarPressed) return;
            if (GameFlow.Instance != null && GameFlow.Instance.InputLocked) return;
            DrinkNectar();
        }

        /// <summary>Drinks a Healing Nectar if you have one and aren't at full health (also used by the test).</summary>
        public bool DrinkNectar()
        {
            if (health.IsDead) return false;
            if (Shop.Count(Shop.Nectar) == 0) { Hud.Toast("No Healing Nectar left. Mossy sells it at the Bloom Station!", new Color(1f, 1f, 1f, 0.75f)); return false; }
            if (health.Current >= health.Max) { Hud.Toast("You're already at full health!", new Color(1f, 1f, 1f, 0.75f)); return false; }
            Shop.Use(Shop.Nectar);
            health.Heal(Shop.NectarHeal);
            Sfx.Play(SfxType.Heal, 0.5f);
            Sfx.Play(SfxType.Shard, 0.5f, 1.3f);
            Hud.Toast($"Glug glug! +{Shop.NectarHeal} hearts  ({Shop.Count(Shop.Nectar)} nectar left)", Hud.Mint);
            return true;
        }

        private bool TryRevive()
        {
            if (!Shop.Use(Shop.Revive)) return false;
            health.Revive(Shop.ReviveHearts);
            Sfx.Play(SfxType.Victory, 0.5f, 1.4f);
            ArenaCamera.Shake(0.3f, 0.25f);
            Hud.Banner("REVIVE SEED!", $"It blooms! Back on your feet with {Shop.ReviveHearts} hearts  ({Shop.Count(Shop.Revive)} left)", 2f, Hud.Mint);
            return true;
        }
    }
}

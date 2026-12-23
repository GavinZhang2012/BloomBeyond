using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;

namespace BloomBeyond.Farming
{
    /// <summary>
    /// The little switch on a pot's lamp pole: E cycles Dim -> Normal -> Bright.
    /// Once you own Smart Lights the pot does this by itself.
    /// </summary>
    public class LampSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private PlanterPot pot;

        private void Awake()
        {
            if (pot == null) pot = GetComponentInParent<PlanterPot>();
        }

        public string GetPrompt(PlayerInteractor player)
        {
            if (pot == null) return null;
            if (Game.Instance != null && Game.Instance.Upgrades.HasSmartLights && pot.CurrentPlant != null)
                return $"Smart Light: {pot.LightLevel} (auto)";
            string want = pot.CurrentPlant != null ? $"   (plant likes {pot.CurrentPlant.IdealLight})" : "";
            return $"[E] Lamp: {pot.LightLevel} -> {(Data.LightLevel)(((int)pot.LightLevel + 1) % 3)}{want}";
        }

        public void Interact(PlayerInteractor player)
        {
            if (pot == null) return;
            if (Game.Instance != null && Game.Instance.Upgrades.HasSmartLights && pot.CurrentPlant != null) return;
            pot.CycleLightLevel();
            Sfx.Play(SfxType.Water, 0.25f);
        }
    }
}

using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;

namespace BloomBeyond.Explore
{
    /// <summary>A pedestal in the Hollow Core where you place one of your Power Cores (E).</summary>
    public class CorePedestal : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject coreVisual;
        [SerializeField] private Light glow;
        [SerializeField] private string message = "Power Core placed!";
        [SerializeField] private string prompt = "[E] Place a Power Core";
        [Tooltip("Dress the visual with the Trellis power-core art (off for chapter 2's Verdant Seeds).")]
        [SerializeField] private bool powerCoreArt = true;

        private bool placed;

        private void Start()
        {
            if (coreVisual != null && powerCoreArt) TrellisArt.Dress(coreVisual.transform, "power_core");
            bool done = PlanetStage.Instance != null && PlanetStage.Instance.StartedCleared;
            Set(done);
        }

        private void Set(bool on)
        {
            placed = on;
            if (coreVisual != null) coreVisual.SetActive(on);
            if (glow != null) glow.enabled = on;
        }

        public string GetPrompt(PlayerInteractor player) => placed ? null : prompt;

        public void Interact(PlayerInteractor player)
        {
            if (placed) return;
            Set(true);
            Sfx.Play(SfxType.Pickup, 0.6f, 0.8f);
            if (PlanetStage.Instance != null) PlanetStage.Instance.AddProgress(message);
        }
    }
}

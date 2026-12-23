using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;

namespace BloomBeyond.Explore
{
    /// <summary>The entrance to the boss arena. Sealed until the planet's objective is done.</summary>
    public class BossGate : MonoBehaviour, IInteractable
    {
        [SerializeField] private string arenaScene = "Arena_1-1_MarshToad";
        [SerializeField] private string action = "Enter the Bandit's den";
        [SerializeField] private string sealedHint = "Sealed... Find the lanterns first.";

        public string ArenaScene => arenaScene;

        public string GetPrompt(PlayerInteractor player)
        {
            bool open = PlanetStage.Instance == null || PlanetStage.Instance.Open;
            return open ? $"[E] {action}" : sealedHint;
        }

        public void Interact(PlayerInteractor player)
        {
            if (PlanetStage.Instance != null && !PlanetStage.Instance.Open) { Sfx.Play(SfxType.Error, 0.4f); return; }
            Sfx.Play(SfxType.Confirm, 0.5f);
            SceneLoader.Load(arenaScene);
        }
    }
}

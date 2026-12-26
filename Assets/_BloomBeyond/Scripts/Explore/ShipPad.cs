using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Interaction;

namespace BloomBeyond.Explore
{
    /// <summary>Your landed ship: E takes you back to the galaxy map.</summary>
    public class ShipPad : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerInteractor player) => "[E] Board your ship (galaxy map)";

        public void Interact(PlayerInteractor player)
        {
            Sfx.Play(SfxType.Confirm, 0.5f);
            Sfx.Play(SfxType.Warp, 0.5f);
            LevelInfo here = PlanetStage.Instance != null ? PlanetStage.Instance.Info : null;
            SceneLoader.Load(here != null ? here.GalaxyScene : Levels.HomeGalaxy);
        }
    }
}

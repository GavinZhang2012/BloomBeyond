using UnityEngine;
using BloomBeyond.Interaction;

namespace BloomBeyond.Breeding
{
    /// <summary>The big button on the Cross-Breeder that starts the splice.</summary>
    public class SpliceButton : MonoBehaviour, IInteractable
    {
        [SerializeField] private CrossBreeder owner;

        public string GetPrompt(PlayerInteractor player) => owner.GetSplicePrompt(player);
        public void Interact(PlayerInteractor player) => owner.Splice(player);
    }
}

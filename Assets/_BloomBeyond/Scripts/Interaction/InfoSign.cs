using UnityEngine;
using BloomBeyond.UI;

namespace BloomBeyond.Interaction
{
    /// <summary>
    /// The simplest interactable: shows a prompt, and on E pops a message.
    /// Used for "coming soon" teasers like the locked Cross-Breeder Table.
    /// </summary>
    public class InfoSign : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "[E] Read";
        [SerializeField, TextArea(2, 4)] private string message = "Hello, botanist!";

        public string GetPrompt(PlayerInteractor player) => prompt;

        public void Interact(PlayerInteractor player)
        {
            if (!string.IsNullOrEmpty(message)) Hud.Toast(message, Hud.Lavender);
        }
    }
}

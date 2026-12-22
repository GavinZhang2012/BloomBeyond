namespace BloomBeyond.Interaction
{
    /// <summary>
    /// Anything the player can press E on: pots, terminals, signs, and later the
    /// Cross-Breeder Table, mailbox, aliens...
    ///
    /// An "interface" is a contract: "any class that says it is IInteractable MUST have
    /// these two methods". The player doesn't care WHAT it's looking at, only that it can
    /// ask for a prompt and call Interact(). Godot equivalent: duck typing with
    /// has_method("interact"), but checked by the compiler.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Text shown at the bottom of the screen while looking at this. Null = show nothing.</summary>
        string GetPrompt(PlayerInteractor player);

        /// <summary>Called when the player presses E while looking at this.</summary>
        void Interact(PlayerInteractor player);
    }
}

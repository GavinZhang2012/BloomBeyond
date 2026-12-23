namespace BloomBeyond.Interaction
{
    /// <summary>
    /// Optional extra contract for things with several options (a shop, the star map, an upgrade
    /// terminal...). While you look at one, the mouse wheel / Q browses ITS options instead of
    /// your seeds. This is our "menu" until the real UI exists.
    /// </summary>
    public interface ICyclable
    {
        void Cycle(int direction, PlayerInteractor player);
    }
}

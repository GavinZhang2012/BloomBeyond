using UnityEngine;

namespace BloomBeyond.Ship
{
    /// <summary>
    /// A place on the ship that shows something once you own it: a decoration, an alien plushie,
    /// or a whole Biodome Wing full of pots. 'placeholder' (optional) shows while you DON'T own it.
    /// This object itself stays active so ShipUpgrades can always find it.
    /// </summary>
    public class DecorSpot : MonoBehaviour
    {
        [SerializeField] private string decorId;
        [SerializeField] private GameObject content;
        [SerializeField] private GameObject placeholder;

        public string DecorId => decorId;

        public void Apply(bool owned)
        {
            if (content != null) content.SetActive(owned);
            if (placeholder != null) placeholder.SetActive(!owned);
        }
    }
}

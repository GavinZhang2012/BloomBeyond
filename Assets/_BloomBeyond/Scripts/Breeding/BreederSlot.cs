using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Data;
using BloomBeyond.Farming;
using BloomBeyond.Interaction;

namespace BloomBeyond.Breeding
{
    /// <summary>
    /// One glass dome on the Cross-Breeder. E places your selected harvested plant in it
    /// (R / scroll picks which one), or takes it back out.
    /// </summary>
    public class BreederSlot : MonoBehaviour, IInteractable, ICyclable
    {
        [SerializeField] private CrossBreeder owner;
        [SerializeField] private string slotName = "A";
        [SerializeField] private Transform displayPoint;

        public PlantKey Held { get; private set; }
        public bool IsFilled => Held.IsValid;

        private GameObject display;

        public string GetPrompt(PlayerInteractor player)
        {
            if (!owner.IsUnlocked) return owner.LockedText;
            if (IsFilled)
                return $"Slot {slotName}: {Held.DisplayName} ({Held.Plant.Element} + {Held.Plant.Shape})   [E] take it back";

            var inv = player.Inventory;
            if (!inv.HasSelectedHarvest) return $"Slot {slotName}: place a HARVESTED plant here (grow one first)";
            PlantKey sel = inv.SelectedHarvest;
            if (sel.Plant.IsStarSeed) return $"Slot {slotName}: the Star-Seed can't be spliced again";
            return $"[E] Place {sel.DisplayName} ({sel.Plant.Element} + {sel.Plant.Shape}) in slot {slotName}\n" +
                   $"R / scroll: choose another harvest ({inv.SelectedHarvestIndex + 1}/{inv.HarvestList.Count})";
        }

        public void Interact(PlayerInteractor player)
        {
            if (!owner.IsUnlocked) { Sfx.Play(SfxType.Error); return; }
            var inv = player.Inventory;

            if (IsFilled)
            {
                inv.AddHarvest(Held);
                Clear();
                Sfx.Play(SfxType.Plant, 0.3f);
                return;
            }

            if (!inv.HasSelectedHarvest || inv.SelectedHarvest.Plant.IsStarSeed) { Sfx.Play(SfxType.Error); return; }
            PlantKey sel = inv.SelectedHarvest;
            if (inv.TryTakeHarvest(sel, 1))
            {
                Set(sel);
                Sfx.Play(SfxType.Plant, 0.4f);
            }
        }

        public void Cycle(int direction, PlayerInteractor player) => player.Inventory.CycleHarvest(direction);

        public void Set(PlantKey key)
        {
            Clear();
            Held = key;
            if (key.Plant.PlantModelPrefab == null) return;
            Transform at = displayPoint != null ? displayPoint : transform;
            display = Instantiate(key.Plant.PlantModelPrefab, at);
            display.transform.localPosition = Vector3.zero;
            display.transform.localScale = Vector3.one * 0.55f;
            PlantVisual.Apply(display, key.Mutation);
        }

        public void Clear()
        {
            Held = default;
            if (display != null) Destroy(display);
            display = null;
        }
    }
}

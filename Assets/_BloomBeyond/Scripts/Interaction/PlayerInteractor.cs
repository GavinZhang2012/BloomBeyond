using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Player;
using BloomBeyond.UI;

namespace BloomBeyond.Interaction
{
    /// <summary>
    /// Shoots an invisible ray out of the camera every frame. If it hits something
    /// IInteractable within reach, shows its prompt and calls Interact() on E.
    /// Godot equivalent: a RayCast3D node on the camera + is_colliding()/get_collider().
    /// </summary>
    // [RequireComponent] makes Unity auto-add these components and stops you removing them.
    [RequireComponent(typeof(PlayerInventory), typeof(PlayerProgress))]
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField, Min(0.5f)] private float reach = 3f;

        public PlayerInventory Inventory { get; private set; }
        public PlayerProgress Progress { get; private set; }
        public Camera ViewCamera => viewCamera;

        /// <summary>What the player is looking at right now (or null).</summary>
        public IInteractable Current { get; private set; }
        public string CurrentPrompt { get; private set; }

        private void Awake()
        {
            // GetComponent = get another component on the SAME GameObject.
            // (Godot: get_node() for children; Unity components sit side by side on one object.)
            Inventory = GetComponent<PlayerInventory>();
            Progress = GetComponent<PlayerProgress>();
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
        }

        private void Update()
        {
            bool locked = Game.Instance != null && Game.Instance.InputLocked;
            FindTarget(locked);

            if (InputHelper.JournalPressed) Hud.ToggleJournal();

            // Don't react to keys while the mouse cursor is free (e.g. after pressing Esc) or in a cutscene.
            if (Cursor.lockState != CursorLockMode.Locked || locked) return;

            if (Current != null && InputHelper.InteractPressed)
            {
                Current.Interact(this);
                FindTarget(false);   // Refresh the prompt immediately (e.g. "Plant" -> "Water").
            }

            // Mouse wheel / Q: browse the options of what you're looking at, or else your seeds.
            int dir = 0;
            float scroll = InputHelper.ScrollDelta;
            if (scroll > 0.01f) dir = -1;
            else if (scroll < -0.01f) dir = 1;
            if (InputHelper.CycleSeedPressed) dir = 1;

            if (dir != 0)
            {
                if (Current is ICyclable cyclable) cyclable.Cycle(dir, this);
                else Inventory.CycleSeed(dir);
                FindTarget(false);
            }

            int hotkey = InputHelper.NumberKeyPressed;
            if (hotkey >= 0) Inventory.SelectSeed(hotkey);

            if (InputHelper.CycleHarvestPressed) Inventory.CycleHarvest(1);
        }

        private void FindTarget(bool locked)
        {
            Current = null;
            CurrentPrompt = null;
            if (viewCamera == null || locked) return;

            Transform cam = viewCamera.transform;
            var ray = new Ray(cam.position, cam.forward);

            // "out RaycastHit hit" fills in hit info if something was hit.
            // DefaultRaycastLayers skips the "Ignore Raycast" layer (used by big invisible volumes).
            if (Physics.Raycast(ray, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                // Look on the hit collider AND its parents, so hitting a pot's child mesh still finds the pot.
                Current = hit.collider.GetComponentInParent<IInteractable>();
                if (Current != null)
                {
                    CurrentPrompt = Current.GetPrompt(this);
                    if (string.IsNullOrEmpty(CurrentPrompt)) Current = null;
                }
            }
        }
    }
}

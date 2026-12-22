using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.Player;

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
            FindTarget();

            // Don't react to keys while the mouse cursor is free (e.g. after pressing Esc).
            if (Cursor.lockState != CursorLockMode.Locked) return;

            if (Current != null && InputHelper.InteractPressed)
            {
                Current.Interact(this);
                FindTarget();   // Refresh the prompt immediately (e.g. "Plant" -> "Water").
            }

            // Seed selection: number keys, mouse wheel, or Q.
            int hotkey = InputHelper.NumberKeyPressed;
            if (hotkey >= 0) Inventory.SelectSeed(hotkey);

            float scroll = InputHelper.ScrollDelta;
            if (scroll > 0.01f) Inventory.CycleSeed(-1);
            else if (scroll < -0.01f) Inventory.CycleSeed(1);

            if (InputHelper.CycleSeedPressed) Inventory.CycleSeed(1);
        }

        private void FindTarget()
        {
            Current = null;
            CurrentPrompt = null;
            if (viewCamera == null) return;

            Transform cam = viewCamera.transform;
            var ray = new Ray(cam.position, cam.forward);

            // "out RaycastHit hit" fills in hit info if something was hit.
            if (Physics.Raycast(ray, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Collide))
            {
                // Look on the hit collider AND its parents, so hitting a pot's child mesh still finds the pot.
                Current = hit.collider.GetComponentInParent<IInteractable>();
                if (Current != null) CurrentPrompt = Current.GetPrompt(this);
            }
        }
    }
}

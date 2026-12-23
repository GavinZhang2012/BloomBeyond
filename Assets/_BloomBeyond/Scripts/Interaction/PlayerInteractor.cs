using UnityEngine;
using BloomBeyond.Core;
using BloomBeyond.UI;

namespace BloomBeyond.Interaction
{
    /// <summary>
    /// Finds the nearest IInteractable around the player (aliens, signs, gates), shows its prompt,
    /// and calls Interact() on E. Proximity-based, which suits a third-person camera better than
    /// aiming a ray. Godot equivalent: an Area3D around the player + get_overlapping_bodies().
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float radius = 2.2f;
        [SerializeField] private Vector3 offset = new Vector3(0f, 1f, 0f);

        /// <summary>What the player can interact with right now (or null).</summary>
        public IInteractable Current { get; private set; }

        private readonly Collider[] hits = new Collider[16];

        private void Update()
        {
            bool locked = GameFlow.Instance != null && GameFlow.Instance.InputLocked;
            Current = locked ? null : FindNearest(out _);
            if (Current == null) return;

            string prompt = Current.GetPrompt(this);
            if (string.IsNullOrEmpty(prompt)) { Current = null; return; }
            Hud.SetPrompt(prompt);

            if (InputHelper.InteractPressed) Current.Interact(this);
        }

        private IInteractable FindNearest(out float bestDistance)
        {
            Vector3 center = transform.position + offset;
            int count = Physics.OverlapSphereNonAlloc(center, radius, hits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = hits[i].GetComponentInParent<IInteractable>();
                if (candidate == null) continue;
                float d = (hits[i].ClosestPoint(center) - center).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = candidate; }
            }
            return best;
        }
    }
}
